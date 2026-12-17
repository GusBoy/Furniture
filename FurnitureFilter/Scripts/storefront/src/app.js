// The controller: one state object, one render(), and event handlers that only change the state.
import { KEYWORD_DELAY_MS, RANGES } from './config.js';
import { afterCardsLoaded } from './integrations.js';
import { activeChips } from './engine/chips.js';
import { computeView, displayName, knownValues, productsWithout } from './engine/facets.js';
import { buildTree, hasTree, nodeName, nodesForUrl, normalizeSelection, toggleNode, urlKeyOf } from './engine/tree.js';
import { clampPage, pageCount, pageSlice, shownSlice } from './engine/paginate.js';
import { hasRanges, rangeBounds, rangeFromInputs } from './engine/ranges.js';
import { defaultSortFor, pickSort, sortProducts } from './engine/sort.js';
import { applyStock, orderStock } from './engine/stock.js';
import { createKeywordFilter } from './search/category.js';
import { readUrlState, writeUrlState } from './urlstate.js';
import { delegate, qs } from './view/dom.js';
import { searchHeadingHtml } from './view/heading.js';
import { ensureChipsContainer, renderChips } from './view/chips.js';
import { ensureCountContainer, renderCount } from './view/count.js';
import { renderFacets, setFacetSearch } from './view/facets.js';
import { cardIdOf, findCard, loadCards, rememberLastProduct, restoreLastProduct } from './view/grid.js';
import { keywordEmptyHtml } from './view/keyword.js';
import { buildModal, closeModal, openModal, renderModalList } from './view/modal.js';
import { renderPagination, scrollToGrid } from './view/pagination.js';
import { clearRangeInput, clearRangeInputs, readRangeInputs, renderRangeBlocks, updateRangeBounds } from './view/ranges.js';
import { previewSlider, readHandles } from './view/slider.js';
import { buildSidebar, isDrawerOpen, setClearVisible, setDrawerOpen } from './view/sidebar.js';
import { addPanelStyle } from './view/style.js';
import { ensureProductGrid, isMobileDevice, loadStylesheet, revealTheme, setSubcategoriesVisible, startLoader, stopLoader } from './view/theme.js';
import { selString } from './track/events.js';
import { NOOP } from './track/index.js';
import { cardPosition, reportChange, snapshot } from './track/panel.js';

/**
 * @param {{ products: object[], settings: object, searchTerm: string|null, searchPartial?: boolean, searchCorrected?: string|null, categoryTree?: object|null }} options
 *   searchTerm is null on a category page, the phrase on a search page; searchPartial: no product had every word;
 *   searchCorrected: the corrected phrase the products were found by, when the typed one found none;
 *   categoryTree: { rootId, rootName, subcategories } of a category file (the Category facet is a tree when it lists subcategories);
 *   tracker: the filter events of track/index.js (sent to our own ingest only); NOOP when nothing is collected.
 * @returns {boolean} false when the page was left untouched
 */
