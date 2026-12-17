// The two-handle range slider: two stacked <input type=range> over one track, and the two number fields above them
// (#minval<name>, #maxval<name>). Moving a handle only moves the numbers (previewSlider); the filter is applied by the
// caller on `change` (the handle is released, or a number is typed), so the product list is not redrawn during a drag.
import { esc, qs } from './dom.js';
import { t } from './text.js';

/** Markup of one range block (pure). */
export const sliderHtml = (def) => `<div id="range${esc(def.name)}" class="of-range" data-range="${esc(def.name)}">
  <div class="of-r-title">${esc(def.label)}</div>
  <div class="of-r-fields">
    <label><span class="of-pre">${esc(def.prefix)}</span><input id="minval${esc(def.name)}" class="minval" type="number" step="any" aria-label="${esc(def.label)} min" placeholder="${esc(t('Min'))}"></label>
    <span class="of-dash">&ndash;</span>
    <label><span class="of-pre">${esc(def.prefix)}</span><input id="maxval${esc(def.name)}" class="maxval" type="number" step="any" aria-label="${esc(def.label)} max" placeholder="${esc(t('Max'))}"></label>
  </div>
  <div class="of-r-slider"><div class="of-r-track"><div class="of-r-fill"></div></div>
    <input id="rslo${esc(def.name)}" class="rs-lo" data-range="${esc(def.name)}" type="range" step="1" aria-label="${esc(def.label)} from">
    <input id="rshi${esc(def.name)}" class="rs-hi" data-range="${esc(def.name)}" type="range" step="1" aria-label="${esc(def.label)} to">
  </div>
  <div class="of-r-bounds"><span class="of-r-bmin"></span><span class="of-r-bmax"></span></div>
</div>`;

const handles = (name) => ({ lo: qs(`#rslo${name}`), hi: qs(`#rshi${name}`) });

/** Fill between the handles, and the handle that can still move on top when both stand at the top end. */
function paintFill(name) {
  const { lo, hi } = handles(name);
  const box = qs(`#range${name}`);
  if (!lo || !hi || !box) return;
  const min = Number(lo.min);
  const span = Number(lo.max) - min || 1;
  const fill = qs('.of-r-fill', box);
  fill.style.left = `${((Number(lo.value) - min) / span) * 100}%`;
  fill.style.right = `${((Number(lo.max) - Number(hi.value)) / span) * 100}%`;
  lo.style.zIndex = Number(lo.value) >= Number(lo.max) - span * 0.02 ? '3' : '2';
}

/** A number is written into a field only when it limits something; otherwise the field is empty and shows the bound. */
function writeFields(name) {
  const { lo, hi } = handles(name);
  qs(`#minval${name}`).value = Number(lo.value) > Number(lo.min) ? lo.value : '';
  qs(`#maxval${name}`).value = Number(hi.value) < Number(hi.max) ? hi.value : '';
}

const has = (v) => v !== undefined && v !== null && String(v).trim() !== '' && !Number.isNaN(Number(v));

/**
 * Sets the slider from the state: the bounds (see rangeBounds) and the range in force ({ min, max } with '' for an open end, or none).
 */
export function paintSlider(def, bounds, range) {
  const { lo, hi } = handles(def.name);
  if (!lo || !hi) return;
  for (const handle of [lo, hi]) { handle.min = bounds.min; handle.max = bounds.max; }
  const clamp = (v) => Math.min(Math.max(Number(v), bounds.min), bounds.max);
  lo.value = has(range?.min) ? clamp(range.min) : bounds.min;
  hi.value = has(range?.max) ? clamp(range.max) : bounds.max;
  if (Number(lo.value) > Number(hi.value)) lo.value = hi.value;
  const box = qs(`#range${def.name}`);
  qs('.of-r-bmin', box).textContent = bounds.minText;
  qs('.of-r-bmax', box).textContent = bounds.maxText;
  qs(`#minval${def.name}`).placeholder = String(bounds.min);
  qs(`#maxval${def.name}`).placeholder = String(bounds.max);
  // text the state does not carry (a value on a bound, junk) is dropped
  qs(`#minval${def.name}`).value = has(range?.min) ? range.min : '';
  qs(`#maxval${def.name}`).value = has(range?.max) ? range.max : '';
  paintFill(def.name);
}

/** While a handle is dragged: the lower handle never passes the upper one, the numbers and the fill follow. No filtering. */
export function previewSlider(name, moved) {
  const { lo, hi } = handles(name);
  if (!lo || !hi) return;
  if (Number(lo.value) > Number(hi.value)) { if (moved === 'lo') lo.value = hi.value; else hi.value = lo.value; }
  writeFields(name);
  paintFill(name);
}

/** The handles' values as the pair of texts rangeFromInputs takes. */
export const readHandles = (name) => ({ min: handles(name).lo.value, max: handles(name).hi.value });
