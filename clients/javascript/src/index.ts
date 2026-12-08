import { ACCESS, parseAccessTree } from './access-tree.ts';
import { ActionBank, EMPTY_OR_NULL_KEY } from './action-bank.ts';
import { parseDecimal, formatDecimal } from './decimal.ts';
import { combiner, TypeAuthError } from './text-combine.ts';
import type { Access, Action, ActionTree, ActionTreeDocument, Options, TextAction, TextRule, TypeAuth } from './types.ts';

export type * from './types.ts';
export { TypeAuthError };

export const version = '0.1.0';

/** The claim that carries a user's access trees in a ShiftIdentity token. */
export const ACCESS_TREE_CLAIM = 'ShiftSoftware/TypeAuth/Claims/AccessTree';

const READABLE = ['read', 'readWrite', 'readWriteDelete'];
const WRITABLE = ['readWrite', 'readWriteDelete'];

/**
 * Like C#'s `new TypeAuthContext(accessTrees, actionTrees)`: one access tree or several (the user's claims, as JSON
 * strings), and the action trees the app checks, as TypeAuth.ActionTreeExport writes them.
 */
export function createTypeAuth(
  accessTrees: string | readonly string[],
  actionTrees: ActionTreeDocument | readonly ActionTree[],
  options: Options = {}
): TypeAuth {
  const trees = treesOf(actionTrees);
  const rules = checkRules(options.rules ?? {}, trees);
  const bank = new ActionBank(trees, (typeof accessTrees === 'string' ? [accessTrees] : [...accessTrees]).map(parseAccessTree));

  const check = (action: Action, access: Access, types: readonly string[] | null, args: readonly unknown[]): boolean => {
    if (!isAction(action) || (types && !types.includes(action.type))) throw new TypeError(`TypeAuth: ${describe(action)} can't be checked this way.`);
    const [id, selfId] = rowOf(args);
    const row = action.dynamic || types === null ? (id === undefined && types === null ? null : id ?? EMPTY_OR_NULL_KEY) : null;
    return bank.locate(action, row, selfId).some((grant) => grant.accesses.includes(ACCESS[access]!));
  };

  const textValue = (action: TextAction, args: readonly unknown[]): string | null => {
    const [id, selfId] = rowOf(args);
    const values = bank.locate(action, action.dynamic ? id ?? null : null, selfId).map((grant) => grant.value);
    return combiner(action, rules.get(action.path)).fold(values);
  };

  const textAction = (action: unknown): TextAction => {
    if (!isAction(action) || action.type !== 'text') throw new TypeError(`TypeAuth: ${describe(action)} is not a text action.`);
    return action;
  };

  return {
    can: (action, access, ...args) => {
      if (!Object.hasOwn(ACCESS, access)) throw new TypeError(`TypeAuth: ${String(access)} is not an access; use r, w, d or m.`);
      return check(action, access, null, args);
    },
    canRead: (action, ...args) => check(action, 'r', READABLE, args),
    canWrite: (action, ...args) => check(action, 'w', WRITABLE, args),
    canDelete: (action, ...args) => check(action, 'd', ['readWriteDelete'], args),
    canAccess: (action, ...args) => check(action, 'm', ['boolean'], args),
    accessValue: ((action: TextAction, ...args: unknown[]) => {
      const text = textValue(textAction(action), args);
      return action.decimal && text !== null ? Number(formatDecimal(parseDecimal(text))) : text;
    }) as TypeAuth['accessValue'],
    covers: (action, value, ...args) => {
      const text = textAction(action);
      const given = typeof value === 'number' ? String(value) : value;
      return combiner(text, rules.get(text.path)).within(textValue(text, args), given);
    }
  };
}

function rowOf(args: readonly unknown[]): [string | null | undefined, string[]] {
  const [id, ...selfId] = args;
  if (id !== undefined && id !== null && typeof id !== 'string') throw new TypeError('TypeAuth: a row id is a string.');
  if (selfId.some((x) => typeof x !== 'string')) throw new TypeError('TypeAuth: self ids are strings.');
  return [id as string | null | undefined, selfId as string[]];
}

function treesOf(actionTrees: ActionTreeDocument | readonly ActionTree[]): readonly ActionTree[] {
  if (Array.isArray(actionTrees)) return actionTrees as readonly ActionTree[];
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
