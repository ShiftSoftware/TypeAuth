---
description: Change an access tree in code, and write it back as JSON.
---

# Edit an access tree

A setup screen changes an access tree and saves it. TypeAuth has the functions for that, so that you never write the JSON yourself.

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:edit"
```

The result:

```json
{
  "ShopActions": { "Invoices": ["r", "w"], "MaxDiscount": 25.0 },
  "ShopData": { "Warehouses": { "3": ["r"] } }
}
```

`manager` is the signed-in person who edits. TypeAuth needs them, because [nobody gives more than they have](give-access.md).

## The functions

| Function | What it does |
|---|---|
| `ToggleAccess(action, access)` | Turns one access on or off |
| `ToggleAccess(action, access, id)` | The same, for one row |
| `SetAccessValue(action, value, maximumValue)` | Writes a number or a text, and keeps it inside `maximumValue` |
| `CanChangeAccessValue(action, maximumValue)` | Says if the person may change the value that is there now |
| `GenerateAccessTree(manager)` | Writes the JSON |

## Lock what the person cannot change

A role has a discount of 50. The manager has 25. If the manager changes the 50, they can never set it back. Show such a value as locked:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:can-change"
```

!!! note "One access tree at a time"
    `GenerateAccessTree` writes one access tree. It throws an `InvalidOperationException` when you made the context from several, because one tree cannot always hold what several give together. Edit each role on its own.
