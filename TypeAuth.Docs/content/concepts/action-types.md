---
title: Action types
description: The six action types of TypeAuth, what each one can hold, and how to check it.
weight: 2
---

The type of an action says **what a user can have** on it.

| Type | A user can have | Check with |
|---|---|---|
| `ReadAction` | read | `CanRead` |
| `ReadWriteAction` | read, write | `CanRead`, `CanWrite` |
| `ReadWriteDeleteAction` | read, write, delete | `CanRead`, `CanWrite`, `CanDelete` |
| `BooleanAction` | yes or no | `CanAccess` |
| `DecimalAction` | a number | `AccessValue` |
| `TextAction` | a text | `AccessValue` |

```csharp {from="CoreExamples.cs:types"}
```

## Choose a type

- **A page or a kind of record:** `ReadWriteDeleteAction`. Use a smaller one when a part has no meaning. A report cannot be deleted, so it is a `ReadAction`.
- **One thing that people may or may not do:** `BooleanAction`. Examples: see the cost price, close the day, export to Excel.
- **A limit:** `DecimalAction`. Examples: the maximum discount, the highest amount of a refund.
- **Something else:** `TextAction`. Examples: working hours, a level such as low or high, a list of folders. You write the rule that compares two values. See [text and number values](values.md).

The compiler knows the type. `CanWrite(ShopActions.Reports)` does not build, because nobody can write a report:

```text
error CS1503: cannot convert from 'ReadAction' to 'ReadWriteAction'
```

## Read, write and delete are separate

One does not include another. A user with only write **cannot** read:

| Access tree | Read | Write | Delete |
|---|---|---|---|
| `"Invoices": ["w"]` | no | yes | no |
| `"Invoices": ["r", "w"]` | yes | yes | no |
| `"Invoices": ["r", "w", "d"]` | yes | yes | yes |

Give read together with write. A setup screen can do that for the administrator.

```live
{ "ShopActions": { "Invoices": ["w"], "Orders": ["r"], "Reports": ["r"], "SeeCostPrice": [] } }
? CanRead(ShopActions.Invoices)
? CanWrite(ShopActions.Invoices)
? CanDelete(ShopActions.Invoices)
? CanWrite(ShopActions.Orders)
? CanRead(ShopActions.Reports)
? CanAccess(ShopActions.SeeCostPrice)
```

## The same types, for rows

Each type has a sibling that starts with `Dynamic`. A user then has access to single rows, such as one warehouse:

```csharp {from="ShopActions.cs:data"}
```

See [access to rows](rows.md).

## When the access is a variable

`Can` takes the access as a value. Use it in general code, such as a base class:

```csharp {from="CoreExamples.cs:can"}
```
