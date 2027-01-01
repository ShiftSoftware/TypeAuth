---
description: Protect controllers and minimal APIs with TypeAuth, and check permissions in your own code.
---

# ASP.NET Core

```sh
dotnet add package ShiftSoftware.TypeAuth.AspNetCore
```

## Set it up

TypeAuth starts where your sign-in ends. Use your normal sign-in, such as a JWT bearer token, then register your action trees:

```csharp title="Program.cs"
using ShiftSoftware.TypeAuth.AspNetCore.Extensions;

--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:setup"
```

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:pipeline"
```

TypeAuth reads the access trees from the claims of the user. The type of the claim is `TypeAuthClaimTypes.AccessTree`, which is `ShiftSoftware/TypeAuth/Claims/AccessTree`. There is one claim for each role. [How to put them in the token](../start/full-app.md#2-put-the-access-trees-in-the-token).

`ITypeAuthService` is made one time for each request, when something first asks for it.

## Controllers

```csharp
using ShiftSoftware.TypeAuth.AspNetCore;

--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:controller"
```

The attribute takes the action tree as its type, and the name of the action with `nameof`. It works on a method and on a class. With one on each, the user needs both.

## Minimal APIs

```csharp
using ShiftSoftware.TypeAuth.AspNetCore.EndpointFilters;

--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:minimal"
```

They work on a single endpoint and on a group.

| Method | For |
|---|---|
| `RequireTypeAuthRead(action)` | Read, read-write and read-write-delete actions |
| `RequireTypeAuthWrite(action)` | Read-write and read-write-delete actions |
| `RequireTypeAuthDelete(action)` | Read-write-delete actions |
| `RequireTypeAuth(action, access)` | Any access, such as `Access.Maximum` for a yes-or-no action |

## The answers

| The caller | The answer |
|---|---|
| is not signed in | `401 Unauthorized` |
| is signed in, without the permission | `403 Forbidden` |
| has the permission | The endpoint runs |

!!! tip "Keep RequireAuthorization on endpoints that read a body"
    A minimal API reads the body before the TypeAuth filter runs. Without `RequireAuthorization`, a stranger who sends a broken body gets `400`, not `401`:

    ```csharp
    --8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:require-authorization"
    ```

## Check in your own code

Some checks need data that only your code has: which warehouse, or how much discount. Ask for `ITypeAuthService`:

```csharp
--8<-- "TypeAuth.AspNetCore.Tests/Docs/WebExamples.cs:inject"
```

Use this way for every [action with rows](../concepts/rows.md). The attribute and `RequireTypeAuth` do not know which row, so they work only with actions without rows. With a dynamic action they throw an `InvalidCastException`.

## A library with its own action tree

A library can add its action tree and leave your `AddTypeAuth` call as it is:

```csharp
services.Configure<TypeAuthAspNetCoreOptions>(options => options.AddActionTree<LibraryActions>());
```

Registering the same tree twice does no harm.
