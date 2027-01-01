---
title: Move to 2.0
description: What changes when you move from TypeAuth 1 to TypeAuth 2.
weight: 6
---

TypeAuth 2.0 came out in October 2026. Most apps need to change only their text actions. Access trees that you stored keep working: the format is the same.

## Text actions need a rule

Every text action now has a `TextCombine` as its second argument. It says [how two values join](../concepts/values.md#text). Old code does not build, and the message names the new form.

| TypeAuth 1 | TypeAuth 2 |
|---|---|
| `new TextAction(name, description, min, max, comparer)` | `new TextAction(name, TextCombine.Pick(comparer), description, min, max)` |
| `new TextAction(name, description, min, max, null, merger)` | `new TextAction(name, TextCombine.List(separator, covers), description, min, max)` |
| `new TextAction(name, description, min, max)` | Choose `Pick`, `List` or `UnionList` |

`DynamicTextAction` changes in the same way. `DecimalAction` and `DynamicDecimalAction` stay as they are.

In version 1, a text action without a rule took the value of the **last** role. That depended on the order of the roles, so it is gone.

## The order of roles no longer matters

Version 2 gives the same access for the same roles, in every order.

## Giving access is stricter

- **A role that goes past the person who gives it is refused in more cases.** `FindInAccessibleActionsOn` now also looks at rows, at numbers for each row, and at every kind of text.
- **A save keeps what the person could not have given.** A manager with a discount of 20 cannot lower a role from 90 to 10.
- **Access to a whole group** can be given only by a person who has it on that group or above it.
- **`GenerateAccessTree` takes one access tree.** With a context of several, it throws an `InvalidOperationException` (since 2.0.1).

## New in version 2

- [`GenerateAccessTreeWithReport`](../admin/give-access.md#tell-the-person-what-happened) says what a save left out and what it kept.
- [`CanChangeAccessValue`](../admin/edit.md#lock-what-the-person-cannot-change) says if a person may change a value.
- [`TextCombineAssert.OrderIndependent`](../concepts/values.md#test-your-own-rule) tests your own rule.
- [`Covers`](../concepts/values.md#is-this-value-inside-what-the-user-has) compares a value with what the user has.

## Since 2.0.8

A `null` row id means the unassigned row in every call, also in `AccessValue` and `Covers`.

## .NET versions

`ShiftSoftware.TypeAuth.Core` still works with .NET Standard 2.0. The ASP.NET Core and Blazor packages follow the newest .NET version: now .NET 11.
