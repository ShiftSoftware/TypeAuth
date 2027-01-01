---
title: Access to rows
description: Give access to single rows, such as one warehouse or one branch, with dynamic actions.
weight: 6
---

"Sara can change the orders of warehouse 1, and only see those of warehouse 3."

The warehouses are rows in your database, so they cannot be fields in a class. Use a **dynamic action**: one field for all the warehouses, and a row id in each check.

```csharp {from="ShopActions.cs:data"}
```

Every [action type](action-types.md) has a `Dynamic` sibling.

## Give and check

```csharp {from="CoreExamples.cs:rows"}
```

The row id is always the second argument. The compiler stops a check without an id, because `DynamicReadWriteDeleteAction` and `ReadWriteDeleteAction` are different types.

```live
{ "ShopData": { "Warehouses": { "1": ["r", "w"], "3": ["r"] } } }
? CanWrite(ShopData.Warehouses, "1")
? CanWrite(ShopData.Warehouses, "3")
? CanRead(ShopData.Warehouses, "2")
? GetReadableItems(ShopData.Warehouses)
? GetWritableItems(ShopData.Warehouses)
```

## Every row

Put the letters on the action itself, in place of the ids. This user can read every warehouse, and the ones that you add later:

```json
{ "ShopData": { "Warehouses": ["r"] } }
```

## Which rows?

For a list on a page or a filter, ask for all the rows at once:

```csharp {from="CoreExamples.cs:row-list"}
```

| The user has | `WildCard` | `AccessibleIds` |
|---|---|---|
| Every row | `true` | empty |
| Some rows | `false` | those ids |
| No row | `false` | empty |

> [!WARNING] An empty list can mean two things
> Look at `WildCard` first, or use [`WhereAccessible`](filter-queries.md), which does it for you. Code that reads only `AccessibleIds` shows nothing to the person who can see everything.

`GetWritableItems` and `GetDeletableItems` do the same for write and delete. To get all of them in one call:

```csharp {from="CoreExamples.cs:row-lists"}
```

## "My own" row

Many users can have the same role, and each can change only their own warehouse. Give access to the **self** row. Its key is `TypeAuthContext.SelfReferenceKey`:

```json
{
  "ShopData": {
    "Warehouses": {
      "_shift_software_type_auth_core_self_reference": ["r", "w"],
      "_shift_software_type_auth_core_empty_or_null": ["r"]
    }
  }
}
```

In each check, say which id is the user's own:

```csharp {from="CoreExamples.cs:self"}
```

A user with two warehouses passes both: `CanWrite(action, id, "5", "8")`.

## Records without a row

An order can have no warehouse. That is the **unassigned** row, with the key `TypeAuthContext.EmptyOrNullKey`. Pass `null` as the id, as in the last line above.

A user without the unassigned row, and without access to every row, cannot see those records.

## Values for each row

A number or a text can also be different for each row:

```csharp {from="CoreExamples.cs:row-value"}
```

> [!NOTE] Hidden ids
> TypeAuth compares ids as text. If your app shows encoded ids to people and stores those in the access tree, pass the encoded id to the check, not the one of the database.
