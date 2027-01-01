---
title: Blazor
description: Show, hide and disable parts of a Blazor app with TypeAuth.
weight: 2
---

```sh
dotnet add package ShiftSoftware.TypeAuth.Blazor
```

## Set it up

```csharp {title="Program.cs"}
using ShiftSoftware.TypeAuth.Blazor.Extensions;
using ShiftSoftware.TypeAuth.Core;

builder.Services.AddTypeAuth(options => options
    .AddActionTree<ShopActions>()
    .AddActionTree<ShopData>());

var host = builder.Build();

// Start TypeAuth before the first page. See "After a sign-in" below.
host.Services.GetRequiredService<ITypeAuthService>();

await host.RunAsync();
```

TypeAuth reads the access trees from the claims of your `AuthenticationStateProvider`. There is one claim of the type `TypeAuthClaimTypes.AccessTree` for each role.

## Use it

```razor {title="Invoice.razor"}
@inject ITypeAuthService TypeAuth

@if (TypeAuth.CanRead(ShopActions.Invoices))
{
    <h1>Invoice 1042</h1>

    <button disabled="@(!TypeAuth.CanWrite(ShopActions.Invoices))">Save</button>

    @if (TypeAuth.CanDelete(ShopActions.Invoices))
    {
        <button>Delete</button>
    }
}
```

It is the same `ITypeAuthService` as in the API, with the same answers. [Rows](../concepts/rows.md) and [values](../concepts/values.md) work the same way:

```razor
<MudNumericField @bind-Value="discount"
                 Max="@TypeAuth.AccessValue(ShopActions.MaxDiscount)" />
```

Hide a thing that the user never needs. Disable a thing that they know from a colleague, so that they can see that it exists.

## After a sign-in

TypeAuth reads the claims again when your provider calls `NotifyAuthenticationStateChanged`. Two things matter:

**Start TypeAuth before the first page.** The line with `GetRequiredService` above does that. Without it, the page can draw itself before TypeAuth has read the new claims. The user then signs in and still sees the page without their buttons, until something draws it again.

**Return the state from memory.** TypeAuth does not wait for `GetAuthenticationStateAsync`. Your provider must return a finished task:

```csharp
public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
    Task.FromResult(current);
```

Load the token first, then change `current` and notify.

> [!WARNING] The browser is not the lock
> In Blazor WebAssembly, a person can change the code that runs on their computer. Protect the data [in the API](aspnetcore.md).
