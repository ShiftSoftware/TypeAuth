import { ACCESS } from './access-tree.ts';
import { EMPTY_OR_NULL_KEY, SELF_REFERENCE_KEY, type BankItem } from './action-bank.ts';
import type { Access, AccessibleItems, AccessibleItemsByAccess } from './types.ts';

const LETTERS = Object.keys(ACCESS) as Access[];

export function accessibleItems(items: readonly BankItem[], predicate: (access: Access) => boolean, selfId: readonly string[]): AccessibleItems {
  const allowed = LETTERS.filter((access) => predicate(access)).map((access) => ACCESS[access]!);
  const grants = ({ accesses }: { readonly accesses: readonly number[] }): boolean => accesses.some((access) => allowed.includes(access));

  if (items.some(grants)) return result(true, []);

  const ids = items.flatMap((item) => item.rows.filter(grants).map((row) => row.id));
  const others = ids.filter((id) => id !== SELF_REFERENCE_KEY);
  return result(false, others.length < ids.length ? [...selfId, ...others] : ids);
}

export function accessibleItemsByAccess(items: readonly BankItem[], selfId: readonly string[]): AccessibleItemsByAccess {
  const itemsFor = (wanted: Access): AccessibleItems => accessibleItems(items, (access) => access === wanted, selfId);
  const byAccess = { r: itemsFor('r'), w: itemsFor('w'), d: itemsFor('d'), m: itemsFor('m') };

  return {
    read: byAccess.r,
    write: byAccess.w,
    delete: byAccess.d,
    maximum: byAccess.m,
    for: (access) => {
      if (!Object.hasOwn(byAccess, access)) throw new TypeError(`TypeAuth: ${String(access)} is not an access; use r, w, d or m.`);
      return byAccess[access];
    }
  };
}

// Number('aB3') is NaN, and [NaN].includes(NaN) is true: an id that can't be read must not match a key that can't be read.
function converted<Key>(id: string, converter: (id: string) => Key): Key {
  const key = converter(id);
  if (key === undefined || key === null || Number.isNaN(key)) throw new TypeError(`TypeAuth: the converter can't read the row id ${JSON.stringify(id)}.`);
  return key;
}

function result(wildCard: boolean, accessibleIds: readonly string[]): AccessibleItems {
  const convertIds = <Key>(converter: (id: string) => Key): (Key | null)[] | null =>
    wildCard ? null : accessibleIds.map((id) => (id === EMPTY_OR_NULL_KEY ? null : converted(id, converter)));

  return {
    wildCard,
    accessibleIds,
    convertIds,
    hasAccessTo: <Key>(idOrConverter: string | ((id: string) => Key), ...keys: (Key | null)[]): boolean => {
      if (typeof idOrConverter !== 'function') return wildCard || accessibleIds.includes(idOrConverter);
      if (keys.length === 0) throw new TypeError('TypeAuth: hasAccessTo needs at least one key.');
      const ids = convertIds(idOrConverter);
      return ids === null || keys.some((key) => ids.includes(key));
    }
  };
}
