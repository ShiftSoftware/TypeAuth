---
description: Let managers give access to others without giving more than they have themselves.
---

# Give access safely

You want a shift manager to set up the cashiers. You do not want them to give a cashier full access, or to give it to themselves. TypeAuth has one rule for that:

> **Nobody gives more than they have.**

## Save only what the person can give

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:reduce"
```

The manager cannot delete invoices, so `"d"` is not saved. Their own discount is 25, so 50 becomes 25.

Always do this on the server. Build `manager` from the signed-in user, never from the request.

## Keep what the person cannot see

The same role can hold access that the manager does not have. Another administrator gave it. When the manager saves, it must stay. Pass the stored access tree as the second argument:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:preserve"
```

The manager could remove read on invoices, because they have it. They could not remove delete or the reports.

## Tell the person what happened

A save that silently changes something is confusing. `GenerateAccessTreeWithReport` gives the same JSON and a list of the differences:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:report"
```

For the example above, the lines are:

```text
Not saved: Maximum discount: Maximum allowed value is 25. You can't grant 50
Kept: Reports: Read
```

You can also refuse the save, and show the list, when `IsAsSubmitted` is false.

## Assign a whole role

To give somebody a ready role, check that the person has everything that is in it:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:missing"
```

An empty result means yes. Otherwise you have a text for each action, ready to show.

!!! note "Access to a whole group"
    Letters on a group also give the actions that you add later. So only a person who has the same letters **on that group**, or above it, can give them. Having each action one by one is not enough.

## Compare two access trees

The same access can be written in different ways. To see if a save changed anything, do not compare the text:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:equivalent"
```
