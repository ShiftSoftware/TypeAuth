// Reads an access tree the way TypeAuth's C# does: Newtonsoft.Json's DeserializeObject, then AccessTreeNode.

export type Json = null | boolean | string | JsonNumber | Json[] | { [key: string]: Json };

/** A number as written in the JSON, since Newtonsoft keeps integers exact and formats doubles its own way. */
export class JsonNumber {
  readonly source: string;
  constructor(source: string) {
    this.source = source;
  }
}

/** A root that is a JSON primitive: C# gets a non-null object that is no JToken. */
export const OPAQUE: unique symbol = Symbol('opaque');

/** `undefined` is C#'s null: no tree, or no such key. */
export type Cursor = Json | undefined | typeof OPAQUE;

export interface AccessNode {
  readonly accesses: readonly number[];
  readonly value: string | null;
  readonly object: { readonly [key: string]: Json } | null;
}

export const ACCESS: Readonly<Record<string, number>> = { r: 1, w: 2, d: 3, m: 4 };

export function parseAccessTree(text: string): Cursor {
  if (typeof text !== 'string') throw new TypeError('TypeAuth: an access tree is a JSON string.');
  if (text.trim() === '') return undefined;

  const root: Json = JSON.parse(text, (_key: string, value: unknown, context?: { source?: string }) =>
    typeof value === 'number' ? new JsonNumber(context?.source ?? sourceOf(value)) : value
  );

  if (root === null) return undefined;
  return typeof root === 'object' && !(root instanceof JsonNumber) ? root : OPAQUE;
}

// Engines without JSON.parse source text access lose how a number was written. Integers and plain decimals still
// come out the same; only -0.0 and exponents differ.
const sourceOf = (value: number): string => (Number.isInteger(value) && Math.abs(value) < 1e16 ? value.toFixed(0) : String(value));

export function readNode(cursor: Cursor): AccessNode {
  if (cursor === undefined || cursor === null || cursor === OPAQUE) return { accesses: [], value: null, object: null };
  if (Array.isArray(cursor)) {
    return { accesses: cursor.map(accessOf).filter((access): access is number => access !== null), value: null, object: null };
  }
  if (typeof cursor === 'object' && !(cursor instanceof JsonNumber)) return { accesses: [], value: null, object: cursor };
  return { accesses: [], value: valueText(cursor), object: null };
}

export function child(object: { readonly [key: string]: Json }, key: string): Json | undefined {
  return Object.hasOwn(object, key) ? object[key] : undefined;
}

// Convert.ToString(value, CultureInfo.InvariantCulture) of the JValue's value.
function valueText(value: string | boolean | JsonNumber): string {
  if (typeof value === 'string') return value;
  if (typeof value === 'boolean') return value ? 'True' : 'False';
  return isInteger(value.source) ? BigInt(value.source).toString() : formatDouble(Number(value.source));
}

const isInteger = (source: string): boolean => /^-?\d+$/.test(source);

// double.ToString() since .NET Core 3.0: the shortest text that reads back the same, in E notation outside 1E-05..1E+17.
export function formatDouble(value: number): string {
  if (Number.isNaN(value)) return 'NaN';
  if (!Number.isFinite(value)) return value > 0 ? 'Infinity' : '-Infinity';
  if (value === 0) return Object.is(value, -0) ? '-0' : '0';

  const [mantissa, power] = Math.abs(value).toExponential().split('e');
  const digits = mantissa!.replace('.', '');
  const exponent = Number(power);
  const sign = value < 0 ? '-' : '';

  if (exponent < -4 || exponent > 16) {
    const fraction = digits.length > 1 ? `.${digits.slice(1)}` : '';
    return `${sign}${digits[0]}${fraction}E${exponent < 0 ? '-' : '+'}${String(Math.abs(exponent)).padStart(2, '0')}`;
  }
  if (exponent < 0) return `${sign}0.${'0'.repeat(-exponent - 1)}${digits}`;

  const integer = digits.slice(0, exponent + 1).padEnd(exponent + 1, '0');
  const fraction = digits.slice(exponent + 1);
  return `${sign}${integer}${fraction ? `.${fraction}` : ''}`;
}

// JToken.ToObject<Access>(); null when it throws, which AccessTreeNode skips.
function accessOf(item: Json): number | null {
  if (typeof item === 'boolean') return item ? 1 : 0;
  if (item instanceof JsonNumber) return isInteger(item.source) ? wrapToInt32(BigInt(item.source)) : roundToInt32(Number(item.source));
  if (typeof item !== 'string') return null;

  const text = item.trim();
  if (/^[+-]?\d+$/.test(text)) return int32(BigInt(text));

  let flags = 0;
  for (const part of text.split(',')) {
    const access = ACCESS_NAMES[part.trim().toLowerCase()];
    if (access === undefined) return null;
    flags |= access;
  }
  return flags;
}

const ACCESS_NAMES: Readonly<Record<string, number>> = Object.assign(Object.create(null), {
  r: 1, read: 1, w: 2, write: 2, d: 3, delete: 3, m: 4, maximum: 4
});

const int32 = (value: bigint): number | null => (value >= -2147483648n && value <= 2147483647n ? Number(value) : null);

// A JSON integer is read as a long and cast to the enum's int unchecked; beyond a long it is a BigInteger, which fails.
const wrapToInt32 = (value: bigint): number | null => (BigInt.asIntN(64, value) === value ? Number(BigInt.asIntN(32, value)) : null);

// Convert.ToInt32(double): half to even.
function roundToInt32(value: number): number | null {
  const floor = Math.floor(value);
  const rest = value - floor;
  const rounded = rest > 0.5 || (rest === 0.5 && floor % 2 !== 0) ? floor + 1 : floor;
  return rounded >= -2147483648 && rounded <= 2147483647 ? rounded : null;
}
