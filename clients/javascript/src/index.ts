import { ACCESS, parseAccessTree } from './access-tree.ts';
import { accessibleItems, accessibleItemsByAccess } from './accessible-items.ts';
import { ActionBank, EMPTY_OR_NULL_KEY, type BankItem } from './action-bank.ts';
import { decimalText, formatDecimal, parseDecimal } from './decimal.ts';
import { combiner, TypeAuthError } from './text-combine.ts';
import type { Access, Action, ActionTree, ActionTreeDocument, Options, TextAction, TextRule, TypeAuth } from './types.ts';

export type * from './types.ts';
export { TypeAuthError };

export const version = '0.2.0';

export const ACCESS_TREE_CLAIM = 'ShiftSoftware/TypeAuth/Claims/AccessTree';

const READABLE = ['read', 'readWrite', 'readWriteDelete'];
const WRITABLE = ['readWrite', 'readWriteDelete'];

export function createTypeAuth(
  accessTrees: string | readonly (string | null | undefined)[] | null | undefined,
  actionTrees: ActionTreeDocument | readonly ActionTree[],
  options: Options = {}
): TypeAuth {
  if (onServer() && options.unitTest !== true) {
    throw new TypeAuthError("TypeAuth JS doesn't support servers yet: one object holds one user's access, and a server that shares it gives one user the access of another. On a server, check permissions with TypeAuth in .NET. In a page that is also rendered on a server, call createTypeAuth in the browser only. Only a unit test may pass { unitTest: true }.");
  }
  const trees = treesOf(actionTrees);
  const rules = checkRules(options.rules ?? {}, trees);
  const bank = new ActionBank(trees, (typeof accessTrees === 'string' ? [accessTrees] : [...accessTrees ?? []]).map((tree) => parseAccessTree(tree ?? '')));

  const check = (action: Action, access: Access, types: readonly string[] | null, args: readonly unknown[]): boolean => {
    if (!isAction(action) || (types && !types.includes(action.type))) throw new TypeError(`TypeAuth: ${describe(action)} can't be checked this way.`);
    // As in C#, can(action, access) with no row id asks about every row of a dynamic action.
    const everyRow = types === null && args.length === 0;
    const [id, selfId] = everyRow ? [null, []] : rowOf(action, args);
    const row = action.dynamic && !everyRow ? id ?? EMPTY_OR_NULL_KEY : null;
    return bank.locate(action, row, selfId).some((grant) => grant.accesses.includes(ACCESS[access]!));
  };

  const textValue = (action: TextAction, args: readonly unknown[]): string | null => {
    const values = bank.locate(action, ...rowOf(action, args)).map((grant) => grant.value);
    return combiner(action, rules.get(action.path)).fold(values);
  };

  const textAction = (action: unknown): TextAction => {
    if (!isAction(action) || action.type !== 'text') throw new TypeError(`TypeAuth: ${describe(action)} is not a text action.`);
    return action;
  };

  const itemsOf = (action: Action, types: readonly string[] | null): readonly BankItem[] => {
    if (!isAction(action) || !action.dynamic || (types && !types.includes(action.type))) throw new TypeError(`TypeAuth: ${describe(action)} has no items to list this way.`);
    return bank.itemsOf(action);
  };

  return {
    can: (action: Action, access: Access, ...args: unknown[]) => {
      if (!Object.hasOwn(ACCESS, access)) throw new TypeError(`TypeAuth: ${String(access)} is not an access; use r, w, d or m.`);
      return check(action, access, null, args);
    },
    canRead: (action: Action, ...args: unknown[]) => check(action, 'r', READABLE, args),
    canWrite: (action: Action, ...args: unknown[]) => check(action, 'w', WRITABLE, args),
    canDelete: (action: Action, ...args: unknown[]) => check(action, 'd', ['readWriteDelete'], args),
    canAccess: (action: Action, ...args: unknown[]) => check(action, 'm', ['boolean'], args),
    accessValue: ((action: TextAction, ...args: unknown[]) => {
      const text = textValue(textAction(action), args);
      return action.decimal && text !== null ? Number(formatDecimal(parseDecimal(text))) : text;
    }) as TypeAuth['accessValue'],
    covers: (action: TextAction, value: string | number | null, ...args: unknown[]) => {
      const text = textAction(action);
      const given = typeof value === 'number' ? decimalText(value) : value;
      return combiner(text, rules.get(text.path)).within(textValue(text, args), given);
    },
    getReadableItems: (action, ...selfId) => accessibleItems(itemsOf(action, READABLE), (access) => access === 'r', selfIdsOf(selfId)),
    getWritableItems: (action, ...selfId) => accessibleItems(itemsOf(action, WRITABLE), (access) => access === 'w', selfIdsOf(selfId)),
    getDeletableItems: (action, ...selfId) => accessibleItems(itemsOf(action, ['readWriteDelete']), (access) => access === 'd', selfIdsOf(selfId)),
    getAccessibleItems: (action, predicate, ...selfId) => {
      if (typeof predicate !== 'function') throw new TypeError('TypeAuth: getAccessibleItems takes a function that picks the accesses.');
      return accessibleItems(itemsOf(action, null), predicate, selfIdsOf(selfId));
    },
    getAccessibleItemsByAccess: (action, ...selfId) => accessibleItemsByAccess(itemsOf(action, null), selfIdsOf(selfId)),
    findActionTreeNode: (path) => findNode(trees, path)
  };
}

