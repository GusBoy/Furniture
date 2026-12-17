// The look of the filter panel, shipped with the client so the store's filterApp2.css needs no change.
// Every rule sits under #filterDiv, #activeFilters, #search-results-heading or an .of- class, so the rest of the theme is left alone.
import { addStyle } from './dom.js';

export const PANEL_CSS = `
#filterDiv { margin-top: 30px !important; }
#filterDiv .of-facet { border-bottom: 1px solid #e7e7e7; padding: 10px 0; margin: 0; }
#filterDiv .of-facet h1 { margin: 0 !important; padding: 0 !important; font-size: 13px !important; line-height: 1.2 !important; font-weight: 700 !important; letter-spacing: .06em; text-transform: uppercase; }
#filterDiv .of-facet h1 label { display: block; margin: 0; padding: 0; font: inherit; }
#filterDiv .of-head { display: flex !important; align-items: center; justify-content: space-between; width: 100%; margin: 0 !important; padding: 4px 0 !important; border: 0 !important; background: none !important; color: inherit; font: inherit; text-align: left; text-transform: inherit; letter-spacing: inherit; cursor: pointer; }
#filterDiv .of-chevron { width: 8px; height: 8px; margin-right: 4px; border-right: 2px solid currentColor; border-bottom: 2px solid currentColor; transform: rotate(45deg); transition: transform .15s; }
#filterDiv .of-collapsed .of-chevron { transform: rotate(-45deg); }
#filterDiv .of-tip { display: inline-block; width: 16px; height: 16px; margin-left: 6px; border: 1px solid currentColor; border-radius: 50%; font-size: 11px; line-height: 14px; text-align: center; cursor: help; opacity: .6; }
#filterDiv .of-row { display: flex !important; align-items: center; gap: 8px; margin: 0 !important; padding: 3px 0; font-size: 14px; line-height: 1.3; cursor: pointer; }
#filterDiv .of-row input { flex: none; margin: 0 !important; display: inline-block !important; }
#filterDiv .of-name { flex: 1 1 auto; min-width: 0; overflow-wrap: anywhere; }
#filterDiv .of-count { flex: none; min-width: 24px; padding: 1px 7px; border-radius: 10px; background: #f0f0f0; color: #555; font-size: 11px; line-height: 16px; text-align: center; }
#filterDiv .of-search { display: block; box-sizing: border-box; width: 100%; height: 32px; margin: 6px 0 4px !important; padding: 4px 10px; border: 1px solid #d6d6d6; border-radius: 4px; font-size: 13px; }
#filterDiv .of-scroll { max-height: 240px; overflow-y: auto; padding-right: 4px; }
#filterDiv .of-none { padding: 6px 0; color: #777; font-size: 13px; }
#filterDiv .of-swatches { display: flex; flex-wrap: wrap; gap: 8px; padding: 6px 0; }
#filterDiv .of-swatch, #filterDiv .of-size { position: relative; margin: 0 !important; cursor: pointer; }
#filterDiv .of-swatch input, #filterDiv .of-size input { position: absolute; opacity: 0; width: 1px; height: 1px; margin: 0 !important; pointer-events: none; }
#filterDiv .of-swatch .of-face { display: block; width: 26px; height: 26px; border-radius: 50%; border: 1px solid #c8c8c8; box-sizing: border-box; }
#filterDiv .of-swatch input:checked + .of-face { box-shadow: 0 0 0 2px #fff, 0 0 0 4px #333; }
#filterDiv .of-swatch input:focus-visible + .of-face, #filterDiv .of-size input:focus-visible + .of-face { outline: 2px solid #6293d6; outline-offset: 2px; }
#filterDiv .of-size .of-face { display: block; min-width: 38px; padding: 6px 10px; border: 1px solid #c8c8c8; border-radius: 4px; background: #fff; font-size: 13px; line-height: 1.2; text-align: center; box-sizing: border-box; }
#filterDiv .of-size input:checked + .of-face { background: #333; border-color: #333; color: #fff; }
#filterDiv .showMoreDiv { padding: 4px 0; }
#filterDiv .of-tree { list-style: none !important; margin: 0 !important; padding: 0 !important; }
#filterDiv .of-tree .of-tree { margin: 0 0 0 9px !important; padding: 0 0 0 10px !important; border-left: 1px solid #d6d6d6; }
#filterDiv .of-node { list-style: none !important; margin: 0 !important; padding: 0 !important; }
#filterDiv .of-node-row { display: flex; align-items: center; gap: 4px; }
#filterDiv .of-node-row .of-row { flex: 1 1 auto; min-width: 0; }
#filterDiv .of-tree-toggle { flex: none; width: 18px; height: 18px; margin: 0 !important; padding: 0 !important; border: 0; border-radius: 50%; background: #e7e7e7; color: #555; font-size: 14px; font-weight: 600; line-height: 18px; text-align: center; cursor: pointer; }
#filterDiv .of-tree-toggle:focus-visible { outline: 2px solid #6293d6; outline-offset: 1px; }
#filterDiv .of-tree-leaf { background: none; cursor: default; }
#activeFilters { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; margin: 0 0 14px; }
#activeFilters:empty { display: none !important; }
#activeFilters .of-chip { display: inline-flex; align-items: center; gap: 6px; padding: 4px 6px 4px 12px; border: 1px solid #d6d6d6; border-radius: 16px; background: #f7f7f7; font-size: 13px; line-height: 1.2; }
#activeFilters .of-chip-x { width: 20px; height: 20px; padding: 0; border: 0; border-radius: 50%; background: transparent; color: #555; font-size: 16px; line-height: 20px; cursor: pointer; }
#activeFilters .of-chip-x:hover { background: #e2e2e2; }
#activeFilters .of-clear-all { padding: 4px 8px; border: 0; background: none; color: #6293d6; font-size: 13px; text-decoration: underline; cursor: pointer; }
.of-keyword { margin: 0 0 14px; }
.of-keyword input { display: block; box-sizing: border-box; width: 100%; height: 36px; margin: 0 !important; padding: 6px 12px; border: 1px solid #d6d6d6; border-radius: 4px; background: #fff; font-size: 14px; }
.of-keyword input:focus { border-color: #6293d6; outline: 0; }
.of-keyword-empty { margin: 20px 0; padding: 24px 12px; border: 1px dashed #d6d6d6; border-radius: 4px; color: #555; font-size: 15px; text-align: center; }
.of-keyword-empty a { margin-left: 6px; color: #6293d6; text-decoration: underline; cursor: pointer; }
.of-oos { display: inline-block; margin-bottom: 4px; padding: 2px 8px; border-radius: 3px; background: #f0f0f0; color: #555; font-size: 11px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; }
#search-results-heading .of-corrected { margin: -6px 0 14px; color: #555; font-size: 14px; }
#search-results-heading .of-partial { margin: -6px 0 14px; color: #777; font-size: 14px; font-style: italic; }
.of-range { padding: 14px 0 6px; border-bottom: 1px solid #e7e7e7; margin: 0; }
.of-range .of-r-title { margin-bottom: 8px; font-size: 13px; font-weight: 700; letter-spacing: .06em; text-transform: uppercase; }
.of-range .of-r-fields { display: flex; align-items: center; gap: 8px; margin-bottom: 14px; }
.of-range .of-r-fields label { display: flex; flex: 1 1 0; align-items: center; min-width: 0; height: 34px; margin: 0; padding: 0 8px; border: 1px solid #d6d6d6; border-radius: 4px; background: #fff; }
.of-range .of-r-fields label:focus-within { border-color: #6293d6; }
.of-range .of-pre { margin-right: 3px; color: #777; font-size: 13px; }
.of-range .of-r-fields input { width: 100% !important; min-width: 0; height: auto !important; margin: 0 !important; padding: 0 !important; border: 0 !important; outline: 0; background: transparent !important; box-shadow: none !important; font-size: 14px; }
.of-range .of-dash { flex: none; color: #777; }
.of-range .of-r-slider { position: relative; height: 28px; margin: 0 10px; }
.of-range .of-r-track { position: absolute; left: 0; right: 0; top: 12px; height: 4px; border-radius: 2px; background: #dcdcdc; }
.of-range .of-r-fill { position: absolute; top: 0; bottom: 0; border-radius: 2px; background: #6293d6; }
.of-range .of-r-slider input[type=range] { position: absolute; left: -10px; top: 0; width: calc(100% + 20px); height: 28px; margin: 0 !important; padding: 0 !important; border: 0 !important; background: transparent !important; pointer-events: none; -webkit-appearance: none; appearance: none; touch-action: none; }
.of-range .of-r-slider input[type=range]::-webkit-slider-runnable-track { height: 28px; background: transparent; }
.of-range .of-r-slider input[type=range]::-moz-range-track { height: 28px; background: transparent; }
.of-range .of-r-slider input[type=range]::-webkit-slider-thumb { -webkit-appearance: none; pointer-events: auto; width: 20px; height: 20px; margin-top: 4px; border: 2px solid #6293d6; border-radius: 50%; background: #fff; box-shadow: 0 1px 3px rgba(0,0,0,.25); cursor: grab; }
.of-range .of-r-slider input[type=range]::-moz-range-thumb { pointer-events: auto; width: 16px; height: 16px; border: 2px solid #6293d6; border-radius: 50%; background: #fff; box-shadow: 0 1px 3px rgba(0,0,0,.25); cursor: grab; }
.of-range .of-r-slider input[type=range]:focus-visible::-webkit-slider-thumb { outline: 2px solid #6293d6; outline-offset: 2px; }
.of-range .of-r-bounds { display: flex; justify-content: space-between; margin-top: 2px; color: #777; font-size: 12px; }
@media (pointer: coarse) {
  .of-range .of-r-slider { height: 36px; }
  .of-range .of-r-track { top: 16px; }
  .of-range .of-r-slider input[type=range] { height: 36px; }
  .of-range .of-r-slider input[type=range]::-webkit-slider-runnable-track { height: 36px; }
  .of-range .of-r-slider input[type=range]::-webkit-slider-thumb { width: 28px; height: 28px; margin-top: 4px; }
  .of-range .of-r-slider input[type=range]::-moz-range-thumb { width: 24px; height: 24px; }
}
`;