export function mountFilters({ products, settings, searchTerm, searchPartial = false, searchCorrected = null, categoryTree = null, tracker = NOOP }) {
  if (!ensureProductGrid()) return false;
  const mobile = isMobileDevice();
  const search = searchTerm !== null;
  // the search page starts on "Relevance", a category on the merchant's sort; a sort in the address wins when the page offers it
  const defaultSort = defaultSortFor(search, settings.sort);
  const saved = readUrlState();
  const sort = pickSort(saved.sort, { search, merchantSort: settings.sort });
  // the keyword box: category pages only, unless the merchant's config turned it off
  const keywordBox = !search && settings.categorySearch;
  const sidebar = buildSidebar({ sort, mobile, search, keyword: keywordBox ? saved.keyword : null });
  if (!sidebar) return false;

  loadStylesheet();
  addPanelStyle();
  ensureChipsContainer({ mobile, panel: sidebar.panel });
  ensureCountContainer({ panel: sidebar.panel, search });
  startLoader();
  buildModal();

  // the Category facet as a tree when the file lists subcategories (never on the search page: its file has no tree)
  const tree = !search && categoryTree && hasTree(categoryTree.subcategories) && !settings.hiddenFacets.has('Category') ? buildTree(categoryTree, products) : null;

  // ---- state: everything the page shows follows from this
  const known = knownValues(products, settings.hiddenFacets, tree);
  const selection = new Map();
  for (const [facet, values] of saved.facetParams) {
    // the address carries node names (or addresses); the tree's values are node ids
    const wanted = tree && facet === 'Category' ? [...normalizeSelection(tree, [...values].flatMap((v) => nodesForUrl(tree, v)))] : [...values];
    const valid = wanted.filter((v) => known.get(facet)?.has(v));
    if (valid.length) selection.set(facet, new Set(valid));
  }
  const state = {
    selection,
    ranges: saved.ranges,
    sort,
    page: saved.page,
    keyword: keywordBox ? saved.keyword : '',
    collapsed: new Set(),
    expanded: new Set(), // tree branches the shopper opened
    closed: new Set(), // and shut (a branch with a picked node opens by itself until it is shut)
  };
  const treeView = () => (tree ? { tree, picked: state.selection.get('Category') || new Set(), expanded: state.expanded, closed: state.closed } : null);
  const drawFacets = () => renderFacets(view.facets, state.collapsed, treeView());
  const chipLabel = (facet, value) => (tree && facet === 'Category' ? nodeName(tree, value) : displayName(facet, value));
  const urlValue = (facet, value) => (tree && facet === 'Category' ? urlKeyOf(tree, value) : value);
  // the products that have the keyword's words (strict; the index is built when the first word is typed); all of them without a keyword
  const keywordFilter = createKeywordFilter(products, { synonyms: settings.synonyms });
  let view = { products: [], facets: [] };
  let boundsByName = {}; // the bounds each range block was last drawn with
  let sorted = []; // the full filtered+sorted list of the last render(), so Load More can slice further without recomputing it
  let pages = 1;

  const onCardsLoaded = () => { afterCardsLoaded(); restoreLastProduct((id) => findCard(qs('.productGrid'), id)); };
  const oosLabel = () => (settings.outOfStock === 'off' ? null : settings.outOfStockLabel);

  renderRangeBlocks(state.ranges);

  function render() {
    const base = state.keyword ? keywordFilter(state.keyword) : products;
    const stocked = applyStock(base, settings.outOfStock);
    view = computeView(stocked, { selection: state.selection, ranges: state.ranges, hiddenFacets: settings.hiddenFacets, tree });
    sorted = orderStock(sortProducts(view.products, state.sort), settings.outOfStock);
    pages = pageCount(sorted.length);
    state.page = clampPage(state.page, sorted.length);

    drawFacets();
    renderChips(activeChips(state.selection, state.ranges, state.keyword, chipLabel));
    // a range's own bounds ignore that range, so its slider keeps its extent once it is set
    boundsByName = {};
    const filters = { selection: state.selection, ranges: state.ranges, hiddenFacets: settings.hiddenFacets, tree };
    for (const def of RANGES) boundsByName[def.name] = rangeBounds(productsWithout(stocked, filters, def.name), def);
    updateRangeBounds(boundsByName, settings.tickedRanges, state.ranges);
    const filtered = state.selection.size > 0 || hasRanges(state.ranges) || state.keyword !== '';
    setClearVisible(filtered);
    setSubcategoriesVisible(!filtered);
    const shown = settings.loadMore ? shownSlice(sorted, state.page) : pageSlice(sorted, state.page);
    renderPagination(state.page, pages, { loadMore: settings.loadMore });
    renderCount(sorted.length, settings.loadMore && shown.length < sorted.length ? shown.length : null);
    if (searchTerm !== null) {
      const heading = qs('#search-results-heading');
      if (heading) heading.innerHTML = searchHeadingHtml(sorted.length, searchTerm, searchPartial, searchCorrected);
    }
    writeUrlState(state, { facetNames: known.keys(), defaultSort, urlValue });
    void loadCards(shown, { sort: state.sort, outOfStockLabel: oosLabel(), onLoaded: onCardsLoaded });
    // nothing in the category has the keyword's words: say so, with a way back (facets that leave nothing keep the empty grid they always had)
    if (state.keyword && base.length === 0) qs('.productGrid')?.insertAdjacentHTML('afterbegin', keywordEmptyHtml(state.keyword));
  }

  // one Load More fetch at a time: two in flight together would race the shared card-loading generation counter
  // and could drop a page of products instead of appending it
  let loadingMore = false;

  /** Adds the next page of products after the ones already shown, without touching or re-fetching them (design, decision 3). */
  function loadMoreProducts() {
    if (loadingMore || state.page >= pages) return;
    loadingMore = true;
    const before = shownSlice(sorted, state.page);
    state.page += 1;
    const after = shownSlice(sorted, state.page);
    renderPagination(state.page, pages, { loadMore: true });
    renderCount(sorted.length, after.length < sorted.length ? after.length : null);
    tracker.moreProducts({ page: state.page, shown: after.length });
    writeUrlState(state, { facetNames: known.keys(), defaultSort, urlValue });
    void loadCards(after.slice(before.length), { sort: state.sort, outOfStockLabel: oosLabel(), append: true, onLoaded: onCardsLoaded })
      .finally(() => { loadingMore = false; });
  }

  // every change of the products goes through here, and so to the tracker: what changed, how (via) and the counts before and after
  const change = (apply, how = {}) => {
    const before = snapshot(state);
    const beforeCount = sorted.length;
    apply();
    state.page = 1;
    render();
    reportChange(tracker, before, snapshot(state), { ...how, beforeCount, count: sorted.length, bounds: boundsByName });
  };

  // ---- events (delegated, so they survive every redraw)
  delegate(document, 'change', 'input[data-facet]', (_, box) => change(() => {
    const picked = state.selection.get(box.dataset.facet) || new Set();
    if (box.checked) picked.add(box.dataset.value); else picked.delete(box.dataset.value);
    if (picked.size) state.selection.set(box.dataset.facet, picked); else state.selection.delete(box.dataset.facet);
  }));

  // a tree node: the selection stays minimal (a parent replaces all its children, unchecking a child of a picked parent keeps its siblings)
  delegate(document, 'change', 'input[data-tree-node]', (_, box) => change(() => {
    if (!tree) return;
    const picked = toggleNode(tree, state.selection.get('Category') || new Set(), box.dataset.treeNode);
    if (picked.size) state.selection.set('Category', picked); else state.selection.delete('Category');
  }, { via: 'tree' }));

  delegate(document, 'click', '[data-action="tree-toggle"]', (_, button) => {
    const id = button.dataset.node;
    if (button.getAttribute('aria-expanded') === 'true') { state.expanded.delete(id); state.closed.add(id); } else { state.closed.delete(id); state.expanded.add(id); }
    drawFacets();
  });

  delegate(document, 'change', '#sort1', (_, select) => change(() => { state.sort = select.value; }));

  const clearKeyword = () => {
    state.keyword = '';
    const box = qs('#of-keyword');
    if (box) box.value = '';
  };

  delegate(document, 'click', '[data-action="clear"]', () => change(() => {
    state.selection.clear();
    state.ranges = {};
    clearRangeInputs();
    clearKeyword();
  }, { via: 'clear' }));

  delegate(document, 'click', '[data-action="chip"]', (_, chip) => change(() => {
    const picked = state.selection.get(chip.dataset.facet);
    if (!picked) return;
    picked.delete(chip.dataset.value);
    if (picked.size === 0) state.selection.delete(chip.dataset.facet);
  }, { via: 'chip' }));

  delegate(document, 'click', '[data-action="chip-keyword"]', (event) => { event.preventDefault(); change(clearKeyword, { via: 'chip' }); });

  // the keyword narrows the category as it is typed; a short pause keeps a fast typist from a redraw per letter
  let keywordTimer = null;
  delegate(document, 'input', '#of-keyword', (_, box) => {
    clearTimeout(keywordTimer);
    keywordTimer = setTimeout(() => change(() => { state.keyword = box.value.trim(); }), KEYWORD_DELAY_MS);
  });

  delegate(document, 'click', '[data-action="chip-range"]', (_, chip) => change(() => {
    delete state.ranges[chip.dataset.name];
    clearRangeInput(chip.dataset.name);
  }, { via: 'chip' }));

  delegate(document, 'input', '.of-search', (_, box) => {
    tracker.facetSearch({ f: box.dataset.ofSearch, text: box.value });
    setFacetSearch(box.dataset.ofSearch, box.value);
    drawFacets();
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
    drawFacets();
  });

  delegate(document, 'click', '.pagination [data-pageindex]', (event, el) => {
    event.preventDefault();
    state.page = Number(el.dataset.pageindex);
    render();
    tracker.pageChange({ page: state.page, shown: pageSlice(sorted, state.page).length });
    scrollToGrid();
  });

  delegate(document, 'click', '[data-action="more-products"]', (event) => { event.preventDefault(); loadMoreProducts(); });

  // any link inside a card: remembered so the list can return to it (design, decision 4)
  delegate(document, 'click', '.productGrid a', (_, link) => {
    const li = link.closest('li.product');
    const id = li && cardIdOf(li);
    if (id) rememberLastProduct(id);
    if (id) tracker.productClick({ pid: Number(id), pos: cardPosition(sorted, id), sel: selString(state.selection, state.ranges), page: state.page });
  });

  // "Show More" dialog
  let modalFacet = null;
  const refreshModal = () => { const facet = view.facets.find((f) => f.name === modalFacet); if (facet) renderModalList(facet); };
  delegate(document, 'click', '[data-action="more"]', (_, button) => {
    modalFacet = button.dataset.facet;
    tracker.facetMore({ f: modalFacet });
    refreshModal();
    openModal();
  });
  delegate(document, 'click', '[data-action="modal-close"]', closeModal);
  delegate(document, 'input', '#modalSerch', (_, box) => { tracker.facetSearch({ f: modalFacet, text: box.value }); refreshModal(); });
  delegate(document, 'click', '#modalUL a[data-value]', (event, link) => {
    event.preventDefault();
    closeModal();
    change(() => {
      const picked = state.selection.get(link.dataset.facet) || new Set();
      picked.add(link.dataset.value);
      state.selection.set(link.dataset.facet, picked);
    }, { via: 'modal' });
  });

  // phone drawer
  delegate(document, 'click', '[data-action="drawer-toggle"]', () => setDrawerOpen(!isDrawerOpen()));
  delegate(document, 'click', '[data-action="drawer-close"]', () => setDrawerOpen(false));

  render();
  tracker.listView({ total: products.length, sel: selString(state.selection, state.ranges), sort: state.sort, mode: settings.loadMore ? 'loadMore' : 'pages' });
  revealTheme({ search: searchTerm !== null });
  stopLoader();
  return true;
}
