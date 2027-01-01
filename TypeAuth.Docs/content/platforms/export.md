---
title: Export for JavaScript
description: Write your C# action trees as JSON and TypeScript for TypeAuth JS, on every build.
weight: 4
---

Your permissions are C# classes. JavaScript cannot read those, so a tool writes them as two files:

| File | For |
|---|---|
| `action-trees.ts` | TypeScript and bundlers. You write `ShopActions.Invoices`, with the same compiler checks as in C#. |
| `action-trees.json` | Apps without a bundler. |

<div class="ta-flow">
<div class="ta-box"><span class="ta-box__tag">You write</span><code>ShopActions.cs</code></div>
<div class="ta-flow__op">→</div>
<div class="ta-box"><span class="ta-box__tag">The build runs</span><code>TypeAuth.ActionTreeExport</code></div>
<div class="ta-flow__op">→</div>
<div class="ta-box ta-box--yes"><span class="ta-box__tag">Your web app uses</span><code>action-trees.ts</code></div>
</div>

## On every build

Add the package to the project that holds your action trees, and say where the files go:

```xml {title="MyShop.Shared.csproj"}
<PropertyGroup>
  <TypeAuthExportFolder>../my-app/src/generated</TypeAuthExportFolder>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="ShiftSoftware.TypeAuth.ActionTreeExport" Version="2.0.9"
                    PrivateAssets="all" />
</ItemGroup>
```

Now each build writes the files again when your C# changed. Put the two files in git, so that the web app builds without .NET.

| Property | What it does |
|---|---|
| `TypeAuthExportFolder` | The folder for the two files, from the folder of the project. Without it, nothing is exported. |
| `TypeAuthExportName` | The file name without its ending. The default is `action-trees`. |
| `TypeAuthExportTrees` | Which action trees to export, with `;` between them. The default is all of them. |

The tool needs the .NET 11 runtime on the computer that builds. Your project can target an older one.

## By hand

From a copy of the [TypeAuth repository](https://github.com/ShiftSoftware/TypeAuth):

```sh
dotnet run --project TypeAuth.ActionTreeExport -- --source path/to/MyShop.Shared --out path/to/my-app/src/generated
```

| Option | What it does |
|---|---|
| `--source` | A `.cs` file, or a folder with its subfolders. You can repeat it. |
| `--out` | The folder for the two files. |
| `--tree` | One action tree to export, by its class name. You can repeat it. The default is all of them. |
| `--define` | The symbols of your build, for code with `#if`. |
| `--name` | The file name without its ending. The default is `action-trees`. |

## What you get

For the shop in these docs:

```ts {title="action-trees.ts (a part)"}
export const ShopActions = {
  Stock: {
    Counts: ShopActions$Stock$Counts,
  },
  Invoices: ShopActions$Invoices,
  Orders: ShopActions$Orders,
  Reports: ShopActions$Reports,
  SeeCostPrice: ShopActions$SeeCostPrice,
  MaxDiscount: ShopActions$MaxDiscount,
  WorkingHours: ShopActions$WorkingHours,
} as const;
```

## When it stops

The tool reads your source code. It does not run it. When it cannot be sure what an action is, it stops with an error, and the build fails. It never writes a guess.

- An action field must use `new` with one of the TypeAuth action types, or a static method that returns one.
- The minimum, the maximum and the `TextCombine` must be constants. A `TextCombine` can also be a static field.
- A static constructor in an action tree can only call `Expand`. The names of the rows are not exported.
- A name or a description that is not a constant is exported as `null`, with a warning.

## Action trees from several projects

Each project exports its own. Join them in the web app:

```ts
import { actionTrees as app } from './generated/action-trees';
import { actionTrees as library } from './generated/library-action-trees';

const typeAuth = createTypeAuth(user.accessTrees, [...app.trees, ...library.trees]);
```
