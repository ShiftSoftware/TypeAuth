# TypeAuth JS

TypeAuth's permission checks for any JavaScript app: given a user's access trees and the app's action trees, it
answers the same questions as C#'s `TypeAuthContext` (`canRead`, `canWrite`, `canDelete`, `canAccess`, `accessValue`,
`covers`), with the same answers. Editing and saving access trees stay in .NET.

It decides what the UI shows. The server still checks every permission: anyone can change code that runs in a browser.

TypeScript, built to ES modules with type declarations (`npm run build` writes `dist/`). No runtime dependencies. It
ships on npm as `@shift-software/typeauth-js`, and jsDelivr serves it from there.

```sh
npm install @shift-software/typeauth-js
```

```js
import { createTypeAuth } from '@shift-software/typeauth-js';
import { actionTrees, CRMActions } from './generated/action-trees.ts';

const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

if (typeAuth.canWrite(CRMActions.Customers)) showSaveButton();
```

Without a bundler, import it from jsDelivr and read the exported JSON. `@latest` always serves the newest release:

```html
<script type="module">
  import { createTypeAuth } from 'https://cdn.jsdelivr.net/npm/@shift-software/typeauth-js@latest/dist/index.js';

  const actionTrees = await (await fetch('/action-trees.json')).json();
  const typeAuth = createTypeAuth(user.accessTrees, actionTrees);
</script>
```

## Action trees

Action trees are C# classes, so JavaScript gets them from `TypeAuth.ActionTreeExport`, a console tool in this repository.
It reads the C# source with Roslyn, the way `TypeAuthContext` reads the classes by reflection, and writes two files:

- `action-trees.json`: every tree and action, with its path, name, description, type and, for text actions, minimum,
  maximum and combine rule.
- `action-trees.ts`: the same document as `actionTrees`, and each root tree as a named export, so that code writes
  `canRead(CRMActions.Customers)` and TypeScript refuses `canWrite` on a read-only action.

```sh
dotnet run --project TypeAuth.ActionTreeExport -- --source path/to/MyApp.Shared --out src/generated
```

| Option | Does |
|---|---|
| `--source` | A `.cs` file, or a folder read with its subfolders (`bin` and `obj` are skipped). Repeat it for several. |
| `--out` | The folder the two files are written to. |
| `--tree` | A root tree by full or simple class name, in the order given. Without it: every class marked `[ActionTree]` that is not nested in another one. |
| `--define` | The symbols the app is built with (its `DefineConstants`), which decide what `#if` keeps. Repeat it, or separate them with `;` or a comma. |
| `--name` | The file name without extension. Default `action-trees`. |

Without `--define` no symbol is defined, as in a compiler given none, and code that an `#if` leaves out of a tree is
reported as a warning.

It stops with an error rather than write something it can't read exactly: an action field must be initialized with
`new` and one of TypeAuth's action classes, or with a static method that returns one, and its minimum, maximum and
`TextCombine` must be constants (or a static field or property set to a `TextCombine`). A name or description that is
not a constant is exported as null, with a warning.

### On every build

The NuGet package `ShiftSoftware.TypeAuth.ActionTreeExport` runs the tool each time the project that holds the action
trees is built, with that project's files and symbols, so the exported files always follow the C#. It needs the .NET 11
runtime where the build runs, whatever the project targets.

```xml
<PropertyGroup>
  <TypeAuthExportFolder>../my-app/src/generated</TypeAuthExportFolder>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="ShiftSoftware.TypeAuth.ActionTreeExport" Version="..." PrivateAssets="all" />
</ItemGroup>
```

| Property | Does |
|---|---|
| `TypeAuthExportFolder` | The folder the two files are written to, from the project's folder. Without it nothing is exported. |
| `TypeAuthExportName` | The file name without extension. Default `action-trees`. |
| `TypeAuthExportTrees` | The root trees to export, separated by `;`. Default: every one. |

A build where no C# file or setting changed skips the export. A tree that can't be read fails the build.

## Access trees

`createTypeAuth(accessTrees, actionTrees, options)` takes the user's access trees as the JSON strings of the token's
`ShiftSoftware/TypeAuth/Claims/AccessTree` claims (exported as `ACCESS_TREE_CLAIM`), one string or a list. Login JS's
`getUser().accessTrees` is that list. Several trees are read the way C# reads them: an access granted by any tree is
granted, and text values are combined by the action's rule.

`actionTrees` is the exported document, or a list of its trees to check against some of them only.

## Checks

| Call | C# |
|---|---|
| `canRead(action, id?, ...selfId)` | `CanRead`: read, read-write and read-write-delete actions. |
| `canWrite(action, id?, ...selfId)` | `CanWrite`: read-write and read-write-delete actions. |
| `canDelete(action, id?, ...selfId)` | `CanDelete`: read-write-delete actions. |
| `canAccess(action, id?, ...selfId)` | `CanAccess`: boolean actions. |
| `can(action, access, id?, ...selfId)` | `Can`, with `access` one of `r`, `w`, `d`, `m`. |
| `accessValue(action, id?, ...selfId)` | `AccessValue`: a string for a text action, a number for a decimal action. |
| `covers(action, value, id?, ...selfId)` | `Covers`: whether the user's value covers `value` under the action's rule. |

A call that C# would not compile (`canWrite` on a read action, `accessValue` on a read-write action) throws a
`TypeError`; with the generated module TypeScript refuses it first.

## Dynamic actions

