---
title: C# API
description: The public classes and methods of the TypeAuth packages for .NET.
weight: 1
---

## Namespaces

| `using` | For |
|---|---|
| `ShiftSoftware.TypeAuth.Core` | `ITypeAuthService`, `TypeAuthContext`, `[ActionTree]`, `Access`, editing |
| `ShiftSoftware.TypeAuth.Core.Actions` | The action types, `TextCombine` |
| `ShiftSoftware.TypeAuth.Core.Linq` | `WhereAccessible`, `WhereIn` |
| `ShiftSoftware.TypeAuth.AspNetCore` | `[TypeAuth]`, `TypeAuthAspNetCoreOptions` |
| `ShiftSoftware.TypeAuth.AspNetCore.Extensions` | `AddTypeAuth` for ASP.NET Core |
| `ShiftSoftware.TypeAuth.AspNetCore.EndpointFilters` | `RequireTypeAuth…` for minimal APIs |
| `ShiftSoftware.TypeAuth.Blazor` | `TypeAuthBlazorOptions` |
| `ShiftSoftware.TypeAuth.Blazor.Extensions` | `AddTypeAuth` for Blazor |

## Make a context

| Member | Notes |
|---|---|
| `new TypeAuthContextBuilder()` | `AddActionTree<T>()`, `AddActionTree(Type)`, `AddAccessTree(string)`, `Build()` |
| `new TypeAuthContext(string, params Type[])` | One access tree |
| `new TypeAuthContext(List<string>, params Type[])` | Several access trees |
| `services.AddTypeAuth(options => …)` | In ASP.NET Core and Blazor. Ask for `ITypeAuthService`. |

## Checks: `ITypeAuthService` {#checks}

`TypeAuthContext` has all of these too.

| Method | Answer |
|---|---|
| `CanRead(action)` | `bool`, for read, read-write and read-write-delete actions |
| `CanWrite(action)` | `bool`, for read-write and read-write-delete actions |
| `CanDelete(action)` | `bool`, for read-write-delete actions |
| `CanAccess(action)` | `bool`, for boolean actions |
| `Can(action, access)` | `bool`, for any action and any `Access` |
| `AccessValue(action)` | `string?` for a text action, `decimal?` for a decimal action |

For a [dynamic action](../concepts/rows.md), each method also takes the row, and then the user's own ids:

```csharp
typeAuth.CanWrite(ShopData.Warehouses, id);
typeAuth.CanWrite(ShopData.Warehouses, id, myWarehouse);
typeAuth.CanWrite(ShopData.Warehouses, null);    // the unassigned row
```

`Can(action, access)` with a dynamic action and **no** id asks: does the user have this on **every** row?

Only on `TypeAuthContext`:

| Method | Answer |
|---|---|
| `Covers(action, value)` | `bool`: is this text or number [inside what the user has](../concepts/values.md#is-this-value-inside-what-the-user-has)? |
| `Covers(action, value, id)` | The same, for one row |

## Rows

| Method | Answer |
|---|---|
| `GetReadableItems(action)` | The rows that the user can read |
| `GetWritableItems(action)` | The rows that the user can write |
| `GetDeletableItems(action)` | The rows that the user can delete |
| `GetAccessibleItems(action, access => …)` | The rows with the access that you choose |
| `GetAccessibleItemsByAccess(action)` | All of them: `.Read`, `.Write`, `.Delete`, `.Maximum`, `.For(access)` |

Each takes the user's own ids as the last arguments. The answer is an `AccessibleItemsResult`:

| Member | Meaning |
|---|---|
| `WildCard` | `true`: every row |
| `AccessibleIds` | The ids, when it is not every row |
| `HasAccessTo(id)` | Is this row in it? |
| `HasAccessTo(converter, keys…)` | Is one of these keys in it? `null` is the unassigned row. |
| `ConvertIds(converter)` | The ids in your type. `null` is every row, and an empty list is no row. |

For queries:

| Method | Notes |
|---|---|
| `query.WhereAccessible(items, converter, columns…)` | [Filter a query](../concepts/filter-queries.md) |
| `query.WhereIn(values, columns…)` | The same with your own list of values |

## Action types

| Class | Constructor |
|---|---|
| `ReadAction`, `ReadWriteAction`, `ReadWriteDeleteAction`, `BooleanAction` | `(name, description)` |
| `DecimalAction` | `(name, description, minimumAccess, maximumAccess)` |
| `TextAction` | `(name, combine, description, minimumAccess, maximumAccess)` |

Each one has a `Dynamic…` sibling with the same constructor. A dynamic action also has `Expand(items, addSelf, addEmptyOrNull)`, [for a setup screen](../admin/setup-screen.md#show-names-for-rows).

`TextCombine`: `Pick(winner)`, `List(separator, covers)`, `UnionList(separator)` and `MaxDecimal`. `TextCombineAssert.OrderIndependent(action, values…)` [tests your rule](../concepts/values.md#test-your-own-rule).

## Action trees

| Member | Notes |
|---|---|
| `typeAuth.ActionTree` | The root node: `ActionTreeItems`, `DisplayName`, `DisplayDescription`, `Path`, `Action` |
| `FindActionTreeNode(path)` | One node, such as `"ShopActions.Stock.Counts"`, or `null` |
| `GetRegisteredActionTrees()` | The classes that you registered |
| `ActionTreeHelper.GetDeclaredActions(type)` | The actions of one class, with their names |
| `ActionTreeHelper.FindDeclaredAction(type, name)` | One of them, or `null` |

## Edit and compare

These are extension methods of `TypeAuthContext`, and `AccessTreeComparer.Equivalent` is a static method. See [Administration](../admin/edit.md).

| Method | Notes |
|---|---|
| `ToggleAccess(action, access, id)` | Turns one access on or off. The id is for rows. |
| `SetAccessValue(action, value, maximumValue)` | For a row: `SetAccessValue(action, id, value, maximumValue)` |
| `CanChangeAccessValue(action, maximumValue)` | For a row: `CanChangeAccessValue(action, id, maximumValue)` |
| `GenerateAccessTree(reducer, preserver)` | Writes the JSON. `reducer` is the person who saves. `preserver` is what is stored now. |
| `GenerateAccessTreeWithReport(reducer, preserver)` | The same, with `Dropped`, `Kept` and `IsAsSubmitted` |
| `person.FindInAccessibleActionsOn(other)` | What `other` has and `person` does not, as text for each action |
| `AccessTreeComparer.Equivalent(first, second)` | Do two JSON texts give the same access? |

## ASP.NET Core

| Member | Notes |
|---|---|
| `[TypeAuth<TActionTree>(actionName, access)]` | On a controller or a method |
| `RequireTypeAuth(action, access)` | On an endpoint or a group |
| `RequireTypeAuth(actionTreeType, actionName, access)` | The same, with the name as text |
| `RequireTypeAuthRead(action)`, `…Write`, `…Delete` | Shorter forms |
| `TypeAuthClaimTypes.AccessTree` | The claim type of an access tree |
