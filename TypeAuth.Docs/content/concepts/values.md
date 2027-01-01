---
title: Text and number values
description: Number and text actions, such as a maximum discount or working hours, and the rules that join and compare them.
weight: 5
---

Some permissions are not a yes or a no. "How much discount can this cashier give?" has a number as the answer.

## Numbers

```csharp
public static readonly DecimalAction MaxDiscount =
    new("Maximum discount", "In percent", 0, 100);
```

The two numbers are the **minimum** and the **maximum**:

- **Minimum:** the value of a user who has nothing. Here 0.
- **Maximum:** the value of a user with full access. Here 100.

```csharp
if (discount > typeAuth.AccessValue(ShopActions.MaxDiscount))
    return BadRequest("The discount is more than you can give.");
```

With several roles, the highest number wins.

> [!NOTE] Always give a minimum and a maximum
> Without a minimum, `AccessValue` gives `null` to a user who has nothing. In C#, `discount > null` is **false**, so the check above would let every discount through.

## Text

A text can mean anything, so you say how two values join. That rule is the second argument, and you must give one:

```csharp
public static readonly TextAction WorkingHours =
    new("Working hours", TextCombine.UnionList(", "), maximumAccess: "00:00-24:00");
```

| Rule | With two roles | Use it for |
|---|---|---|
| `TextCombine.UnionList(separator)` | The user has both values, as a list | Working hours, codes, tags |
| `TextCombine.List(separator, covers)` | Both values. You say when one value includes another | Folders: `/photos` includes `/photos/summer` |
| `TextCombine.Pick(winner)` | One value wins. You choose which | Levels: none, low, medium, high |
| `TextCombine.MaxDecimal` | The highest number | `DecimalAction` uses it |

```csharp {from="CoreExamples.cs:rules"}
```

## Is this value inside what the user has?

`Covers` uses the same rule:

```csharp {from="CoreExamples.cs:covers"}
```

Change what the user has:

```live
{ "ShopActions": { "MaxDiscount": 10, "WorkingHours": "08:00-12:00" } }
? Covers(ShopActions.MaxDiscount, 5)
? Covers(ShopActions.MaxDiscount, 20)
? Covers(ShopActions.WorkingHours, "08:00-12:00")
? Covers(ShopActions.WorkingHours, "13:00-16:00")
```

It works for numbers too:

```csharp {from="CoreExamples.cs:covers-number"}
```

> [!NOTE]
> In C#, `Covers` is a method of `TypeAuthContext`. The `ITypeAuthService` interface does not have it.

## Test your own rule

With `Pick`, the winner must be the same in both orders: `winner(a, b)` and `winner(b, a)`. If not, a user's access changes with the order of their roles. The compiler cannot see that mistake, so write one test:

```csharp {from="CoreExamples.cs:order-test"}
```

`OrderIndependent` joins the values in every order, and throws when two orders give different results. It takes up to 8 values.

> [!NOTE] JavaScript needs your rule too
> The functions of `Pick` and `List` cannot be exported from C#. Write the same function in JavaScript. See [rules](../platforms/javascript.md#your-own-text-rules).