// A server's JavaScript host, without a page. A browser, a web worker, React Native and a test with a simulated page are not servers.
function onServer(): boolean {
  const host = globalThis as { process?: { versions?: { node?: string } }; navigator?: { userAgent?: string }; Deno?: unknown; EdgeRuntime?: unknown; document?: unknown };
  const nodeOrBun = typeof host.process?.versions?.node === 'string';
  const edge = host.EdgeRuntime !== undefined || host.navigator?.userAgent === 'Cloudflare-Workers';
  return host.document === undefined && (nodeOrBun || edge || host.Deno !== undefined);
}

function rowOf(action: Action, args: readonly unknown[]): [string | null, string[]] {
  if (!action.dynamic) {
    if (args.some((x) => x !== undefined)) throw new TypeError(`TypeAuth: ${describe(action)} has no rows. Check it without a row id.`);
    return [null, []];
  }
  const [id, ...selfId] = args;
  if (id === undefined) throw new TypeError(`TypeAuth: ${describe(action)} is checked for one row. Pass the row's id${action.type === 'text' ? '' : ', or null for the "Unassigned" row'}.`);
  if (id !== null && typeof id !== 'string') throw new TypeError('TypeAuth: a row id is a string.');
  return [id, selfIdsOf(selfId)];
}

// A user can have no company or department of their own: an empty self id stands for no row.
function selfIdsOf(selfId: readonly unknown[]): string[] {
  const given = selfId.filter((x) => x !== null && x !== undefined);
  if (given.some((x) => typeof x !== 'string')) throw new TypeError('TypeAuth: self ids are strings.');
  return given as string[];
}

function findNode(items: readonly (ActionTree | Action)[], path: string): ActionTree | Action | null {
  for (const item of items) {
    if (item.path === path) return item;
    const found = item.kind === 'tree' ? findNode(item.items, path) : null;
    if (found) return found;
  }
  return null;
}

function treesOf(actionTrees: ActionTreeDocument | readonly ActionTree[]): readonly ActionTree[] {
  if (Array.isArray(actionTrees)) {
    // Anything else in the list would answer "no access" to every check, without a word.
    if (actionTrees.some((tree) => tree?.kind !== 'tree' || tree.path !== tree.id)) {
      throw new TypeError('TypeAuth: a list of action trees holds root trees of the exported document (actionTrees.trees), not its named exports or nested trees.');
    }
    return actionTrees as readonly ActionTree[];
  }
  const document = actionTrees as ActionTreeDocument;
  if (document?.format !== 1 || !Array.isArray(document.trees)) {
    throw new TypeError('TypeAuth: the action trees are not a document TypeAuth.ActionTreeExport wrote (format 1).');
  }
  return document.trees;
}

function checkRules(rules: Readonly<Record<string, TextRule>>, trees: readonly ActionTree[]): Map<string, TextRule> {
  const actions = new Map<string, Action>();
  const collect = (items: readonly (ActionTree | Action)[]): void => {
    for (const item of items) {
      if (item.kind === 'tree') collect(item.items);
      else actions.set(item.path, item);
    }
  };
  collect(trees);

  const checked = new Map<string, TextRule>();
  for (const [path, rule] of Object.entries(rules)) {
    const action = actions.get(path);
    const needs = action?.type === 'text' ? ({ pick: 'winner', list: 'covers' } as Record<string, string>)[action.combine.rule] : undefined;
    if (!needs) throw new TypeError(`TypeAuth: rules['${path}'] is for no text action that combines with a C# function.`);
    if (typeof (rule as Record<string, unknown>)?.[needs] !== 'function') throw new TypeError(`TypeAuth: rules['${path}'] needs a ${needs} function.`);
    checked.set(path, rule);
  }
  return checked;
}

const isAction = (value: unknown): value is Action =>
  typeof value === 'object' && value !== null && (value as Action).kind === 'action' && typeof (value as Action).path === 'string';

const describe = (value: unknown): string => (isAction(value) ? `${value.path} (${value.type})` : 'that');
