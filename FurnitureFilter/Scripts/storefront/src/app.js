// The controller: one state object, one render(), and event handlers that only change the state.
import { RANGES } from './config.js';
import { afterCardsLoaded } from './integrations.js';
import { activeChips } from './engine/chips.js';
import { computeView, knownValues, productsWithout } from './engine/facets.js';
import { clampPage, pageCount, pageSlice } from './engine/paginate.js';
import { hasRanges, rangeBounds, rangeFromInputs } from './engine/ranges.js';
import { defaultSortFor, pickSort, sortProducts } from './engine/sort.js';
import { readUrlState, writeUrlState } from './urlstate.js';
import { delegate, qs } from './view/dom.js';
import { searchHeadingHtml } from './view/heading.js';
import { ensureChipsContainer, renderChips } from './view/chips.js';
import { renderFacets, setFacetSearch } from './view/facets.js';
import { loadCards } from './view/grid.js';
import { buildModal, closeModal, openModal, renderModalList } from './view/modal.js';
import { renderPagination, scrollToGrid } from './view/pagination.js';
import { clearRangeInput, clearRangeInputs, readRangeInputs, renderRangeBlocks, updateRangeBounds } from './view/ranges.js';
import { previewSlider, readHandles } from './view/slider.js';
import { buildSidebar, isDrawerOpen, setClearVisible, setDrawerOpen } from './view/sidebar.js';
import { addPanelStyle } from './view/style.js';
import { ensureProductGrid, isMobileDevice, loadStylesheet, revealTheme, setSubcategoriesVisible, startLoader, stopLoader } from './view/theme.js';

/**
 * @param {{ products: object[], settings: object, searchTerm: string|null, searchPartial?: boolean }} options
 *   searchTerm is null on a category page, the phrase on a search page; searchPartial: no product had every word.
 * @returns {boolean} false when the page was left untouched
 */
