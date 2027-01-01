# TypeAuth JS

The permission checks of [TypeAuth](https://typeauth.shift.software) for JavaScript and TypeScript apps in the browser. It gives the same answers as TypeAuth in C#.

```sh
npm install @shift-software/typeauth-js
```

```js
import { createTypeAuth } from '@shift-software/typeauth-js';
import { actionTrees, ShopActions } from './generated/action-trees.ts';

const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

deleteButton.hidden = !typeAuth.canDelete(ShopActions.Invoices);
```

It decides what the app shows. The server still checks every permission: anyone can change code that runs in a browser.

## Docs

- [Start here](https://typeauth.shift.software/platforms/javascript/): React, Vue, Svelte, and without a bundler
- [Every function](https://typeauth.shift.software/reference/javascript/), and the differences from C#
- [Export your action trees](https://typeauth.shift.software/platforms/export/) from C#
- [Playground](https://typeauth.shift.software/playground/)

The rest of this page is for people who change TypeAuth JS itself.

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
   runs `npm test`, builds, and publishes with the `NPM` service connection.
4. Wait until `npm view @shift-software/typeauth-js version` shows the new version. This took up to 5 minutes until now. Nobody
   has to approve it. If it does not appear, look for it under Staged Packages on npmjs.com.
5. Run `npm run purge` so jsDelivr drops its cached `@latest` files. The pipeline also purges, but that can run before
   npm shows the version.

jsDelivr needs no setup: every npm version is at `https://cdn.jsdelivr.net/npm/@shift-software/typeauth-js@<version>/`.

## License

Copyright 2026 Shift Software Company for General Trading and Information Technology Ltd. Licensed under the [Apache License, Version 2.0](LICENSE).
