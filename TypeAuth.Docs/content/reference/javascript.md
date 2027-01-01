---
title: JavaScript API
description: Every function of TypeAuth JS, with a short example for each.
weight: 2
---

```sh
npm install @shift-software/typeauth-js
```

These examples use the shop of these docs, in TSX. [How to start](../platforms/javascript.md).

## createTypeAuth

```ts
const typeAuth = createTypeAuth(accessTrees, actionTrees, options);
```

| Argument | What it is |
|---|---|
| `accessTrees` | One JSON text, a list of them, or nothing. Nothing gives no access. |
| `actionTrees` | The exported document, or a list of its `trees` |
| `options.rules` | [Your own text rules](#rules), by the path of the action |
| `options.unitTest` | `true` in a unit test in Node. Never in an app. |

> [!NOTE] Pass `actionTrees`, not `ShopActions`
> `ShopActions` holds the actions that you check. To use only some action trees: `createTypeAuth(accessTrees, actionTrees.trees.filter((tree) => tree.id === 'ShopActions'))`.

## Checks

### canRead

Can the user see it?

```tsx
{typeAuth.canRead(ShopActions.Invoices) && <a href="/invoices">Invoices</a>}
```

### canWrite

Can they add or change it?

```tsx
<button disabled={!typeAuth.canWrite(ShopActions.Invoices)}>Save</button>
```

### canDelete

Can they delete it?

```tsx
{typeAuth.canDelete(ShopActions.Invoices) && <button>Delete</button>}
```

### canAccess

Is this yes-or-no permission on?

```tsx
{typeAuth.canAccess(ShopActions.SeeCostPrice) && <td>{item.costPrice}</td>}
```

### can

Any access, by its letter: `'r'`, `'w'`, `'d'` or `'m'`.

```tsx
<button disabled={!typeAuth.can(ShopActions.Orders, 'w')}>New order</button>
```

### accessValue

The value that they have: a number for a decimal action, and a text for a text action.

```tsx
<p>You can give up to {typeAuth.accessValue(ShopActions.MaxDiscount)}%</p>
```

### covers

Is this value inside theirs?

```tsx
<button disabled={!typeAuth.covers(ShopActions.MaxDiscount, discount)}>Apply</button>
```

Use `covers` to compare a number. It compares in the same way as `decimal` in C#, and JavaScript numbers keep only about 15 digits.

## One row

Every check above takes the id of a row after its other arguments. After that come the user's own ids, if you use the [self row](../concepts/rows.md#my-own-row).

```ts
typeAuth.canWrite(ShopData.Warehouses, '7');
typeAuth.canWrite(ShopData.Warehouses, '7', user.warehouseId);
typeAuth.canWrite(ShopData.Warehouses, null);                     // the unassigned row
typeAuth.can(ShopData.Warehouses, 'w', '7');
typeAuth.accessValue(ShopData.DiscountByWarehouse, '7');
typeAuth.covers(ShopData.DiscountByWarehouse, 15, '7');           // the value, then the row
```

| The id | What happens |
|---|---|
| a text | That row |
| `null` | The unassigned row |
| missing or `undefined` | A `TypeError` |
| an id for an action without rows | A `TypeError` |

`can(action, access)` with no id is allowed. It asks: does the user have this on every row?

## Rows

### getReadableItems, getWritableItems, getDeletableItems

The rows that the user can read, change or delete.

```ts
const readable = typeAuth.getReadableItems(ShopData.Warehouses);
const visible = orders.filter((order) => readable.hasAccessTo(order.warehouseId));
```

### getAccessibleItems

The rows with the access that you choose.

```ts
const drawers = typeAuth.getAccessibleItems(ShopData.CashDrawers, (access) => access === 'm');
```

### getAccessibleItemsByAccess

All of them in one call: `read`, `write`, `delete`, `maximum`, or `for(access)`.

```tsx
const warehouses = typeAuth.getAccessibleItemsByAccess(ShopData.Warehouses);

<button disabled={!warehouses.delete.hasAccessTo('7')}>Delete</button>
```

### The result

| Member | Meaning |
|---|---|
| `wildCard` | `true`: every row |
| `accessibleIds` | The ids, when it is not every row. Do not show this list as it is: the unassigned row is in it with a long key. Ids that are whole numbers come first. |
| `hasAccessTo(id)` | Is this row in it? |
| `hasAccessTo(converter, ...ids)` | Is one of these ids in it? `null` is the unassigned row. |
| `convertIds(converter)` | The ids in your type. `null` is every row, and `[]` is no row. |

```ts
readable.hasAccessTo((id) => id, move.fromWarehouseId, move.toWarehouseId);
```

`convertIds(Number)` reads plain numbers only. For other ids, keep the text: `convertIds((id) => id)`.

## Find an action

### findActionTreeNode

An action or an action tree by its path, or `null`.

```tsx
<h1>{typeAuth.findActionTreeNode('ShopActions.Invoices')?.name}</h1>
```

## Text rules {#rules}

For a text action whose C# rule is a function: the same function in JavaScript.

```ts {from="docs.test.js:rules"}
```

## Errors

| Error | When |
|---|---|
| `TypeError` | A call that C# would not build, such as `canWrite` on a read action, or a missing row id |
| `TypeAuthError` | A text action needs a rule and has none, or the code runs on a server |

## ACCESS_TREE_CLAIM

The name of the claim in the token: `ShiftSoftware/TypeAuth/Claims/AccessTree`.

```ts
const accessTrees = claims[ACCESS_TREE_CLAIM];
```

## Differences from C#

Every check gives the same answer as in C#. The tests compare them. These parts are different:

| C# | JavaScript |
|---|---|
| `AddTypeAuth`, `TypeAuthContextBuilder` | `createTypeAuth` |
| Reads the claims itself, and again after a sign-in | You pass the access trees, and call `createTypeAuth` again |
| `[TypeAuth]` and `RequireTypeAuth` | Not there. Servers use TypeAuth in .NET. |
| `WhereAccessible` | Use `convertIds` or `hasAccessTo` |
| `Expand` gives names to rows | Not there. Your app has the names in its own data. |
| `AccessValue` gives a `decimal` | `accessValue` gives a JavaScript number |
| Editing and comparing access trees | Not there. Do that in .NET. |

Three small things in the JSON. Comments, single quotes and a comma after the last item work in C#, and not in JavaScript. An old browser can lose how a very large number was written. And a text that looks like a date and time, such as `"2026-01-01T00:00:00"`, changes its form in C#, and JavaScript keeps it.
