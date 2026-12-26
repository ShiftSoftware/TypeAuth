export type ActionType = 'read' | 'readWrite' | 'readWriteDelete' | 'boolean' | 'text';

export type Access = 'r' | 'w' | 'd' | 'm';

export type CombineRule =
  | { readonly rule: 'pick' }
  | { readonly rule: 'maxDecimal' }
  | { readonly rule: 'unionList' | 'list'; readonly separator: string };

interface ActionBase {
  readonly kind: 'action';
  readonly id: string;
  readonly path: string;
  readonly name: string | null;
  readonly description: string | null;
}

// Two types and not one boolean, so that `if (action.dynamic)` tells TypeScript which checks the action takes.
type Dynamic = { readonly dynamic: true };
type Ordinary = { readonly dynamic: false };

export type AccessAction = ActionBase & (Dynamic | Ordinary) & {
  readonly type: 'read' | 'readWrite' | 'readWriteDelete' | 'boolean';
};

export type TextAction = ActionBase & (Dynamic | Ordinary) & {
  readonly type: 'text';
  readonly decimal: boolean;
  readonly minimum: string | null;
  readonly maximum: string | null;
  readonly combine: CombineRule;
};

export type Action = AccessAction | TextAction;

export interface ActionTree {
  readonly kind: 'tree';
  readonly id: string;
  readonly path: string;
  readonly name: string | null;
  readonly description: string | null;
  readonly items: readonly (ActionTree | Action)[];
}

export interface ActionTreeDocument {
  readonly format: 1;
  readonly trees: readonly ActionTree[];
}

export type TextRule =
  | { readonly winner: (first: string, second: string) => string | null }
  | { readonly covers: (held: string, entry: string) => boolean };

export interface Options {
  readonly rules?: Readonly<Record<string, TextRule>>;
  /** Only for unit tests that run in Node. Never on a server: one object holds one user's access. */
  readonly unitTest?: boolean;
}

export interface AccessibleItems {
  readonly wildCard: boolean;
  readonly accessibleIds: readonly string[];
  hasAccessTo(id: string): boolean;
  hasAccessTo<Key>(converter: (id: string) => Key, ...keys: (Key | null)[]): boolean;
  convertIds<Key>(converter: (id: string) => Key): (Key | null)[] | null;
}

export interface AccessibleItemsByAccess {
  readonly read: AccessibleItems;
  readonly write: AccessibleItems;
  readonly delete: AccessibleItems;
  readonly maximum: AccessibleItems;
  for(access: Access): AccessibleItems;
}

type SelfId = string | null | undefined;
type Readable = Action & { readonly type: 'read' | 'readWrite' | 'readWriteDelete' };
type Writable = Action & { readonly type: 'readWrite' | 'readWriteDelete' };
type Deletable = Action & { readonly type: 'readWriteDelete' };
type Switch = Action & { readonly type: 'boolean' };
type DecimalAction = TextAction & { readonly decimal: true };
type PlainText = TextAction & { readonly decimal: false };

export interface TypeAuth {
  can(action: Action, access: Access): boolean;
  can(action: Action & Dynamic, access: Access, id: string | null, ...selfId: SelfId[]): boolean;
  canRead(action: Readable & Ordinary): boolean;
  canRead(action: Readable & Dynamic, id: string | null, ...selfId: SelfId[]): boolean;
  canWrite(action: Writable & Ordinary): boolean;
  canWrite(action: Writable & Dynamic, id: string | null, ...selfId: SelfId[]): boolean;
  canDelete(action: Deletable & Ordinary): boolean;
  canDelete(action: Deletable & Dynamic, id: string | null, ...selfId: SelfId[]): boolean;
  canAccess(action: Switch & Ordinary): boolean;
  canAccess(action: Switch & Dynamic, id: string | null, ...selfId: SelfId[]): boolean;
  accessValue(action: DecimalAction & Ordinary): number | null;
  accessValue(action: PlainText & Ordinary): string | null;
  accessValue(action: TextAction & Ordinary): string | number | null;
  accessValue(action: DecimalAction & Dynamic, id: string | null, ...selfId: SelfId[]): number | null;
  accessValue(action: PlainText & Dynamic, id: string | null, ...selfId: SelfId[]): string | null;
  accessValue(action: TextAction & Dynamic, id: string | null, ...selfId: SelfId[]): string | number | null;
  covers(action: TextAction & Ordinary, value: string | number | null): boolean;
  covers(action: TextAction & Dynamic, value: string | number | null, id: string | null, ...selfId: SelfId[]): boolean;
  getReadableItems(action: Readable & Dynamic, ...selfId: SelfId[]): AccessibleItems;
  getWritableItems(action: Writable & Dynamic, ...selfId: SelfId[]): AccessibleItems;
  getDeletableItems(action: Deletable & Dynamic, ...selfId: SelfId[]): AccessibleItems;
  getAccessibleItems(action: Action & Dynamic, predicate: (access: Access) => boolean, ...selfId: SelfId[]): AccessibleItems;
  getAccessibleItemsByAccess(action: Action & Dynamic, ...selfId: SelfId[]): AccessibleItemsByAccess;
  findActionTreeNode(path: string): ActionTree | Action | null;
}
