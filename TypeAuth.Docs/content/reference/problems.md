---
title: Problems and answers
description: Common mistakes with TypeAuth, why they happen, and how to fix them.
weight: 4
---

## The user has the role, but the check says no

Look at these, in this order:

1. **Is the action tree registered?** `AddActionTree<ShopActions>()` must be in the setup of the API **and** of the Blazor app.
2. **Does the name match?** The JSON uses the class and field names, not the names for people: `ShopActions`, not `Shop`. Names that do not match are ignored.
3. **Is the token old?** The user keeps the old access until the token is renewed. Sign out and in again.
4. **Is the claim in the token?** The type must be exactly `ShiftSoftware/TypeAuth/Claims/AccessTree`.
5. **Is it the right letter?** See the next two questions.

## The user can write, but cannot read

Each access stands alone. `["w"]` gives only write. Use `["r", "w"]`.

## The role has r, w and d on the whole group, but a yes-or-no action says no

Yes-or-no, number and text actions need `"m"`. For full access, write `["r", "w", "d", "m"]`. [More about groups](../concepts/access-trees.md#access-to-a-whole-group).

## `cannot convert from 'DynamicReadAction' to 'ReadAction'`

The action has rows, so the check needs a row id: `CanRead(ShopData.Warehouses, id)`.

## `InvalidCastException` in the API

`[TypeAuth]` or `RequireTypeAuth` was used with a dynamic action. They do not know which row. [Check in your own code](../platforms/aspnetcore.md#check-in-your-own-code).

## `No Such Action` in the API

The name in the attribute is not in the class. Use `nameof(ShopActions.Invoices)` in place of text, and the compiler finds the mistake first. For a group, use the inner class: `[TypeAuth<ShopActions.Stock>(nameof(ShopActions.Stock.Counts), Access.Write)]`.

## The person with full access sees an empty list

The code reads `AccessibleIds` and not `WildCard`. For every row, the list is empty and `WildCard` is true. Use [`WhereAccessible`](../concepts/filter-queries.md).

## Everybody sees every row

The code skips the filter when the list of ids is empty. An empty list means **no rows**. Only `null` from `ConvertIds` means every row.

## The buttons are missing right after sign-in in Blazor

1. **Does the component use the sign-in state?** Blazor does not draw it again without that.
2. **Does your provider load the token first?** It must call `NotifyAuthenticationStateChanged` after that.

See [after a sign-in](../platforms/blazor.md#after-a-sign-in).

## `TextAction` does not build after the move to 2.0

It needs a rule as its second argument. See [move to 2.0](move-to-2.md#text-actions-need-a-rule).

## A save throws `InvalidOperationException`

`GenerateAccessTree` works on a context of **one** access tree. Edit each role on its own.

## JavaScript: `row id` in a `TypeError`

The id is `undefined`. Most often the property has another name, or the record is not loaded yet. For a record without a row, pass `null`.

## JavaScript: `TypeAuthError` about servers

The code ran in Node, for example while a server draws the page first. [Call it in the browser only](../platforms/javascript.md#only-in-the-browser).

## Can a role take access away?

No. More roles never mean less access. Make a smaller role in place of a "deny". [Why](../concepts/several-roles.md#the-rule-more-roles-never-less-access).

## Can I use it with my own sign-in?

Yes. TypeAuth needs only the access trees of the user: as claims in ASP.NET Core and Blazor, and as text everywhere else.
