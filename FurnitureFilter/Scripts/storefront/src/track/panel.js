// The bridge between the filter panel (app.js) and the tracker: which events one change of the panel's state makes. The panel
// takes a snapshot before a change and calls reportChange after its render, with how the change came (via) and the product counts.
import { selString } from './events.js';

/** A copy of the parts of the panel state the events describe; the panel keeps changing its own objects. */
export function snapshot(state) {
  return {
    selection: new Map([...(state.selection || new Map())].map(([facet, values]) => [facet, new Set(values)])),
    ranges: Object.fromEntries(Object.entries(state.ranges || {}).map(([name, r]) => [name, r && { ...r }])),
    sort: state.sort,
    keyword: state.keyword || '',
  };
}

const end = (text) => (text === '' || text === undefined || text === null ? undefined : Number(text));
const removeVia = (via) => (via === 'tree' || via === 'chip' ? via : 'box');
const applyVia = (via) => (via === 'tree' || via === 'modal' ? via : 'box');

function countOf(s) {
  let n = 0;
  for (const values of s.selection.values()) n += values.size;
  n += Object.values(s.ranges).filter(Boolean).length;
  if (s.keyword) n += 1;
  return n;
}

/**
 * @param {object} tracker   from startTracking (track/index.js): its methods never throw, but a stand-in might
 * @param {object} before    snapshot() before the change
 * @param {object} after     snapshot() after it
 * @param {{ via?: 'box'|'tree'|'modal'|'chip'|'clear', beforeCount: number, count: number, bounds?: object }} how
 *   bounds: the lowest and highest value of each range (for range_apply's lo/hi)
 */
export function reportChange(tracker, before, after, { via = 'box', beforeCount, count, bounds = {} }) {
  try {
    if (via === 'clear') {
      tracker.filtersClear({ count: countOf(before), after: count });
    } else {
      for (const [facet, values] of after.selection) {
        const had = before.selection.get(facet);
        for (const value of values) {
          if (!had?.has(value)) tracker.filterApply({ f: facet, val: value, via: applyVia(via), before: beforeCount, after: count });
        }
      }
      for (const [facet, values] of before.selection) {
        const has = after.selection.get(facet);
        for (const value of values) if (!has?.has(value)) tracker.filterRemove({ f: facet, val: value, via: removeVia(via), after: count });
      }
      for (const [name, r] of Object.entries(after.ranges)) {
        const was = before.ranges[name];
        if (r && (!was || was.min !== r.min || was.max !== r.max)) {
          const b = bounds[name] || {};
          tracker.rangeApply({ r: name, min: end(r.min), max: end(r.max), lo: b.min, hi: b.max, after: count });
        }
      }
      for (const [name, r] of Object.entries(before.ranges)) if (r && !after.ranges[name]) tracker.rangeRemove({ r: name, after: count });
      if (after.sort !== before.sort) tracker.sortChange({ from: before.sort, to: after.sort });
      if (after.keyword && after.keyword !== before.keyword) tracker.keyword({ term: after.keyword, after: count });
    }
    tracker.results({ count, sel: selString(after.selection, after.ranges) });
  } catch { /* collection never breaks the panel */ }
}

/** The position of a card in the whole filtered and sorted list, from 1 (the same product on page 2 is not position 1). */
export function cardPosition(sorted, id) {
  const index = sorted.findIndex((p) => String(p.ID) === String(id));
  return index < 0 ? undefined : index + 1;
}
