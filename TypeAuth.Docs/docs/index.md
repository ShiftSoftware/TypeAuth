---
title: TypeAuth
description: Strongly typed access control for .NET and JavaScript. Write each permission one time, as a C# field, and check it in your API, in Blazor and in the browser.
template: home.html
hide:
  - navigation
  - toc
  - footer
search:
  exclude: true
---

```csharp
[ActionTree("Shop", "What people can do")]
public class ShopActions
{
    public static readonly ReadWriteDeleteAction
        Invoices = new("Invoices");

    public static readonly BooleanAction
        SeeCostPrice = new("See cost price");

    public static readonly DecimalAction
        MaxDiscount = new("Discount", "%", 0, 100);
}
```

<!-- part -->

```json
{
  "ShopActions": {
    "Invoices": ["r", "w"],
    "MaxDiscount": 10
  }
}
```

<!-- part -->

=== "C#"

    ```csharp
    if (typeAuth.CanWrite(ShopActions.Invoices))
        Save(invoice);

    var limit = typeAuth
        .AccessValue(ShopActions.MaxDiscount);
    ```

=== "Controller"

    ```csharp
    [HttpDelete("{id}")]
    [TypeAuth<ShopActions>(
        nameof(ShopActions.Invoices), Access.Delete)]
    public ActionResult Delete(int id) =>
        NoContent();
    ```

=== "Minimal API"

    ```csharp
    app.MapDelete("/invoices/{id}", Delete)
       .RequireTypeAuthDelete(
           ShopActions.Invoices);
    ```

=== "Blazor"

    ```razor
    @if (TypeAuth.CanDelete(ShopActions.Invoices))
    {
        <button>Delete</button>
    }
    ```

=== "TypeScript"

    ```tsx
    {typeAuth.canDelete(ShopActions.Invoices) &&
      <button>Delete</button>}
    ```
