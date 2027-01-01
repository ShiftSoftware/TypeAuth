---
title: JavaScript
description: The permission checks of TypeAuth in a JavaScript or TypeScript app, with and without a bundler.
weight: 3
---

TypeAuth JS gives the same answers as TypeAuth in C#, in any JavaScript app in the browser: React, Vue, Svelte, Angular, or none of them. It has no other packages inside.

```sh
npm install @shift-software/typeauth-js
```

## Start

You need two things: your action trees, which come [from your C# code](export.md), and the access trees of the user, which come from the token.

```ts {from="docs.test.js:checks"}
import { createTypeAuth } from '@shift-software/typeauth-js';
import { actionTrees, ShopActions } from './generated/action-trees';
```

Make it again when the user or the token changes. It keeps the access trees that you gave it.

With TypeScript, a wrong call does not build: `canWrite(ShopActions.Reports)` is an error, as in C#. In plain JavaScript it throws a `TypeError`.

## Get the access trees

They are in the token, in the claim `ShiftSoftware/TypeAuth/Claims/AccessTree`. The package has that name as `ACCESS_TREE_CLAIM`:

```ts
import { ACCESS_TREE_CLAIM, createTypeAuth } from '@shift-software/typeauth-js';

const typeAuth = createTypeAuth(claims[ACCESS_TREE_CLAIM], actionTrees);
```

It is one text for a user with one role, and a list for a user with several. `createTypeAuth` takes both. Without access trees, every check gives a no.

## Show and hide

{{< tabs >}}
{{< tab "React" >}}
```tsx
const typeAuth = useMemo(
  () => createTypeAuth(user.accessTrees, actionTrees),
  [user.accessTrees]
);

return (
  <>
    <button disabled={!typeAuth.canWrite(ShopActions.Invoices)}>Save</button>
    {typeAuth.canDelete(ShopActions.Invoices) && <button>Delete</button>}
  </>
);
```
{{< /tab >}}
{{< tab "Vue" >}}
```vue
<script setup lang="ts">
const typeAuth = computed(() => createTypeAuth(user.accessTrees, actionTrees));
</script>

<template>
  <button :disabled="!typeAuth.canWrite(ShopActions.Invoices)">Save</button>
  <button v-if="typeAuth.canDelete(ShopActions.Invoices)">Delete</button>
</template>
```
{{< /tab >}}
{{< tab "Svelte" >}}
```svelte
<script lang="ts">
  let typeAuth = $derived(createTypeAuth(user.accessTrees, actionTrees));
</script>

<button disabled={!typeAuth.canWrite(ShopActions.Invoices)}>Save</button>
{#if typeAuth.canDelete(ShopActions.Invoices)}<button>Delete</button>{/if}
```
{{< /tab >}}
{{< tab "No framework" >}}
```js
saveButton.disabled = !typeAuth.canWrite(ShopActions.Invoices);
deleteButton.hidden = !typeAuth.canDelete(ShopActions.Invoices);
```
{{< /tab >}}
{{< /tabs >}}

## Rows

Add the id of the row:

```ts {from="docs.test.js:rows"}
```

- `null` is the unassigned row: a record without a warehouse.
- After the id, you can give the user's own ids, for the [self row](../concepts/rows.md#my-own-row).
- A missing id (`undefined`) throws a `TypeError`. So a typing mistake in `order.warehouseid` does not turn into a wrong answer.

To send the ids to an API or a query:

```ts {from="docs.test.js:convert"}
```

## Your own text rules

`UnionList` and numbers work with no extra code. For a text action with `TextCombine.Pick` or `TextCombine.List`, your C# rule is a function, and a function cannot be exported. Write it again in JavaScript:

```ts {from="docs.test.js:rules"}
```

`Pick` needs `winner`, and `List` needs `covers`. Without the rule, a check that needs it throws a `TypeAuthError`. It does not guess.

## Without a bundler

Import it from jsDelivr, and load the exported JSON:

```html
<script type="module">
  import { createTypeAuth } from
    'https://cdn.jsdelivr.net/npm/@shift-software/typeauth-js@0.3.0/dist/index.js';

  const actionTrees = await (await fetch('/action-trees.json')).json();
  const typeAuth = createTypeAuth(user.accessTrees, actionTrees);
  const invoices = typeAuth.findActionTreeNode('ShopActions.Invoices');

  deleteButton.hidden = !typeAuth.canDelete(invoices);
</script>
```

Write the version that you tested, as here. `@latest` changes without you. The demos on this site use exactly this way.

## Only in the browser

TypeAuth JS does not work on a server yet. In Node, Bun, Deno and edge workers, `createTypeAuth` throws a `TypeAuthError`. The reason: one object holds the access of one user, and a server that keeps the object would give one user the access of another.

- **Pages that a server draws first** (Next.js, Nuxt, SvelteKit): call it in the browser only, for example in `useEffect` or `onMount`.
- **Unit tests** in Node: pass `{ unitTest: true }` as the third argument. Use it only in tests.
- **Other servers:** TypeAuth JS does not know every server, and a server that imitates a browser (jsdom) looks like one. Do not use it there, also when it throws nothing.
- **React Native:** it can work, but we did not test it. We test in Chromium browsers.
- **Your server:** check with [TypeAuth in .NET](aspnetcore.md).

[Every function, with an example](../reference/javascript.md)
{.buttons}