For a dynamic action, `id` is the row and `selfId` the ids that the tree's "Self" row stands for (usually the user's
own). As in C#, `canRead(action)` without an id checks the "Unassigned" row.

To know which rows the user can reach, for a filter or a list, ask for the items:

| Call | C# |
|---|---|
| `getReadableItems(action, ...selfId)` | `GetReadableItems`; also `getWritableItems` and `getDeletableItems`. |
| `getAccessibleItems(action, predicate, ...selfId)` | `GetAccessibleItems`; `predicate` gets `r`, `w`, `d` or `m`. |
| `getAccessibleItemsByAccess(action, ...selfId)` | `GetAccessibleItemsByAccess`: `read`, `write`, `delete`, `maximum`, or `for(access)`. |

```js
const items = typeAuth.getReadableItems(DataLevel.Departments, user.departmentId);

items.wildCard;               // true: every row
items.accessibleIds;          // otherwise these
items.hasAccessTo('7');       // this row?
items.convertIds(Number);     // null for every row; the "Unassigned" row becomes null
```

Rows that are whole numbers come first in `accessibleIds`, whatever their order in the access tree, because JavaScript
orders an object's keys so.

`findActionTreeNode(path)` finds a tree or an action by its path (`'CRMActions.Customers'`), or gives null.

## Text and decimal actions

`MaxDecimal` and `UnionList` work as in C#, decimals included: values are compared as `System.Decimal`, not as
JavaScript numbers. `TextCombine.Pick(winner)` and `TextCombine.List(separator, covers)` take a C# function that can't
be exported. A check that needs it, when two values must be combined or `covers` must compare, throws a
`TypeAuthError` unless the app gives the JavaScript equivalent, by action path:

```js
createTypeAuth(user.accessTrees, actionTrees, {
  rules: {
    'CRMActions.DiscountValue': { winner: (a, b) => String(Math.max(Number(a), Number(b))) },
    'Files.Paths': { covers: (held, entry) => held === entry || entry.startsWith(`${held}/`) }
  }
});
```

An app that gives a rule keeps it in step with the C# function itself.

## Source

| File | Does |
|---|---|
| `src/index.ts` | `createTypeAuth`: the checks. |
| `src/action-bank.ts` | Reads the access trees against the action trees into grants per action, as `ActionBankPopulator` does, and finds an action's grants for a row. |
| `src/accessible-items.ts` | The rows a user can reach under a dynamic action. |
| `src/access-tree.ts` | Reads an access tree as Newtonsoft.Json and `AccessTreeNode` do: numbers as written, access names, odd values. |
| `src/text-combine.ts` | `TextCombine`: combining values and what a value covers. |
| `src/decimal.ts` | `System.Decimal` parsing, formatting and comparing. |
| `src/types.ts` | The public types. |

## Tests

`npm test` type-checks the sources and `test/types.ts`, then runs the unit tests. Node 22.18 or later runs the `.ts`
sources directly.

The answers come from C#. `TypeAuthJsTests` in `TypeAuth.Core.Tests` writes `test/fixtures/checks.json`: every access
tree in the C# tests' string literals, edge cases of how Newtonsoft reads values, and pairs and sets of them, each with
what `TypeAuthContext` answers for every action, row, access and value asked about, and the rows it lists. `test/unit/fixtures.test.js` asks
TypeAuth JS the same and fails on any difference. A change to TypeAuth's rules changes that file when the C# tests run,
and the JavaScript tests fail until TypeAuth JS follows. Do not edit the file by hand, and do not translate C# changes
line by line: make the JavaScript give the new answers.

The same C# tests export `TypeAuth.Shared`'s trees to `test/fixtures/shared-action-trees.json` and `.ts`, and check the
exported JSON, read back, against the trees `TypeAuthContext` builds, as they do for the test projects' own trees.

## Release

`azure-pipelines.yml` publishes to npm when a tag `typeauth-js-release-<version>` is pushed, and never on pull requests.

1. Raise `version` in `package.json` and `src/index.ts` (a unit test checks they match), merge to `master`.
2. Tag that commit `typeauth-js-release-<version>` (for example `typeauth-js-release-0.1.0`) and push the tag.
3. The pipeline checks the tag matches the version, runs the C# tests and stops if they change the committed fixtures,
   runs `npm test`, builds, and publishes with the `NPM` service connection. npm stages the publish: nothing is
   released yet.
4. On npmjs.com, a maintainer of `@shift-software/typeauth-js` approves the staged release. Only then is the version
   installable.
5. Run `npm run purge` so jsDelivr drops its cached `@latest` files. The pipeline also purges, but that runs before
   the approval.

jsDelivr needs no setup: every npm version is at `https://cdn.jsdelivr.net/npm/@shift-software/typeauth-js@<version>/`.

## Limits

- An access tree is read with `JSON.parse`, which is stricter than Newtonsoft: comments, single quotes or trailing
  commas fail here and pass in C#.
- Newtonsoft turns a string that looks like an ISO date and time into a `DateTime`, so a text value such as
  `"2026-01-01T00:00:00"` reads as `01/01/2026 00:00:00` in C#. TypeAuth JS keeps the string.
- Engines without `JSON.parse` source text access (older browsers) lose how a number was written there: `-0.0` and
  numbers past `1e16` may read differently.

## License

Copyright 2026 Shift Software Company for General Trading and Information Technology Ltd. Licensed under the [Apache License, Version 2.0](LICENSE).
