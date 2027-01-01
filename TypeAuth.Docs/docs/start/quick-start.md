---
description: Install TypeAuth, write an action tree, and check a permission in a few minutes.
---

# Your first check

You need a .NET project. A console app is enough.

## 1. Install the package

```sh
dotnet add package ShiftSoftware.TypeAuth.Core
```

## 2. Write what people can do

Add a class with one field for each permission. This is your **action tree**.

```csharp title="ShopActions.cs"
--8<-- "TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs:shop"
```

The class has the `[ActionTree]` attribute. The fields are `public static`. A class inside it is a group.

## 3. Ask

```csharp title="Program.cs"
--8<-- "TypeAuth.AspNetCore.Tests/Docs/CoreExamples.cs:quick-start"
```

Those are all the parts. The rest of these docs adds detail to them.

## 4. Make a mistake

Write `ShopActions.Invocies` and build. The build stops, and the message names the word:

```text
error CS0117: 'ShopActions' does not contain a definition for 'Invocies'
```

Now try `typeAuth.CanWrite(ShopActions.Reports)`. Reports can only be read, so that stops too.

!!! tip "Keep the action trees in a shared project"
    Your API, your Blazor app and your tests all need the same classes. Put them in a small project that needs only `ShiftSoftware.TypeAuth.Core`.

## Next

- [Protect an API and hide a button](full-app.md) with the same permission.
- [See every action type](../concepts/action-types.md).
- [Change an access tree and see the answers](../playground.md) in the playground.
