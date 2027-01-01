---
description: How to write an action tree, the C# class that lists what people can do in your app.
---

# Action trees

An action tree is a C# class that lists **what people can do** in your app. Each permission is a static field. TypeAuth calls it an **action**.

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs:shop"
```

## The rules

| Part | Rule |
|---|---|
| The class | It has the `[ActionTree(name, description)]` attribute. |
| An action | A `public static` field with one of the [action types](action-types.md). `readonly` is good practice. |
| A group | A public class inside the class, with its own `[ActionTree]`. Groups can hold groups. |
| The name in the JSON | The name of the class or field: `ShopActions`, `Invoices`. |
| The name that people read | The text that you give: `"Invoices"`, `"See cost price"`. A setup screen shows it. |

!!! warning "The field name is in your data"
    Stored access trees use the class and field names. You can change the text for people at any time. If you rename a class or a field, also change the stored access trees, or people lose that access.

## Add a permission

Add one line:

```csharp
public static readonly BooleanAction CloseTheDay = new("Close the day");
```

That is the whole change. There is no database script and no list to keep in step. A setup screen that reads the action tree shows the new action by itself.

Who has it now?

- Nobody, when their access tree names each action.
- Everybody who has access to the **whole group**. They get new actions of the group too. See [access to a whole group](access-trees.md#access-to-a-whole-group).

## Several action trees

One app can have several. Split them by area, or by who writes them: a shared library can bring its own action tree.

```csharp
var typeAuth = new TypeAuthContextBuilder()
    .AddActionTree<ShopActions>()
    .AddActionTree<ShopData>()
    .AddAccessTree(accessTree)
    .Build();
```

An action of a tree that you did not register always gives a no.

## Read the tree in code

A setup screen or a report can walk the tree:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:walk"
```

Call it with `typeAuth.ActionTree`. To find one node, use its path:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:find"
```

Without a user, find a field of a class by its name:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:find-type"
```