// The panel under the theme's search box (view/suggestions.js); added on any page where the suggestions run, not only where the filters do.
export const SUGGEST_CSS = `
.of-suggest { position: fixed; z-index: 2147483000; box-sizing: border-box; min-width: 320px; max-height: 80vh; overflow-y: auto; background: #fff; border: 1px solid #d6d6d6; border-radius: 4px; box-shadow: 0 6px 18px rgba(0,0,0,.15); font-size: 14px; line-height: 1.3; text-align: left; color: #333; }
.of-suggest[hidden] { display: none; }
.of-suggest-title { padding: 8px 12px 4px; color: #777; font-size: 11px; font-weight: 700; letter-spacing: .06em; text-transform: uppercase; }
.of-suggest-status, .of-suggest-did { padding: 12px; color: #555; }
.of-suggest-item { display: flex; align-items: center; gap: 10px; padding: 7px 12px; color: inherit; text-decoration: none; cursor: pointer; }
.of-suggest-item:hover, .of-suggest-item[aria-selected="true"] { background: #f2f2f2; color: inherit; text-decoration: none; }
.of-suggest-item mark { background: none; color: inherit; font-weight: 700; }
.of-suggest-img { flex: none; width: 44px; height: 44px; object-fit: contain; }
.of-suggest-name { flex: 1 1 auto; min-width: 0; overflow-wrap: anywhere; }
.of-suggest-price { flex: none; font-weight: 700; }
.of-suggest-all { justify-content: center; border-top: 1px solid #e7e7e7; font-weight: 700; }
/* only the results: the theme's field sits inside .dropdown--quickSearch (orange5), hiding the dropdown would hide the field */
html.of-suggest-on .quickSearchResults { display: none !important; }
`;

let added = false;
/** Adds the panel styles to the page, once. */
export function addPanelStyle() {
  if (added) return;
  added = true;
  addStyle(PANEL_CSS);
}

let suggestAdded = false;
/** Adds the suggestions' styles to the page, once. */
export function addSuggestStyle() {
  if (suggestAdded) return;
  suggestAdded = true;
  addStyle(SUGGEST_CSS);
}

/**
 * The merchant's own CSS (rules.json css, already stripped of "<" by the parser), after the panel styles so it can override them.
 * Set as text, never as markup; once per page, a second call replaces the first.
 */
export function addMerchantStyle(css) {
  if (typeof css !== 'string' || !css) return;
  let style = document.getElementById('of-merchant-css');
  if (!style) {
    style = document.createElement('style');
    style.id = 'of-merchant-css';
    document.head.appendChild(style);
  }
  style.textContent = css;
}
