---
description: Show a user only the rows that they can reach, with a filter that runs in the database.
---

# Filter a query

A list page must show only the rows that the user can read. Do that in the database, not after it.

```csharp
using ShiftSoftware.TypeAuth.Core.Linq;

--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:filter"
```

The three arguments are: the rows that the user can reach, a function that turns an id from text into your type, and the column.

Entity Framework Core turns it into SQL. The user can read the warehouses 1 and 3:

```sql
SELECT [o].[Id], [o].[FromWarehouseId], [o].[WarehouseId]
FROM [Orders] AS [o]
WHERE [o].[WarehouseId] IN (CAST(1 AS bigint), CAST(3 AS bigint))
```

## What the database gets

| The user has | The filter |
|---|---|
| Every row | None. The query does not change. |
| The rows 1 and 3 | `WHERE WarehouseId IN (1, 3)` |
| The row 1 and the unassigned row | `WHERE WarehouseId IS NULL OR WarehouseId = 1` |
| No row | `WHERE 0 = 1`, so the list is empty |

You can add your own `Where`, sort and page after it, as with any query.

## Two columns

A stock move has two warehouses. Name both columns. The user sees the move when they can reach **one** of them:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:filter-two"
```

## The same check for one record

The user opens one order from a link. Use the same rows, so that the list and the page agree:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:filter-row"
```

It is true when the user can reach one of the ids. A `null` id is the unassigned row.

## Without LINQ

`ConvertIds` gives the ids in your own type, for a stored procedure or another database:

```csharp
List<long?>? ids = readable.ConvertIds(long.Parse);
```

| Result | Means | Do this |
|---|---|---|
| `null` | Every row | Use no filter |
| An empty list | No row | Return nothing. **Do not skip the filter.** |
| A list | These rows | Keep these ids. A `null` in the list is the unassigned row. |

!!! note "Two functions with similar names"
    `WhereIn(values, column)` takes your own list of values, with the same meaning: `null` is no filter, and an empty list is no rows.
