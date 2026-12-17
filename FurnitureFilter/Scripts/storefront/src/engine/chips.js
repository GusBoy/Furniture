// The chips above the grid: one per selected facet value and one per set range.
import { RANGES } from '../config.js';
import { displayName } from './facets.js';
import { tf } from '../view/text.js';

const hasBound = (v) => v !== undefined && v !== null && String(v).trim() !== '';

function rangeLabel(def, { min, max }) {
  const p = def.prefix;
  const lo = hasBound(min);
  const hi = hasBound(max);
  if (lo && hi) return `${def.label}: ${p}${min} - ${p}${max}`;
  return lo ? tf('{label}: from {value}', { label: def.label, value: `${p}${min}` }) : tf('{label}: up to {value}', { label: def.label, value: `${p}${max}` });
}

/**
 * @param {Map<string, Set<string>>} selection
 * @param {Record<string, { min: string, max: string }>} ranges
 * @param {string} [keyword]  the word of the category box: its chip comes first
 * @param {(facet: string, value: string) => string} [labelOf]  the text of a value's chip (the Category tree names its node ids)
 * @returns {({ type: 'keyword', label: string } | { type: 'value', facet: string, value: string, label: string } | { type: 'range', name: string, label: string })[]}
 */
export function activeChips(selection, ranges, keyword = '', labelOf = displayName) {
  const chips = [];
  if (String(keyword).trim() !== '') chips.push({ type: 'keyword', label: `"${String(keyword).trim()}"` });
  for (const [facet, values] of selection) {
    for (const value of values) chips.push({ type: 'value', facet, value, label: labelOf(facet, value) });
  }
  for (const def of RANGES) {
    const range = ranges?.[def.name];
    if (range && (hasBound(range.min) || hasBound(range.max))) chips.push({ type: 'range', name: def.name, label: rangeLabel(def, range) });
  }
  return chips;
}
