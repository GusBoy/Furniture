import { FACET_SEARCH_MIN, FACET_VISIBLE_LIMIT } from '../config.js';
import { displayName } from '../engine/facets.js';
import { esc, qs, slug } from './dom.js';
import { colorOf, swatchBackground } from './swatch.js';

/** What was typed in each facet's search box; kept here so it survives the redraw after every selection. */
const searches = new Map();
export const setFacetSearch = (facet, text) => { if (text) searches.set(facet, text); else searches.delete(facet); };

const SIZE_BUTTON_MAX_LENGTH = 6;

const inputHtml = (facet, value, extra = '') => `<input type="checkbox"${value.checked ? ' checked' : ''} class="${esc(facet.name)}" name="${esc(value.name)}" data-facet="${esc(facet.name)}" data-value="${esc(value.name)}"${extra}>`;

const rowHtml = (facet, value) => `<label class="of-row">${inputHtml(facet, value)}<span class="of-name">${esc(displayName(facet.name, value.name))}</span><span class="of-count">${value.count}</span></label>`;

const sizeHtml = (facet, value) => `<label class="of-size" title="${esc(displayName(facet.name, value.name))} (${value.count})">${inputHtml(facet, value)}<span class="of-face">${esc(displayName(facet.name, value.name))}</span></label>`;

const swatchHtml = (facet, value, colors) => `<label class="of-swatch" title="${esc(value.name)} (${value.count})">${inputHtml(facet, value)}<span class="of-face" style="background:${esc(swatchBackground(colors))}"></span></label>`;

/**
 * The markup of one facet, or '' when it has nothing to list. Pure (no DOM): see tests.
 * @param {{ name: string, values: { name: string, count: number, checked: boolean }[] }} facet
 * @param {{ collapsed?: boolean, search?: string, supports?: Function }} [options]
 */
export function facetHtml(facet, { collapsed = false, search = '', supports } = {}) {
  const available = facet.values.filter((v) => v.count > 0 || v.checked);
  if (available.length === 0) return '';

  const searchable = available.length > FACET_SEARCH_MIN;
  const needle = searchable ? search.trim().toLowerCase() : '';
  const listed = needle ? available.filter((v) => displayName(facet.name, v.name).toLowerCase().includes(needle)) : available;

  const shownValues = listed.filter((v, i) => i < FACET_VISIBLE_LIMIT || v.checked);
  const asSizes = facet.name === 'Size' && available.every((v) => v.name.length <= SIZE_BUTTON_MAX_LENGTH);
  const swatches = [];
  const rows = [];
  for (const value of shownValues) {
    if (asSizes) { swatches.push(sizeHtml(facet, value)); continue; }
    const colors = facet.name === 'Color' ? (supports ? colorOf(value.name, supports) : colorOf(value.name)) : null;
    if (colors) swatches.push(swatchHtml(facet, value, colors)); else rows.push(rowHtml(facet, value));
  }

  const id = slug(facet.name);
  const body = [
    searchable ? `<input type="search" class="of-search" data-of-search="${esc(facet.name)}" placeholder="Refine Search..." value="${esc(search)}" autocomplete="off">` : '',
    swatches.length ? `<div class="of-swatches">${swatches.join('')}</div>` : '',
    rows.length ? `<div class="of-list${searchable ? ' of-scroll' : ''}">${rows.join('')}</div>` : '',
    searchable && listed.length === 0 ? '<div class="of-none">No matches</div>' : '',
    shownValues.length < listed.length ? `<div class="showMoreDiv"><button type="button" data-action="more" data-facet="${esc(facet.name)}">Show More</button></div>` : '',
  ].join('');

  const state = collapsed ? { cls: 'collapse', expanded: 'false', style: ' style="display:none;"' } : { cls: 'collapse in', expanded: 'true', style: '' };
  return `<div id="filterApp${esc(id)}" class="filterApp of-facet${collapsed ? ' of-collapsed' : ''}"><h1><label><button id="${esc(id)}id" type="button" class="of-head ${state.cls}" aria-expanded="${state.expanded}" data-action="collapse" data-facet="${esc(facet.name)}">${esc(facet.name)}<span class="of-chevron" aria-hidden="true"></span></button></label></h1>`
    + `<div id="demo${esc(id)}" class="${state.cls}" aria-expanded="${state.expanded}"${state.style}>${body}</div></div>`;
}

/** Redraws the facet list from `facets` (see computeView); `collapsed` is a Set of facet names. */
export function renderFacets(facets, collapsed) {
  const root = qs('#filterDiv');
  if (!root) return;

  // the box being typed in loses focus with the redraw: remember it and give it back
  const active = document.activeElement;
  const typing = active instanceof HTMLInputElement && active.classList.contains('of-search') && root.contains(active)
    ? { facet: active.dataset.ofSearch, start: active.selectionStart, end: active.selectionEnd } : null;

  root.innerHTML = facets.map((f) => facetHtml(f, { collapsed: collapsed.has(f.name), search: searches.get(f.name) || '' })).join('');

  if (typing) {
    const box = Array.from(root.querySelectorAll('.of-search')).find((el) => el.dataset.ofSearch === typing.facet);
    if (box) {
      box.focus();
      try { box.setSelectionRange(typing.start, typing.end); } catch { /* a search input may refuse a selection */ }
    }
  }
}
