// C#'s TextCombine: how a text action's values from several trees, or several rows, become one, and what a value covers.
import { compareDecimals, formatDecimal, parseDecimal } from './decimal.ts';
import type { TextAction, TextRule } from './types.ts';

export class TypeAuthError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'TypeAuthError';
  }
}

export interface Combiner {
  fold(values: readonly (string | null)[]): string | null;
  within(held: string | null, value: string | null): boolean;
}

export function combiner(action: TextAction, rule: TextRule | undefined): Combiner {
  const { combine, minimum, maximum, path } = action;

  if (combine.rule === 'pick' || combine.rule === 'maxDecimal') {
    const winner = combine.rule === 'maxDecimal' ? maxOfDecimals : winnerOf(path, rule);
    const normalize = (value: string | null): string | null => (value === null ? null : winner(value, value));

    return {
      fold: (values) => fold(values, minimum, (first, second) => (first === null ? second : winner(first, second))),
      within(held, value) {
        if (value === null || value === minimum) return true;
        if (held === null) return false;
        if (combine.rule === 'maxDecimal') return compareDecimals(parseDecimal(value), parseDecimal(held)) <= 0;
        return normalize(winner(held, value)) === normalize(held);
      }
    };
  }

  const { separator } = combine;
  const covers = combine.rule === 'unionList' ? (held: string, entry: string) => held === entry : coversOf(path, rule);
  const isNothing = (entry: string): boolean => entry.length === 0 || entry === minimum;
  const entries = (value: string | null): string[] => (value === null ? [] : value.split(separator).filter((entry) => !isNothing(entry)));
  const covered = (held: readonly string[], entry: string): boolean => held.some((item) => (maximum !== null && item === maximum) || covers(item, entry));

  return {
    fold: (values) =>
      fold(values, minimum, (first, second) => {
        const all = [...new Set([...entries(first), ...entries(second)])];
        if (all.length === 0) return minimum;
        if (maximum !== null && all.includes(maximum)) return maximum;
        return all.sort(ordinal).join(separator);
      }),
    within(held, value) {
      const heldEntries = entries(held);
      return entries(value).every((entry) => covered(heldEntries, entry));
    }
  };
}

function fold(values: readonly (string | null)[], minimum: string | null, combine: (first: string | null, second: string) => string | null): string | null {
  let result: string | null = null;
  let any = false;
  for (const value of values) {
    if (value === null) continue;
    result = any ? combine(result, value) : value;
    any = true;
  }
  return any ? result : minimum;
}

function winnerOf(path: string, rule: TextRule | undefined): (first: string, second: string) => string | null {
  if (rule && 'winner' in rule) return rule.winner;
  return () => {
    throw new TypeAuthError(`TypeAuth: ${path} combines its values with a C# function (TextCombine.Pick). Pass its JavaScript equivalent as rules['${path}'].winner.`);
  };
}

function coversOf(path: string, rule: TextRule | undefined): (held: string, entry: string) => boolean {
  if (rule && 'covers' in rule) return rule.covers;
  return () => {
    throw new TypeAuthError(`TypeAuth: ${path} decides what a value covers with a C# function (TextCombine.List). Pass its JavaScript equivalent as rules['${path}'].covers.`);
  };
}

function maxOfDecimals(first: string, second: string): string {
  const a = parseDecimal(first);
  const b = parseDecimal(second);
  const order = compareDecimals(a, b);
  if (order !== 0) return formatDecimal(order > 0 ? a : b);

  // Equal values written differently (50 and 50.0): the shorter, so that either order gives the same text.
  const textA = formatDecimal(a);
  const textB = formatDecimal(b);
  if (textA.length !== textB.length) return textA.length < textB.length ? textA : textB;
  return ordinal(textA, textB) <= 0 ? textA : textB;
}

const ordinal = (a: string, b: string): number => (a < b ? -1 : a > b ? 1 : 0);
