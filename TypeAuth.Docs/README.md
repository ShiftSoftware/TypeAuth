# TypeAuth.Docs

The docs site of TypeAuth, https://typeauth.shift.software. The pages are Markdown, and [Hugo](https://gohugo.io) puts them in the layout. There is no theme and there are no packages: the layout, the styles and the scripts are in this folder.

## Change it

```sh
winget install Hugo.Hugo.Extended
hugo server          # http://localhost:1313, and it follows every change
node check.mjs       # builds, and stops on a broken link or a missing part
```

| Folder | What is in it |
|---|---|
| `content/` | The pages. The menu follows the folders, and the `weight` of each page. |
| `layouts/` | The frame of every page, the landing page (`home.html`), and how Markdown becomes HTML (`_markup/`) |
| `static/assets/` | Styles, scripts, fonts, pictures, and the exported action trees for the demos |

Link to a page with the path of its file: `[rows](../concepts/rows.md#which-rows)`. Hugo stops when the file does not exist.

## The code on the pages is tested

The pages do not have their own copy of the long examples. They show a `#region` of a test file:

````md
```csharp {from="CoreExamples.cs:roles"}
```
````

| File | Runs with |
|---|---|
| `TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs`, `CoreExamples.cs`, `WebExamples.cs` | `dotnet test TypeAuth.AspNetCore.Tests` |
| `clients/javascript/test/unit/docs.test.js` | `npm test` in `clients/javascript` |

To change an example, change it there. The asserts next to it check what the page says about it.

## Examples that answer

A `live` block shows access trees that the reader can change, and asks the real TypeAuth JS:

````md
```live
# Cashier
{ "ShopActions": { "Invoices": ["r"] } }
? CanWrite(ShopActions.Invoices)
```
````

After a change in `ShopActions.cs`, export it again for these blocks, the demos and the JavaScript tests. Run this from the root of the repository:

```sh
dotnet run --project TypeAuth.ActionTreeExport -- --source TypeAuth.AspNetCore.Tests/Docs/ShopActions.cs --out TypeAuth.Docs/static/assets/demo
```

TypeAuth JS comes from jsDelivr, with its version in `static/assets/js/typeauth.js`. Raise it after a release of TypeAuth JS.

## Publish it

Merge to `master`. Cloudflare then builds this folder and publishes it. A pull request gets its own preview link.

The settings are in `wrangler.jsonc`. In Cloudflare, the Worker `typeauth-docs` is connected to this repository with:

| Setting | Value |
|---|---|
| Worker name | `typeauth-docs`, the same as in `wrangler.jsonc` |
| Root directory | `TypeAuth.Docs` |
| Build command | Empty. `wrangler.jsonc` has the command, and the deploy command runs it |
| Production branch | `master` |
| Build variable | `HUGO_VERSION` = `0.172.1` |
| Build watch paths | `TypeAuth.Docs/*`, `TypeAuth.AspNetCore.Tests/Docs/*`, `clients/javascript/test/unit/docs.test.js` |

Cloudflare makes the DNS record of `typeauth.shift.software` itself. The `*` record of `shift.software` is for other addresses, so leave it as it is.

## Pictures

Draw a screen in HTML, as `layouts/_partials/setup-screen.html` and the cover in `static/assets/js/video.js` do. A picture is always less sharp than the text around it. When you need a picture, give it at least twice the width that it has on the page, and save it as lossless WebP.
