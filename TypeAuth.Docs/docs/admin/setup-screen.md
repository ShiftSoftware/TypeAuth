---
description: Build a screen from your action trees, where an administrator gives access.
---

# Build a setup screen

The action tree has everything that a setup screen needs: the groups, the names for people and the type of each action. So you write the screen one time. A new permission in C# shows up in it by itself.

![A setup screen: a list of actions with tick boxes for read, write and delete, a number field for the maximum discount, and the warehouses as rows](../assets/images/setup-screen.webp){ .ta-shot }

*The setup screen of our identity dashboard, with the shop of these docs.*

## The parts

1. **Make a context** of the access tree that you edit, and one of the person who edits.
2. **Walk `ActionTree`** and draw one line for each node. `child.Action.Type` says which control to draw.
3. **On a click**, call `ToggleAccess` or `SetAccessValue`.
4. **On save**, send the JSON to your server. There, [save only what the person can give](give-access.md).

| `Action.Type` | The control |
|---|---|
| `Read` | One tick box |
| `ReadWrite` | Two tick boxes |
| `ReadWriteDelete` | Three tick boxes |
| `Boolean` | A switch |
| `Text` | A text or number field |
| no action | A group: a header that opens and closes |

This function prints the tree. A screen does the same with controls:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:walk"
```

## Show names for rows

A [dynamic action](../concepts/rows.md) has no rows of its own. Give them names before you make the context:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:expand"
```

`addSelf` and `addEmptyOrNull` add the lines for [the user's own row](../concepts/rows.md#my-own-row) and for [records without a row](../concepts/rows.md#records-without-a-row).

!!! warning "Expand changes a shared object"
    An action is a static field, so the names are the same for everybody in the process. In a web app with many customers on one server, one customer could see the names of another. Call `Expand` only where one user runs the app, such as Blazor WebAssembly, or keep the names in your own list.

The checks do not need `Expand`. It is only for the names on a screen.
