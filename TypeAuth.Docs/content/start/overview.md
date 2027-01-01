---
title: What is TypeAuth?
description: What TypeAuth is, what problem it solves, and the two parts that you work with.
weight: 1
---

TypeAuth answers one question: **can this user do this?**

You write each permission one time, as a C# field. TypeAuth then checks that field everywhere: in your API, in Blazor and in the browser. A spelling mistake in a permission is a build error, not a button that never appears.

```csharp
if (typeAuth.CanDelete(ShopActions.Invoices))
    DeleteInvoice();
```

## Two parts and a check

<div class="ta-flow">
<div class="ta-box">

<span class="ta-box__tag">Action tree: a C# class</span>
**What can people do in this app?**

You write it. It is the same for every user.

</div>
<div class="ta-flow__op">+</div>
<div class="ta-box">

<span class="ta-box__tag">Access tree: JSON</span>
**What can this user do?**

An administrator chooses it. Each role or user has one.

</div>
<div class="ta-flow__op">→</div>
<div class="ta-box ta-box--yes">

<span class="ta-box__tag">The check: TypeAuth</span>
**Yes, no, or a value**

`CanDelete(ShopActions.Invoices)`

</div>
</div>

**An action tree** is a class with one static field for each permission:

```csharp {from="ShopActions.cs:shop"}
```

**An access tree** is JSON with the same names. This user can see and change invoices, but not delete them:

```json
{
  "ShopActions": {
    "Invoices": ["r", "w"],
    "Stock": { "Counts": ["r"] }
  }
}
```

**The check** joins the two. What is not in the access tree is a no.

```live
{ "ShopActions": { "Invoices": ["r", "w"], "Stock": { "Counts": ["r"] } } }
? CanRead(ShopActions.Invoices)
? CanWrite(ShopActions.Invoices)
? CanDelete(ShopActions.Invoices)
? CanWrite(ShopActions.Stock.Counts)
```

## Why not text or numbers?

Many apps keep permissions as text (`"invoices.delete"`) or numbers. That works until somebody writes `"invoice.delete"`. The code compiles, the check gives no, and nobody knows why.

With TypeAuth, the compiler knows every permission:

```text
typeAuth.CanWrite(ShopActions.Invocies);
error CS0117: 'ShopActions' does not contain a definition for 'Invocies'
```

It also knows what each permission can hold. `Reports` is a `ReadAction`, so nobody can ask if the user may write it:

```text
typeAuth.CanWrite(ShopActions.Reports);
error CS1503: cannot convert from 'ReadAction' to 'ReadWriteAction'
```

You also get the normal tools of your editor: find all uses of a permission, and rename it in one step.

> [!WARNING] A new name in C# is a new name in the JSON
> The access trees that you stored keep the old name. If you rename a field that people already have access to, change the stored access trees too.

## What you can do with it

| You want | TypeAuth has |
|---|---|
| Read, write and delete on a screen | [Action types](../concepts/action-types.md) |
| A limit, such as a maximum discount | [Number and text values](../concepts/values.md) |
| Access to some warehouses, not to all | [Access to rows](../concepts/rows.md) |
| Only those rows from the database | [A filter for LINQ queries](../concepts/filter-queries.md) |
| One user with several roles | [Several roles](../concepts/several-roles.md) |
| A 401 or 403 from an API | [ASP.NET Core](../platforms/aspnetcore.md) |
| Hidden or disabled buttons | [Blazor](../platforms/blazor.md) and [JavaScript](../platforms/javascript.md) |
| A screen where a manager gives access | [Administration](../admin/edit.md) |

## What TypeAuth does not do

- **It does not sign people in.** It works after sign-in, with a user that you already know. Use any sign-in that you like.
- **It does not store roles.** You keep the JSON of each role or user in your own database. You can put it in the token.
- **It does not protect data in the browser.** In the browser it shows and hides things. Your server must check again. See the [security notes](../reference/security.md).

## The packages

| Package | Use it in | Needs |
|---|---|---|
| [`ShiftSoftware.TypeAuth.Core`](https://www.nuget.org/packages/ShiftSoftware.TypeAuth.Core) | Any .NET project | .NET Standard 2.0 |
| [`ShiftSoftware.TypeAuth.AspNetCore`](https://www.nuget.org/packages/ShiftSoftware.TypeAuth.AspNetCore) | A web API | .NET 11 |
| [`ShiftSoftware.TypeAuth.Blazor`](https://www.nuget.org/packages/ShiftSoftware.TypeAuth.Blazor) | A Blazor app | .NET 11 |
| [`@shift-software/typeauth-js`](https://www.npmjs.com/package/@shift-software/typeauth-js) | A JavaScript or TypeScript app in the browser | ES modules |
| [`ShiftSoftware.TypeAuth.ActionTreeExport`](https://www.nuget.org/packages/ShiftSoftware.TypeAuth.ActionTreeExport) | The project with your action trees, to write them for JavaScript | The .NET 11 runtime |

[Write your first check](quick-start.md)
[Try it in the browser](../playground.md)
{.buttons}