export function mountFilters({ products, settings, searchTerm, searchPartial = false }) {
  if (!ensureProductGrid()) return false;
  const mobile = isMobileDevice();
  const search = searchTerm !== null;
  // the search page starts on "Relevance", a category on the merchant's sort; a sort in the address wins when the page offers it
  const defaultSort = defaultSortFor(search, settings.sort);
  const saved = readUrlState();
  const sort = pickSort(saved.sort, { search, merchantSort: settings.sort });
  const sidebar = buildSidebar({ sort, mobile, search });
  if (!sidebar) return false;

  loadStylesheet();
  addPanelStyle();
  ensureChipsContainer({ mobile, panel: sidebar.panel });
  startLoader();
  buildModal();

  // ---- state: everything the page shows follows from this
  const known = knownValues(products, settings.hiddenFacets);
  const selection = new Map();
  for (const [facet, values] of saved.facetParams) {
    const valid = [...values].filter((v) => known.get(facet)?.has(v));
    if (valid.length) selection.set(facet, new Set(valid));
  }
  const state = {
    selection,
    ranges: saved.ranges,
    sort,
    page: saved.page,
    collapsed: new Set(),
  };
  let view = { products: [], facets: [] };
  let boundsByName = {}; // the bounds each range block was last drawn with

  renderRangeBlocks(state.ranges);

  function render() {
    view = computeView(products, { selection: state.selection, ranges: state.ranges, hiddenFacets: settings.hiddenFacets });
    const sorted = sortProducts(view.products, state.sort);
    state.page = clampPage(state.page, sorted.length);

    renderFacets(view.facets, state.collapsed);
    renderChips(activeChips(state.selection, state.ranges));
    // a range's own bounds ignore that range, so its slider keeps its extent once it is set
    boundsByName = {};
    const filters = { selection: state.selection, ranges: state.ranges, hiddenFacets: settings.hiddenFacets };
    for (const def of RANGES) boundsByName[def.name] = rangeBounds(productsWithout(products, filters, def.name), def);
    updateRangeBounds(boundsByName, settings.tickedRanges, state.ranges);
    const filtered = state.selection.size > 0 || hasRanges(state.ranges);
    setClearVisible(filtered);
    setSubcategoriesVisible(!filtered);
    renderPagination(state.page, pageCount(sorted.length));
    if (searchTerm !== null) {
      const heading = qs('#search-results-heading');
      if (heading) heading.innerHTML = searchHeadingHtml(sorted.length, searchTerm, searchPartial);
    }
    writeUrlState(state, { facetNames: known.keys(), defaultSort });
    void loadCards(pageSlice(sorted, state.page), { sort: state.sort, onLoaded: afterCardsLoaded });
  }

  const change = (apply) => { apply(); state.page = 1; render(); };

  // ---- events (delegated, so they survive every redraw)
  delegate(document, 'change', 'input[data-facet]', (_, box) => change(() => {
    const picked = state.selection.get(box.dataset.facet) || new Set();
    if (box.checked) picked.add(box.dataset.value); else picked.delete(box.dataset.value);
    if (picked.size) state.selection.set(box.dataset.facet, picked); else state.selection.delete(box.dataset.facet);
  }));

  delegate(document, 'change', '#sort1', (_, select) => change(() => { state.sort = select.value; }));

  delegate(document, 'click', '[data-action="clear"]', () => change(() => {
    state.selection.clear();
    state.ranges = {};
    clearRangeInputs();
  }));

  delegate(document, 'click', '[data-action="chip"]', (_, chip) => change(() => {
    const picked = state.selection.get(chip.dataset.facet);
    if (!picked) return;
    picked.delete(chip.dataset.value);
    if (picked.size === 0) state.selection.delete(chip.dataset.facet);
  }));

  delegate(document, 'click', '[data-action="chip-range"]', (_, chip) => change(() => {
    delete state.ranges[chip.dataset.name];
    clearRangeInput(chip.dataset.name);
  }));

  delegate(document, 'input', '.of-search', (_, box) => {
    setFacetSearch(box.dataset.ofSearch, box.value);
    renderFacets(view.facets, state.collapsed);
  });

  // ranges: a handle that is moved only moves the numbers; releasing it, or typing a number, applies the range
  const applyRange = (name, { min, max }) => {
    const bounds = boundsByName[name];
    if (!bounds) return;
    const range = rangeFromInputs(bounds, min, max);
    change(() => { if (range) state.ranges[name] = range; else delete state.ranges[name]; });
  };
  delegate(document, 'input', '.rs-lo, .rs-hi', (_, handle) => previewSlider(handle.dataset.range, handle.classList.contains('rs-lo') ? 'lo' : 'hi'));
  delegate(document, 'change', '.rs-lo, .rs-hi', (_, handle) => applyRange(handle.dataset.range, readHandles(handle.dataset.range)));
  delegate(document, 'change', '.of-range .minval, .of-range .maxval', (_, field) => {
    const name = field.closest('.of-range').dataset.range;
    applyRange(name, readRangeInputs(name));
  });

  delegate(document, 'click', '[data-action="collapse"]', (_, button) => {
    const facet = button.dataset.facet;
    if (state.collapsed.has(facet)) state.collapsed.delete(facet); else state.collapsed.add(facet);
    renderFacets(view.facets, state.collapsed);
  });

  delegate(document, 'click', '.pagination [data-pageindex]', (event, el) => {
    event.preventDefault();
    state.page = Number(el.dataset.pageindex);
    render();
    scrollToGrid();
  });

  // "Show More" dialog
  let modalFacet = null;
  const refreshModal = () => { const facet = view.facets.find((f) => f.name === modalFacet); if (facet) renderModalList(facet); };
  delegate(document, 'click', '[data-action="more"]', (_, button) => { modalFacet = button.dataset.facet; refreshModal(); openModal(); });
  delegate(document, 'click', '[data-action="modal-close"]', closeModal);
  delegate(document, 'input', '#modalSerch', refreshModal);
  delegate(document, 'click', '#modalUL a[data-value]', (event, link) => {
    event.preventDefault();
    closeModal();
    change(() => {
      const picked = state.selection.get(link.dataset.facet) || new Set();
      picked.add(link.dataset.value);
      state.selection.set(link.dataset.facet, picked);
    });
  });

  // phone drawer
  delegate(document, 'click', '[data-action="drawer-toggle"]', () => setDrawerOpen(!isDrawerOpen()));
  delegate(document, 'click', '[data-action="drawer-close"]', () => setDrawerOpen(false));

  render();
  revealTheme({ search: searchTerm !== null });
  stopLoader();
  return true;
}
