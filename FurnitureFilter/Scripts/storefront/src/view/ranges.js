import { RANGES } from '../config.js';
import { hide, qs, show } from './dom.js';
import { paintSlider, sliderHtml } from './slider.js';

/** Draws all five blocks (hidden until bounds arrive), filling the number fields from `ranges`. */
export function renderRangeBlocks(ranges) {
  const root = qs('.range');
  root.innerHTML = RANGES.map(sliderHtml).join('');
  for (const def of RANGES) {
    hide(qs(`#range${def.name}`));
    writeInputs(def.name, ranges[def.name]);
  }
}

function writeInputs(name, range) {
  qs(`#minval${name}`).value = range?.min ?? '';
  qs(`#maxval${name}`).value = range?.max ?? '';
}

/**
 * Bounds per range name (see rangeBounds) and the ranges in force: sets every slider. A block shows only when the merchant ticked it
 * and its products differ in that value.
 */
export function updateRangeBounds(boundsByName, tickedRanges, ranges = {}) {
  for (const def of RANGES) {
    const bounds = boundsByName[def.name];
    if (!bounds) continue;
    paintSlider(def, bounds, ranges[def.name]);
    (tickedRanges.has(def.name) && !bounds.empty && bounds.min < bounds.max ? show : hide)(qs(`#range${def.name}`));
  }
}

export function readRangeInputs(name) {
  return { min: qs(`#minval${name}`).value, max: qs(`#maxval${name}`).value };
}

export const clearRangeInput = (name) => writeInputs(name, null);

export function clearRangeInputs() {
  for (const def of RANGES) writeInputs(def.name, null);
}
