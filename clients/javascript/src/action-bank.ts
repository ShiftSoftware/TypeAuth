// C#'s ActionBankPopulator and TypeAuthContextHelper.LocateActionInBank: every grant of every access tree, by action.
import { child, readNode, type Cursor } from './access-tree.ts';
import type { Action, ActionTree } from './types.ts';

export const SELF_REFERENCE_KEY = '_shift_software_type_auth_core_self_reference';
export const EMPTY_OR_NULL_KEY = '_shift_software_type_auth_core_empty_or_null';

interface Grant {
  readonly accesses: readonly number[];
  readonly value: string | null;
}

interface BankItem extends Grant {
  readonly action: Action;
  readonly rows: readonly (Grant & { readonly id: string })[];
}

interface Node {
  readonly id: string;
  readonly action: Action | null;
  readonly children: readonly Node[];
}

export class ActionBank {
  readonly #items = new Map<string, BankItem[]>();

  constructor(trees: readonly ActionTree[], accessTrees: readonly Cursor[]) {
    const root: Node = { id: 'Root', action: null, children: trees.map(toNode) };
    for (const accessTree of accessTrees) this.#populate(root, accessTree);
  }

  #populate(node: Node, cursor: Cursor): void {
    const access = readNode(cursor);
    const wildcard = access.accesses.length > 0 || access.value !== null;

    for (const entry of node.children) {
      if (wildcard) {
        this.#populate(entry, cursor);
      } else if (cursor !== undefined) {
        if (access.object === null) throw new TypeError(`TypeAuth: the access tree has no object at ${node.id}, where ${entry.id} is.`);
        this.#populate(entry, child(access.object, entry.id));
      }
    }

    const action = node.action;
    if (!action || !(wildcard || (action.dynamic && access.object !== null))) return;

    let value = access.value;
    if (action.type === 'text' && value === null) value = access.accesses.includes(4) ? action.maximum : action.minimum;

    const rows = access.object ? Object.keys(access.object).map((id) => ({ id, ...readNode(access.object![id]) })) : [];
    const items = this.#items.get(action.path) ?? [];
    items.push({ action, accesses: access.accesses, value, rows });
    this.#items.set(action.path, items);
  }

  locate(action: Action, id: string | null, selfId: readonly string[]): Grant[] {
    const found: Grant[] = [];

    for (const item of this.#items.get(action.path) ?? []) {
      if (!(id !== null && item.action.dynamic && item.accesses.length === 0)) found.push(item);
      if (!action.dynamic) continue;

      for (const row of item.rows) {
        if (row.id === id || (id !== null && selfId.includes(id) && row.id === SELF_REFERENCE_KEY)) found.push(row);
      }
    }

    return found;
  }
}

function toNode(item: ActionTree | Action): Node {
  return item.kind === 'tree'
    ? { id: item.id, action: null, children: item.items.map(toNode) }
    : { id: item.id, action: item, children: [] };
}
