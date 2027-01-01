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

builder.Services.AddTypeAuth(options => options
    .AddActionTree<ShopActions>()
    .AddActionTree<ShopData>());

await builder.Build().RunAsync();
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

TypeAuth reads the claims again when your provider calls `NotifyAuthenticationStateChanged`. Blazor then draws each component that uses the sign-in state. So ask for that state in a page or a menu that stays on the screen during a sign-in:

```razor {title="NavMenu.razor"}
@inject ITypeAuthService TypeAuth

@if (TypeAuth.CanRead(ShopActions.Invoices))
{
    <a href="invoices">Invoices</a>
}

@code {
    [CascadingParameter]
    private Task<AuthenticationState>? SignIn { get; set; }
}
```

The state comes from `<CascadingAuthenticationState>` in `App.razor`, or from `AddCascadingAuthenticationState()`.

TypeAuth does not wait for `GetAuthenticationStateAsync`. Load the token first, then change the state and notify. Your provider returns a finished task:

```csharp
public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
    Task.FromResult(current);

public void SignIn(ClaimsPrincipal user)
{
    current = new AuthenticationState(user);
    NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
```

> [!WARNING] The browser is not the lock
> In Blazor WebAssembly, a person can change the code that runs on their computer. Protect the data [in the API](aspnetcore.md).
