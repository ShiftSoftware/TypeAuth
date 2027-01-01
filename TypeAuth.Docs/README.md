# TypeAuth.Docs

The source of the TypeAuth docs site: [MkDocs](https://www.mkdocs.org) with [Material for MkDocs](https://squidfunk.github.io/mkdocs-material/).

## Run it

```sh
pip install -r requirements.txt
mkdocs serve
```

`mkdocs build --strict` stops on a broken link or a missing code part.

## The code on the pages is tested

The pages do not have their own copy of the examples. They show parts of these files, between the marks `--8<-- [start:name]` and `--8<-- [end:name]`:

| File | Runs with |
|---|---|
| `TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs`, `CoreExamples.cs`, `WebExamples.cs` | `dotnet test TypeAuth.AspNetCore.Tests` |
| `clients/javascript/test/unit/docs.test.js` | `npm test` in `clients/javascript` |

To change an example, change it there. The asserts next to it check what the page says about it.

After a change in `ShopActions.cs`, export it again for the demos and the JavaScript tests. Run this from the root of the repository:

```sh
dotnet run --project TypeAuth.ActionTreeExport -- --source TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs --out TypeAuth.Docs/docs/assets/demo
```

The demos load TypeAuth JS from jsDelivr, with its version in `docs/assets/js/typeauth.js`. Raise it after a release of TypeAuth JS.

## Folders

| Folder | What is in it |
|---|---|
| `docs/` | The pages, pictures, fonts, styles and scripts |
| `overrides/` | The landing page (`home.html`) and changes to the theme |

## Publish it

`.github/workflows/docs.yml` builds the site and puts it on GitHub Pages when a tag `release-docs-*` is pushed. The address is in `docs/CNAME`.
