// The chips above the grid: one per selected facet value and one per set range.
import { RANGES } from '../config.js';
import { displayName } from './facets.js';

const hasBound = (v) => v !== undefined && v !== null && String(v).trim() !== '';

function rangeLabel(def, { min, max }) {
  const p = def.prefix;
  const lo = hasBound(min);
  const hi = hasBound(max);
  if (lo && hi) return `${def.label}: ${p}${min} - ${p}${max}`;
  return lo ? `${def.label}: from ${p}${min}` : `${def.label}: up to ${p}${max}`;
}

/**
 * @param {Map<string, Set<string>>} selection
 * @param {Record<string, { min: string, max: string }>} ranges
 * @returns {({ type: 'value', facet: string, value: string, label: string } | { type: 'range', name: string, label: string })[]}
 */
export function activeChips(selection, ranges) {
  const chips = [];
  for (const [facet, values] of selection) {
    for (const value of values) chips.push({ type: 'value', facet, value, label: displayName(facet, value) });
  }
  for (const def of RANGES) {
    const range = ranges?.[def.name];
    if (range && (hasBound(range.min) || hasBound(range.max))) chips.push({ type: 'range', name: def.name, label: rangeLabel(def, range) });
  }
  return chips;
}
