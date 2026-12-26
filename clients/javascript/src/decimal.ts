export interface Decimal {
  readonly negative: boolean;
  readonly coefficient: bigint;
  readonly scale: number;
}

const MAX_COEFFICIENT = (1n << 96n) - 1n;
const MAX_SCALE = 28;

// NumberStyles.Number: white space and a sign on either side, group separators in the integer part, one point.
const NUMBER = /^[\t-\r ]*([+-])?(?:(\d[\d,]*)?(?:\.(\d*))?)([+-])?[\t-\r ]*$/;

export function parseDecimal(text: string): Decimal {
  const match = NUMBER.exec(text);
  const integer = match?.[2]?.replaceAll(',', '') ?? '';
  const fraction = match?.[3] ?? '';
  if (!match || (match[1] && match[4]) || integer.length + fraction.length === 0) {
    throw new RangeError(`"${text}" is not a decimal number.`);
  }

  const negative = (match[1] ?? match[4]) === '-';
  const exact = BigInt(integer + fraction || '0');
  let scale = Math.min(fraction.length, MAX_SCALE);
  let coefficient = round(exact, fraction.length - scale);

  while (coefficient > MAX_COEFFICIENT && scale > 0) {
    scale--;
    coefficient = round(exact, fraction.length - scale);
  }

  if (coefficient > MAX_COEFFICIENT) throw new RangeError(`"${text}" is too large for a decimal.`);
  return { negative, coefficient, scale };
}

// Drops digits, rounding half to even, as decimal.Parse does.
function round(value: bigint, digits: number): bigint {
  if (digits <= 0) return value;
  const divisor = 10n ** BigInt(digits);
  const quotient = value / divisor;
  const twice = (value % divisor) * 2n;
  return twice > divisor || (twice === divisor && quotient % 2n === 1n) ? quotient + 1n : quotient;
}

// A JavaScript number without an exponent, which decimal.Parse doesn't read: 1e-7 is 0.0000001.
export function decimalText(value: number): string {
  if (!Number.isFinite(value)) throw new RangeError(`${value} is not a decimal number.`);
  const [, sign, integer, fraction = '', exponent] = /^(-?)(\d+)(?:\.(\d+))?(?:e([+-]\d+))?$/.exec(String(value))!;
  if (exponent === undefined) return String(value);
  const shift = Number(exponent);
  return shift < 0
    ? `${sign}0.${'0'.repeat(-shift - 1)}${integer}${fraction}`
    : `${sign}${integer}${fraction.padEnd(shift, '0')}`;
}

export function formatDecimal(value: Decimal): string {
  const digits = value.coefficient.toString().padStart(value.scale + 1, '0');
  const point = digits.length - value.scale;
  const text = value.scale === 0 ? digits : `${digits.slice(0, point)}.${digits.slice(point)}`;
  return value.negative && value.coefficient !== 0n ? `-${text}` : text;
}

export function compareDecimals(first: Decimal, second: Decimal): number {
  const scale = Math.max(first.scale, second.scale);
  const a = signed(first) * 10n ** BigInt(scale - first.scale);
  const b = signed(second) * 10n ** BigInt(scale - second.scale);
  return a < b ? -1 : a > b ? 1 : 0;
}

const signed = (value: Decimal): bigint => (value.negative ? -value.coefficient : value.coefficient);
