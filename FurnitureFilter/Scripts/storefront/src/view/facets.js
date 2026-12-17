import { FACET_SCROLL_MIN, FACET_VISIBLE_LIMIT } from '../config.js';
import { displayName } from '../engine/facets.js';
import { facetLabel } from '../engine/facetrules.js';
import { esc, qs } from './dom.js';
import { facetFrameHtml } from './frame.js';
import { treeFacetHtml } from './tree.js';
import { colorOf, swatchBackground } from './swatch.js';
import { t } from './text.js';

/** What was typed in each facet's search box; kept here so it survives the redraw after every selection. */
const searches = new Map();
export const setFacetSearch = (facet, text) => { if (text) searches.set(facet, text); else searches.delete(facet); };

const SIZE_BUTTON_MAX_LENGTH = 6;

// a single-choice facet (rules.json select: "single") is a radio group named after the facet
const inputHtml = (facet, value, extra = '') => `<input type="${facet.select === 'single' ? 'radio' : 'checkbox'}"${value.checked ? ' checked' : ''} class="${esc(facet.name)}" name="${esc(facet.select === 'single' ? `of-${facet.name}` : value.name)}" data-facet="${esc(facet.name)}" data-value="${esc(value.name)}"${extra}>`;

// rules.json facets.options[].capitalize: each word of the shown name starts with a capital; the value itself (URL, data-value) is unchanged
const capitalized = (text) => text.replace(/(^|[\s\-/(])(\p{Ll})/gu, (m, before, letter) => before + letter.toUpperCase());
const shownName = (facet, value) => (facet.capitalize ? capitalized(displayName(facet.name, value.name)) : displayName(facet.name, value.name));

const rowHtml = (facet, value, hideCounts) => `<label class="of-row">${inputHtml(facet, value)}<span class="of-name">${esc(shownName(facet, value))}</span>${hideCounts ? '' : `<span class="of-count">${value.count}</span>`}</label>`;

const sizeHtml = (facet, value, hideCounts) => `<label class="of-size" title="${esc(shownName(facet, value))}${hideCounts ? '' : ` (${value.count})`}">${inputHtml(facet, value)}<span class="of-face">${esc(shownName(facet, value))}</span></label>`;

const swatchHtml = (facet, value, colors, hideCounts) => `<label class="of-swatch" title="${esc(shownName(facet, value))}${hideCounts ? '' : ` (${value.count})`}">${inputHtml(facet, value)}<span class="of-face" style="background:${esc(swatchBackground(colors))}"></span></label>`;

/**
 * The markup of one facet, or '' when it has nothing to list. Pure (no DOM): see tests.
 * @param {{ name: string, values: { name: string, count: number, checked: boolean }[] }} facet
 * @param {{ collapsed?: boolean, search?: string, supports?: Function, hideCounts?: boolean, swatches?: Map<string, string> }} [options]
 *   hideCounts and swatches (value -> hex colour) are the merchant's display options (rules.json facets)
 */
export function facetHtml(facet, { collapsed = false, search = '', supports, hideCounts = false, swatches: merchantColors = null } = {}) {
  const available = facet.values.filter((v) => v.count > 0 || v.checked);
  if (available.length === 0) return '';

  const asSizes = facet.name === 'Size' && available.every((v) => v.name.length <= SIZE_BUTTON_MAX_LENGTH);
  const colorsOf = (value) => {
    if (facet.name !== 'Color') return null;
    const own = merchantColors?.get(value.name);
    if (own) return [own];
    return supports ? colorOf(value.name, supports) : colorOf(value.name);
  };
  // a search box for every facet whose values are written out (rows or size buttons); colour circles alone have nothing to type
  const searchable = asSizes || available.some((v) => !colorsOf(v));
  const scrolling = available.length > FACET_SCROLL_MIN;
  const needle = searchable ? search.trim().toLowerCase() : '';
  const listed = needle ? available.filter((v) => shownName(facet, v).toLowerCase().includes(needle)) : available;

  const shownValues = listed.filter((v, i) => i < FACET_VISIBLE_LIMIT || v.checked);
  const swatches = [];
  const rows = [];
  for (const value of shownValues) {
    if (asSizes) { swatches.push(sizeHtml(facet, value, hideCounts)); continue; }
    const colors = colorsOf(value);
    if (colors) swatches.push(swatchHtml(facet, value, colors, hideCounts)); else rows.push(rowHtml(facet, value, hideCounts));
  }

  const body = [
    searchable ? `<input type="search" class="of-search" data-of-search="${esc(facet.name)}" placeholder="${esc(t('Refine Search...'))}" value="${esc(search)}" autocomplete="off">` : '',
    swatches.length ? `<div class="of-swatches">${swatches.join('')}</div>` : '',
    rows.length ? `<div class="of-list${scrolling ? ' of-scroll' : ''}">${rows.join('')}</div>` : '',
    searchable && listed.length === 0 ? `<div class="of-none">${esc(t('No matches'))}</div>` : '',
    shownValues.length < listed.length ? `<div class="showMoreDiv"><button type="button" data-action="more" data-facet="${esc(facet.name)}">${esc(t('Show More'))}</button></div>` : '',
  ].join('');

  return facetFrameHtml(facet.name, collapsed, body, '', { label: facetLabel(facet.name), tooltip: facet.tooltip || '' });
}

/**
 * Redraws the facet list from `facets` (see computeView); `collapsed` is a Set of facet names. With `treeView` ({ tree, picked, expanded,
 * closed }, see view/tree.js) the Category facet is drawn as a tree. `display` carries the merchant's hideCounts and swatches.
 */
export function renderFacets(facets, collapsed, treeView = null, display = {}) {
  const root = qs('#filterDiv');
  if (!root) return;

  // the box being typed in loses focus with the redraw: remember it and give it back
  const active = document.activeElement;
  const typing = active instanceof HTMLInputElement && active.classList.contains('of-search') && root.contains(active)
    ? { facet: active.dataset.ofSearch, start: active.selectionStart, end: active.selectionEnd } : null;

  root.innerHTML = facets.map((f) => {
    const options = { collapsed: collapsed.has(f.name), search: searches.get(f.name) || '', hideCounts: display.hideCounts === true, swatches: display.swatches || null };
    return treeView && f.name === 'Category' ? treeFacetHtml(f, treeView, options) : facetHtml(f, options);
  }).join('');
  // a parent with some picked children shows a dash: a property, it cannot be written in the markup
  for (const box of root.querySelectorAll('input[data-partial]')) box.indeterminate = true;

  if (typing) {
    const box = Array.from(root.querySelectorAll('.of-search')).find((el) => el.dataset.ofSearch === typing.facet);
    if (box) {
      box.focus();
      try { box.setSelectionRange(typing.start, typing.end); } catch { /* a search input may refuse a selection */ }
    }
  }
}
