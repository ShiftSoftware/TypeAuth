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
}
