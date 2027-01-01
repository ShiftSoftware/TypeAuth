---
description: One permission from the token to the API and to the button, in ASP.NET Core, Blazor and JavaScript.
---

# From the API to the button

This page follows one permission, `ShopActions.Invoices`, through a whole app.

<div class="ta-steps" markdown>
<div markdown><span class="ta-box__tag">1 · Your database</span>Each role has an access tree, as JSON text.</div>
<div markdown><span class="ta-box__tag">2 · Sign-in</span>The token gets one claim for each role of the user.</div>
<div markdown><span class="ta-box__tag">3 · The API</span>It reads the claims and answers 200, 401 or 403.</div>
<div markdown><span class="ta-box__tag">4 · The screen</span>It reads the same claims and shows or hides the button.</div>
</div>

## 1. Store an access tree for each role

Any text column is enough. TypeAuth does not need a table of its own.

| Role | Access tree |
|---|---|
| Cashier | `{ "ShopActions": { "Invoices": ["r"], "MaxDiscount": 10 } }` |
| Shift manager | `{ "ShopActions": { "Invoices": ["r", "w", "d"], "MaxDiscount": 25 } }` |

## 2. Put the access trees in the token

Add one claim for each role. The name of the claim is in `TypeAuthClaimTypes.AccessTree`.

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:token"
```

A user with two roles has two claims. Do not join the JSON yourself: TypeAuth [joins them](../concepts/several-roles.md).

!!! note "You can read the token"
    The user can read what is in a token, but cannot change it, because it is signed. Do not put secret names in your action trees.

## 3. Protect the API

```sh
dotnet add package ShiftSoftware.TypeAuth.AspNetCore
```

Register your action trees, after your normal sign-in code:

```csharp title="Program.cs"
--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:setup"
```

Then name the permission on each endpoint:

=== "Controller"

    ```csharp
    --8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:controller"
    ```

=== "Minimal API"

    ```csharp
    --8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:minimal"
    ```

| The caller | The answer |
|---|---|
| is not signed in | `401 Unauthorized` |
| is signed in, without the permission | `403 Forbidden` |
| has the permission | Your endpoint runs |

[More about ASP.NET Core](../platforms/aspnetcore.md)

## 4. Show or hide the button

=== "Blazor"

    ```razor
    @inject ITypeAuthService TypeAuth

    @if (TypeAuth.CanDelete(ShopActions.Invoices))
    {
        <button @onclick="Delete">Delete</button>
    }
    ```

=== "React"

    ```tsx
    const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

    {typeAuth.canDelete(ShopActions.Invoices) && <button onClick={remove}>Delete</button>}
    ```

=== "JavaScript"

    ```js
    const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

    deleteButton.hidden = !typeAuth.canDelete(ShopActions.Invoices);
    ```

JavaScript gets its `ShopActions` from your C# classes, [on every build](../platforms/export.md).

!!! warning "The button is not the lock"
    Anybody can change a page in their browser and show the button again. The API in step 3 is what protects the invoice.
