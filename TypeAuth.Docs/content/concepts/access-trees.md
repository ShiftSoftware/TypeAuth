---
title: Access trees
description: The JSON that says what one user can do, access to a whole group, and what happens with unknown names.
weight: 3
---

An access tree is JSON that says **what one user can do**. It has the same names as your [action tree](action-trees.md).

```json
{
  "ShopActions": {
    "Invoices": ["r", "w"],
    "SeeCostPrice": ["m"],
    "MaxDiscount": 10,
    "WorkingHours": "08:00-16:00",
    "Stock": {
      "Counts": ["r"]
    }
  }
}
```

An administrator chooses it, usually in a [setup screen](../admin/setup-screen.md). You store the text with the role or the user.

## The letters

| Letter | Means | Used for |
|---|---|---|
| `"r"` | read | Read, read-write and read-write-delete actions |
| `"w"` | write | Read-write and read-write-delete actions |
| `"d"` | delete | Read-write-delete actions |
| `"m"` | maximum | The yes of a yes-or-no action, and the highest value of a number or a text |

Numbers and texts stand as they are: `10`, `"08:00-16:00"`. The full list of forms is in [access tree format](../reference/access-tree-format.md).

## What is not there is a no

TypeAuth starts with no access and adds only what the access tree gives.

- An action that is not in the tree: no.
- A name that the action tree does not have: TypeAuth ignores it.
- An empty tree, or no tree: no to everything.
- A number or a text that is not there: its minimum.

So an old access tree keeps working when you add an action. It gives a no for the new one.

```live
{ "ShopActions": { "Invoices": ["r", "w"], "SeeCostPrice": ["m"], "MaxDiscount": 10 } }
? CanWrite(ShopActions.Invoices)
? CanDelete(ShopActions.Invoices)
? CanAccess(ShopActions.SeeCostPrice)
? AccessValue(ShopActions.MaxDiscount)
? CanRead(ShopActions.Orders)
```

## Access to a whole group

Put the letters on a group in place of the single actions:

```json
{ "ShopActions": { "Stock": ["r", "w"] } }
```

This user can read and write everything in `Stock`, **also the actions that you add later**.

The same works for a whole tree, and for everything:

| Access tree | Gives |
|---|---|
| `{ "ShopActions": ["r"] }` | Read on everything in the shop |
| `{ "ShopActions": ["r", "w", "d", "m"] }` | Full access to the shop |
| `["r", "w", "d", "m"]` | Full access to every registered action tree |

> [!WARNING] Each letter gives only its own kind
> `["r", "w", "d"]` on a group does **not** give its yes-or-no actions, and it leaves numbers and texts at their minimum. `["m"]` gives those, and does **not** give read, write or delete. For full access, write all four letters.

```live
{ "ShopActions": ["r", "w", "d"] }
? CanDelete(ShopActions.Invoices)
? CanWrite(ShopActions.Stock.Counts)
? CanAccess(ShopActions.SeeCostPrice)
? AccessValue(ShopActions.MaxDiscount)
```

## Where it comes from

<div class="ta-flow">
<div class="ta-box"><span class="ta-box__tag">Your database</span>One access tree for each role or user</div>
<div class="ta-flow__op">→</div>
<div class="ta-box"><span class="ta-box__tag">The sign-in token</span>One claim for each access tree</div>
<div class="ta-flow__op">→</div>
<div class="ta-box ta-box--yes"><span class="ta-box__tag">TypeAuth</span>In the API and in the browser</div>
</div>

You do not need a token. In a console app or a test, give the JSON to `TypeAuthContextBuilder`, as in [your first check](../start/quick-start.md).

> [!NOTE] A change needs a new token
> When an administrator changes a role, a signed-in user still has the old token. They get the new access when the token is renewed. Keep the life of a token short.

[Change an access tree in the playground](../playground.md)
{.buttons}
