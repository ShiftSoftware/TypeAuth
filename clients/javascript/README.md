# TypeAuth JS

TypeAuth's permission checks for JavaScript client apps: given a user's access trees and the app's action trees, it
answers the same questions as C#'s `TypeAuthContext` (`canRead`, `canWrite`, `canDelete`, `canAccess`, `accessValue`,
`covers`), with the same answers. Editing and saving access trees stay in .NET.

It decides what the UI shows. The server still checks every permission: anyone can change code that runs in a browser.

TypeScript, built to ES modules with type declarations (`npm run build` writes `dist/`). No runtime dependencies. It
ships on npm as `@shift-software/typeauth-js`, and jsDelivr serves it from there. Tested in Chromium browsers. React Native
is allowed but not tested yet: check it in your app first.

```sh
npm install @shift-software/typeauth-js
```

```js
import { createTypeAuth } from '@shift-software/typeauth-js';
import { actionTrees, CRMActions } from './generated/action-trees.ts';

const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

if (typeAuth.canWrite(CRMActions.Customers)) showSaveButton();
```

Create it again when the user or the token changes: it keeps the access trees it was given.

Without a bundler, import it from jsDelivr and read the exported JSON. `@latest` always serves the newest release, so an
app in production names the version it was tested with:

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
`TextCombine` must be constants (or a static field or property set to a `TextCombine`). A static constructor may only call
`Expand` on a field, with rows written in place, and the type of every public static field must be in the sources. A name
or description that is not a constant is exported as null, with a warning. Code outside the tree that changes an action
is not seen.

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

No access trees (`null`, `undefined` or an empty list) grant nothing.

`actionTrees` is the exported document, or a list of its trees to check against some of them only:

```js
createTypeAuth(user.accessTrees, actionTrees);                                                      // every tree
createTypeAuth(user.accessTrees, actionTrees.trees.filter((tree) => tree.id === 'CRMActions'));     // one tree
```

Do not pass the named exports, as in `[CRMActions]`: they hold the actions to check, they are not trees, and
`createTypeAuth` throws a `TypeError`. An action of a tree that was not passed answers "no access".

The tool reads C# source, so each project exports the trees it holds. An app that needs the trees of several projects
joins their lists: `createTypeAuth(user.accessTrees, [...framework.trees, ...app.trees])`. List each tree once.

### Servers are not supported yet

On a server (Node, Bun, Deno, Cloudflare Workers or Vercel Edge) `createTypeAuth` throws a `TypeAuthError`. One object
holds one user's access. A server answers many users, so an object that it keeps or shares gives one user the access of
another. There is nothing yet that makes one object for each request, verifies the token or guards a route. Servers check
permissions with TypeAuth in .NET.

- **Server-side rendering:** call `createTypeAuth` in the browser only, for example in React's `useEffect` or Svelte's
  `onMount`.
- **Unit tests** that run in Node without a simulated page pass `{ unitTest: true }` as the third argument. Never pass it
  in an app or on a server.
- A server host that is not in the list above, or that sets a global `document` (jsdom), is not detected.

## Checks

| Call | C# |
|---|---|
| `canRead(action)` | `CanRead`: read, read-write and read-write-delete actions. |
| `canWrite(action)` | `CanWrite`: read-write and read-write-delete actions. |
| `canDelete(action)` | `CanDelete`: read-write-delete actions. |
| `canAccess(action)` | `CanAccess`: boolean actions. |
| `can(action, access)` | `Can`, with `access` one of `r`, `w`, `d`, `m`. |
| `accessValue(action)` | `AccessValue`: a string for a text action, a number for a decimal action. |
| `covers(action, value)` | `Covers`: whether the user's value covers `value` under the action's rule. |

A call that C# would not compile (`canWrite` on a read action, `accessValue` on a read-write action, a dynamic action
without a row id) throws a `TypeError`; with the generated module TypeScript refuses it first.

## Dynamic actions

A dynamic action is checked for one row. Every call above then takes the row's id after the arguments shown, and after
it the ids that the tree's "Self" row stands for (usually the user's own):

```js
typeAuth.canWrite(DataLevel.Departments, '7');                      // this row
typeAuth.canWrite(DataLevel.Departments, '7', user.departmentId);   // this row, which may be the user's own
typeAuth.canWrite(DataLevel.Departments, null);                     // the "Unassigned" row: records without a department
typeAuth.can(DataLevel.Departments, 'w', '7');
typeAuth.accessValue(DataLevel.DiscountByDepartmentDecimal, '7');
typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 15, '7');    // the value first, then the row
```

- Leaving the id out, or passing `undefined`, throws a `TypeError`.
- `null` is the "Unassigned" row in the `can` calls only. `accessValue` and `covers` with `null` read only what the user
  has on every row, as in C#.
- `can(action, access)` without an id is allowed, as in C#: it asks whether the user has that access to every row.
- An action that is not dynamic takes no id. Passing one throws a `TypeError`. (C#'s `Can` ignores it.)
- A self id that is `null` or `undefined`, for a user with no department, stands for no row.

Row ids are compared as the access tree writes them. ShiftIdentity writes encoded ids (hash ids), so pass the id in the
same encoded form, not the database id.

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
items.hasAccessTo((id) => id, record.departmentId, record.ownerDepartmentId); // any of these; null is the "Unassigned" row
```

`accessibleIds` holds an internal key for the "Unassigned" row, so do not show the list as it is. `convertIds(converter)`
gives the ids as your own type, for example to filter a query, and has three results:

| `convertIds` gives | The user has | The filter |
|---|---|---|
| `null` | Every row | None. |
| `[]` | No row | Return nothing. Do not skip the filter. |
| A list | These rows | Keep these ids. A `null` in the list also keeps the records without a department. |

The converter must read every id in the access tree, or `convertIds` and `hasAccessTo` throw a `TypeError`. `Number` reads
plain numbers only. Keep ShiftIdentity's encoded ids as they are: `(id) => id`.

Rows that are whole numbers come first in `accessibleIds`, whatever their order in the access tree, because JavaScript
orders an object's keys so.

`findActionTreeNode(path)` finds a tree or an action by its path (`'CRMActions.Customers'`), or gives null.

## Differences from C#

Every permission check of `ITypeAuthService` is here. These parts are different or are only in C#:

| C# | TypeAuth JS |
|---|---|
| `AddTypeAuth`, `AddActionTree<T>()` and `TypeAuthContextBuilder` | One call: `createTypeAuth(accessTrees, actionTrees)`. |
| Reads the access trees from the token's claims, and Blazor reads them again when the sign-in state changes | The app passes them, and calls `createTypeAuth` again when they change. |
| `GetRegisteredActionTrees` and `ActionTree` | The app has them: they are the `actionTrees` it passed. |
| `[TypeAuth]` and the other endpoint guards | Not here. Servers are not supported yet. |
| `WhereAccessible`, the LINQ filter | Build the filter from `convertIds`. See "Dynamic actions". |
| `AccessValue` gives a `decimal` | It gives a JavaScript number, which keeps about 15 digits. To compare, use `covers`, with a long value as text. |
| The functions in `TextCombine.Pick` and `TextCombine.List` | Pass them again as `rules`. See "Text and decimal actions". |
| `Expand`, which names the rows of a dynamic action | Not exported. The app has the names in its own data. |
| `AccessTreeEditor`, `AccessTreeGenerator` and `AccessTreeComparer` | Not here. Access trees are edited and compared in .NET. |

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
