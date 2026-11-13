import { RANGES } from '../config.js';

const num = (v) => (v === null || v === undefined || v === '' ? null : Number(v));

/** `ranges` is { price: { min, max }, ... } with null or '' for an open end. */
export function inRanges(product, ranges) {
  for (const def of RANGES) {
    const r = ranges[def.name];
    if (!r) continue;
    const min = num(r.min);
    const max = num(r.max);
    const value = product[def.field];
    if (min !== null && !(value >= min)) return false;
    if (max !== null && !(value <= max)) return false;
  }
  return true;
}

export function hasRanges(ranges) {
  return RANGES.some((def) => {
    const r = ranges[def.name];
    return r && (num(r.min) !== null || num(r.max) !== null);
  });
}

const stripPrefix = (def, text) => def.prefix + String(text).replace('$', '');

/**
 * Bounds of one range block over `products`: numeric min/max for the inputs and the text for the label.
 * Null when there are no products. `empty` is true when every value is zero (the block is then useless).
 */
export function rangeBounds(products, def) {
  if (products.length === 0) return null;
  let low = products[0];
  let high = products[0];
  for (const p of products) {
    if (p[def.field] < low[def.field]) low = p;
    if (p[def.field] > high[def.field]) high = p;
  }
  const min = Math.floor(Number(low[def.field]) || 0);
  const max = Math.ceil(Number(high[def.field]) || 0);
  const text = (p) => stripPrefix(def, p[def.textField] ?? p[def.field]);
  return { min, max, label: `${def.label} Range: ${text(low)} - ${text(high)}`, minText: text(low), maxText: text(high), empty: min === 0 && max === 0 };
}

/**
 * The range a slider or a pair of number fields stands for. Values are clamped into the bounds, the lower end never goes above the upper
 * one, and an end that sits on its bound is no limit at all (it stays ''). Null when neither end limits anything.
 * @param {{ min: number, max: number }} bounds
 * @returns {{ min: string, max: string } | null}
 */
export function rangeFromInputs(bounds, minText, maxText) {
  const parse = (text) => {
    const n = num(String(text ?? '').trim());
    return n === null || Number.isNaN(n) ? null : Math.min(Math.max(n, bounds.min), bounds.max);
  };
  let lo = parse(minText);
  const hi = parse(maxText);
  if (lo !== null && hi !== null && lo > hi) lo = hi;
  const min = lo !== null && lo > bounds.min ? String(lo) : '';
  const max = hi !== null && hi < bounds.max ? String(hi) : '';
  return min === '' && max === '' ? null : { min, max };
}

/** The "min-max" form used in the URL; either end may be empty. */
export function parseRange(text) {
  const parts = String(text).split('-');
  if (parts.length !== 2) return null;
  return { min: parts[0], max: parts[1] };
}

export const formatRange = (r) => `${r.min ?? ''}-${r.max ?? ''}`;
