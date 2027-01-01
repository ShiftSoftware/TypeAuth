---
title: Test your permissions
description: Give a user any permission in a unit test, an API test and a JavaScript test.
weight: 5
---

You do not need a database or a sign-in to test a permission. Write the access tree in the test.

## A unit test

`TypeAuthContext` is an `ITypeAuthService`, so you can pass it to your own class:

```csharp
ITypeAuthService typeAuth = new TypeAuthContext(
    """{ "ShopActions": { "Invoices": ["r"], "MaxDiscount": 10 } }""",
    typeof(ShopActions));

var controller = new OrdersController(typeAuth);
```

For several roles, pass a list of texts.

Useful access trees for tests:

| Access tree | The user |
|---|---|
| `{}` | can do nothing |
| `["r", "w", "d", "m"]` | can do everything |
| `["r"]` | can read everything, and change nothing |

## An API test

Put the claim on the test user, with your test sign-in or a token that the test signs:

```csharp
new Claim(TypeAuthClaimTypes.AccessTree, """{ "ShopActions": { "Invoices": ["r"] } }""")
```

Test three callers for each endpoint: nobody (401), a user without the permission (403), and a user with it (200).

## A JavaScript test

```ts
const user = '{"ShopActions":{"Invoices":["r"]}}';
const typeAuth = createTypeAuth(user, actionTrees, { unitTest: true });
```

`unitTest` lets it run in Node. Never use it in an app.

## Your own text rules

If you wrote a rule with `TextCombine.Pick`, [test that the order of the roles does not matter](../concepts/values.md#test-your-own-rule).
