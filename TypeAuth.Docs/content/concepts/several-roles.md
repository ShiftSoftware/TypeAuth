---
title: Several roles
description: How TypeAuth joins the access trees of a user who has several roles.
weight: 4
---

A user often has more than one role. Give TypeAuth the access tree of each one. It joins them.

```csharp {from="CoreExamples.cs:roles"}
```

## The rule: more roles, never less access

| Kind of action | The user gets |
|---|---|
| Read, write, delete, yes or no | Yes, if **one** role gives it |
| A number | The **highest** number |
| A text | What the [rule of the action](values.md) says: the better value, or both |
| Rows | The rows of **all** the roles |

Two things follow from this:

- **A role cannot take access away.** There is no "deny". If a cashier must not delete invoices, do not give them a role that deletes invoices.
- **The order does not matter.** Cashier and then shift manager gives the same as shift manager and then cashier.

```live
# Cashier
{ "ShopActions": { "Invoices": ["r"], "MaxDiscount": 10, "WorkingHours": "08:00-12:00" } }
# Shift manager
{ "ShopActions": { "Invoices": ["r", "w"], "MaxDiscount": 25, "WorkingHours": "13:00-16:00" } }
? CanWrite(ShopActions.Invoices)
? CanDelete(ShopActions.Invoices)
? AccessValue(ShopActions.MaxDiscount)
? AccessValue(ShopActions.WorkingHours)
```

## One access tree for each claim

In a token, each role has its own claim of the type `TypeAuthClaimTypes.AccessTree`. ASP.NET Core, Blazor and JavaScript read all of them.

Do not join the JSON of two roles yourself. TypeAuth does it, and one access tree cannot always hold what two of them give together.

## Roles and users

TypeAuth does not know what a role is. It knows access trees. So you can also give one user something extra: store an access tree with the user, and add it to those of the roles.

[Turn roles on and off in the playground](../playground.md)
{.buttons}
