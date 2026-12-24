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
  readonly dynamic: boolean;
}

export interface AccessAction extends ActionBase {
  readonly type: 'read' | 'readWrite' | 'readWriteDelete' | 'boolean';
}

export interface TextAction extends ActionBase {
  readonly type: 'text';
  readonly decimal: boolean;
  readonly minimum: string | null;
  readonly maximum: string | null;
  readonly combine: CombineRule;
}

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

type Dynamic = { readonly dynamic: true };
type Readable = Action & { readonly type: 'read' | 'readWrite' | 'readWriteDelete' };
type Writable = Action & { readonly type: 'readWrite' | 'readWriteDelete' };
type Deletable = Action & { readonly type: 'readWriteDelete' };
type Switch = Action & { readonly type: 'boolean' };
type DecimalAction = TextAction & { readonly decimal: true };

export interface TypeAuth {
  can(action: Action, access: Access, id?: string | null, ...selfId: string[]): boolean;
  canRead(action: Readable, id?: string | null, ...selfId: string[]): boolean;
  canWrite(action: Writable, id?: string | null, ...selfId: string[]): boolean;
  canDelete(action: Deletable, id?: string | null, ...selfId: string[]): boolean;
  canAccess(action: Switch, id?: string | null, ...selfId: string[]): boolean;
  accessValue(action: DecimalAction, id?: string | null, ...selfId: string[]): number | null;
  accessValue(action: TextAction & { readonly decimal: false }, id?: string | null, ...selfId: string[]): string | null;
  accessValue(action: TextAction, id?: string | null, ...selfId: string[]): string | number | null;
  covers(action: TextAction, value: string | number | null, id?: string | null, ...selfId: string[]): boolean;
  getReadableItems(action: Readable & Dynamic, ...selfId: string[]): AccessibleItems;
  getWritableItems(action: Writable & Dynamic, ...selfId: string[]): AccessibleItems;
  getDeletableItems(action: Deletable & Dynamic, ...selfId: string[]): AccessibleItems;
  getAccessibleItems(action: Action & Dynamic, predicate: (access: Access) => boolean, ...selfId: string[]): AccessibleItems;
  getAccessibleItemsByAccess(action: Action & Dynamic, ...selfId: string[]): AccessibleItemsByAccess;
  findActionTreeNode(path: string): ActionTree | Action | null;
}
