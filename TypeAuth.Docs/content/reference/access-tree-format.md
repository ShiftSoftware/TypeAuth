---
title: Access tree format
description: Every form that the JSON of an access tree can have.
weight: 3
---

An access tree is one JSON value. For what it means, see [access trees](../concepts/access-trees.md).

## The whole tree

| Form | Meaning |
|---|---|
| An object | One property for each action tree, with the class name |
| A list of letters | That access to every registered action tree |
| `{}`, an empty text or `null` | No access |

## The value of a name

| The name is | You can write | Meaning |
|---|---|---|
| a group | an object | The actions and groups inside it |
| a group | a list of letters | That access to everything inside it, also to what you add later |
| an action | a list of letters | That access |
| a number or text action | a number or a text | That value |
| a number or text action | `["m"]` | The maximum of the action |
| a dynamic action | an object | One property for each row id. Each value is a list of letters, a number or a text |
| a dynamic action | a list of letters | That access to every row |

```json
{
  "ShopActions": {
    "Invoices": ["r", "w", "d"],
    "SeeCostPrice": ["m"],
    "MaxDiscount": 12.5,
    "WorkingHours": "08:00-16:00",
    "Stock": ["r", "w"]
  },
  "ShopData": {
    "Warehouses": {
      "1": ["r", "w"],
      "3": ["r"]
    },
    "DiscountByWarehouse": { "1": 15 }
  }
}
```

## The letters

TypeAuth writes the letters. It also reads the names and the numbers:

| Letter | Name | Number | Access |
|---|---|---|---|
| `"r"` | `"Read"` | `1` | `Access.Read` |
| `"w"` | `"Write"` | `2` | `Access.Write` |
| `"d"` | `"Delete"` | `3` | `Access.Delete` |
| `"m"` | `"Maximum"` | `4` | `Access.Maximum` |

A letter that TypeAuth does not know is ignored.

## Special rows

| Key | The row | In C# |
|---|---|---|
| `_shift_software_type_auth_core_self_reference` | The user's own row | `TypeAuthContext.SelfReferenceKey` |
| `_shift_software_type_auth_core_empty_or_null` | Records without a row ("unassigned") | `TypeAuthContext.EmptyOrNullKey` |

## Numbers

Write a number with a point, in every language: `12.5`. A text with a number, `"12.5"`, works too.

## What is refused

- Text that is not JSON throws an exception.
- An **empty list on a group**, `"Stock": []`, throws an exception. Leave the group out.

Everything else that TypeAuth does not understand gives no access.
