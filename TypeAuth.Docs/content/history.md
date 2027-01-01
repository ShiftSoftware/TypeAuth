---
title: History
description: How TypeAuth came to be, from a list on each user in 2015 to a library for .NET and JavaScript.
weight: 9
wide: true
---

It took us three attempts to get to TypeAuth. The first half of the video tells this story.

<div class="ta-video" data-video="-rbmpdyAP2U" data-title="TypeAuth: the history and the library"></div>

## Attempt 1: a list (2015)

Each user had a list of modules, with a number for each one.

| User | Module | Permission |
|---|---|---|
| Sara | Customers | 2 |
| Sara | Invoices | 2 |
| Sara | Warehouses | 1 |

0 was nothing, 1 was read, and 2 was read and write. The code asked with a text:

```csharp
UserCanWrite(user, "Invocies")
```

That line has a spelling mistake. It built without a warning, and the answer was always no.

## Attempt 2: a class (2015)

Seven months later, all the permissions were in one class. Now the compiler knew their names. The class was called `AuthorizationServer`. It was not a server.

```csharp
[PermissionAttributes(
  Description = "Access to invoices section.",
  PermissionType = PERMISSION,
  PermissionElementType = READ_WRITE_RADIO_BUTTON)]
public static AccessType InvoiceAccess(User user)
{
  return CheckAccessPermission(user, GetCurrentMethodInfo());
}
```

Each permission was a method of its own, about 16 lines with everything around it. The setup screen came from the class, and that idea stayed.

## Attempt 3: one line (2019)

A permission became one line, and its type said what a user can have on it. A role became one JSON text.

```csharp
Permission Invoices = new Permission("Invoices", ReadWriteDelete);
```

Both ideas are still in TypeAuth today. But it lived inside one framework, so only the apps of that framework could use it.

## TypeAuth (31 December 2021)

The first commit of TypeAuth came 34 minutes after midnight, on the last day of 2021. It did one thing, in its own repository, so every app could use it.

| When | What |
|---|---|
| January 2022 | One user can have several access trees |
| October 2022 | The package for ASP.NET Core |
| January 2023 | Dynamic actions, for access to rows |
| January 2023 | The package for Blazor |
| June 2023 | The setup screen in our identity dashboard |
| May 2026 | The LINQ filter for rows |
| October 2026 | TypeAuth 2.0: a rule for every text action, and the order of roles no longer matters |
| December 2026 | TypeAuth JS on npm |
| Today | You read the docs |

The code of the three attempts on this page is shortened. The ideas are as they were.

<script defer src="/assets/js/video.js"></script>
