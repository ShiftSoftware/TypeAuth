---
title: Security notes
description: What TypeAuth protects, what it does not, and how to use it safely.
weight: 5
---

## The server decides

Checks in Blazor WebAssembly and JavaScript are for the screen. Anybody can change a page on their own computer. Each endpoint that gives or changes data needs its own check, [on the server](../platforms/aspnetcore.md).

## No is the default

- An action that is not in the access tree gives a no.
- A user without access trees can do nothing.
- A context that is not ready yet gives a no.
- Names and letters that TypeAuth does not know give nothing.

## Trust the source of the access tree

TypeAuth believes the JSON that it gets. So the JSON must come from your database or from a signed token, never from the request. ASP.NET Core checks the signature of a token before TypeAuth reads it.

## The token

- **It can be read.** The user can see their own access tree, and the names in it.
- **It can be old.** A change of a role reaches the user when the token is renewed. Keep its life short, such as 15 minutes, and renew it with a refresh token.
- **It can be big.** Each row that a user has is in the token. For hundreds of rows, think about a role that gives every row, or about reading the access trees on the server.

## People who give access

A screen where one person gives access to another is the most important one to protect. Use [`GenerateAccessTree` with the person who saves](../admin/give-access.md), on the server. Without it, a manager can give themselves everything.

## Check the row too

An endpoint such as `GET /orders/42` needs two checks: can this user read orders, and can they reach the warehouse of order 42? The attribute does the first. [Your code does the second](../platforms/aspnetcore.md#check-in-your-own-code).

## Access to a whole group

Letters on a group give new actions by themselves. That is right for the owner of the shop. For others, give the single actions.

## Report a problem

If you find a security problem, please do not open a public issue. Write to us through [shift.software](https://shift.software).
