// Filter analytics on the storefront (spec openspec/changes/filter-analytics): records what the shopper does with the filters and
// sends it to the store's ingest address. Collection never breaks the page: every call is wrapped, errors reach the client's error
// log at most once per page. Off unless the page config has On, an `analytics` block with a mode other than off, a key and an
// https endpoint; also off for automated browsers (navigator.webdriver) and with ignore=true in the address.
import { analyticsFromConfig } from '../config.js';
import { maskTerm, pickFields } from './events.js';
import { forgetIds, idsAllowed, touchIds, uuid4, uuid7 } from './ids.js';
import { createQueue } from './queue.js';

export const SCHEMA_VERSION = 1;
const QUIET_MS = 1500; // keyword and facet search: sent after this pause in typing
const SAMPLE_KEY = 'of_smp';

const noop = () => {};
/** The tracker of a page where nothing is collected: same methods, does nothing. */
export const NOOP = Object.freeze({
  listView: noop, filterApply: noop, filterRemove: noop, filtersClear: noop, rangeApply: noop, rangeRemove: noop, sortChange: noop,
  keyword: noop, results: noop, moreProducts: noop, pageChange: noop, facetMore: noop, facetSearch: noop, productClick: noop,
  search: noop, suggestPick: noop, leave: noop, flush: noop,
});

/**
 * @param {object} pageConfig   window.OrangeFiltersConfig
 * @param {{ win?: object, now?: () => number, setTimeout?: Function, clearTimeout?: Function, random?: () => number,
 *   report?: (e: Error, ctx: object) => void, page: { type: 'category'|'search', categoryId?: number|null, version: string, build?: string|null } }} deps
 */
export function startTracking(pageConfig, deps) {
  const win = deps.win || globalThis.window;
  try {
    if (!win || !pageConfig || pageConfig.On !== true) return NOOP;
    const settings = analyticsFromConfig(pageConfig);
    if (settings.mode === 'off') return NOOP;
    if (win.navigator?.webdriver === true) return NOOP;
    if (String(win.location?.href || '').includes('ignore=true')) return NOOP;
    return createTracker(settings, { ...deps, win });
  } catch (e) {
    try { deps.report?.(e, { stage: 'analytics' }); } catch { /* never */ }
    return NOOP;
  }
}

function createTracker(settings, deps) {
  const { win, page } = deps;
  const now = deps.now || (() => Date.now());
  const setT = deps.setTimeout || ((fn, ms) => setTimeout(fn, ms));
  const clearT = deps.clearTimeout || ((id) => clearTimeout(id));
  const random = deps.random || Math.random;
  const cryptoObj = win.crypto || globalThis.crypto;

  let reported = false;
  const onError = (e) => {
    if (reported) return;
    reported = true;
    try { deps.report?.(e, { stage: 'analytics' }); } catch { /* never */ }
  };

  const allowIds = () => idsAllowed(settings.mode, win);
  if (!allowIds()) forgetIds(win);

  const sampled = decideSample(settings.sample, allowIds(), win, random);
  if (!sampled) return NOOP;

  const pv = uuid7(now(), cryptoObj);
  const startedAt = now();
  let ids = {};
  let seq = 0;
  let last = null; // name of the last action, for zero_results
  let clicked = false;
  let currentSel = '';
  let left = false;
  const appliedAt = new Map(); // `facet=value` -> time it was picked
  const quiet = new Map(); // pending keyword / facet_search, by key

  const queue = createQueue({
    endpoint: settings.endpoint,
    win,
    setTimeout: setT,
    clearTimeout: clearT,
    onError,
    header: () => {
      const h = { sv: SCHEMA_VERSION, k: settings.key, pv, bid: uuid7(now(), cryptoObj) };
      if (allowIds() && ids.vid) { h.vid = ids.vid; h.sid = ids.sid; } else if (!allowIds()) forgetIds(win);
      return h;
    },
  });

  function emit(name, props = {}) {
    const t = now();
    if (allowIds()) ids = touchIds(win, t, () => uuid4(cryptoObj)); else ids = {};
    seq += 1;
    const event = { n: name, t, q: seq, pt: page.type === 'search' ? 'search' : 'category', v: String(page.version || '') };
    if (Number.isInteger(page.categoryId)) event.cat = page.categoryId;
    if (page.build) event.b = String(page.build);
    queue.push({ ...event, ...pickFields(name, props) });
  }

  const safe = (fn) => (...args) => { try { fn(...args); } catch (e) { onError(e); } };

  function later(key, fn) {
    const pending = quiet.get(key);
    if (pending) clearT(pending.timer);
    const timer = setT(() => { quiet.delete(key); safe(fn)(); }, QUIET_MS);
    quiet.set(key, { timer, fn });
  }

  function runPending() {
    for (const [key, { timer, fn }] of quiet) { clearT(timer); quiet.delete(key); safe(fn)(); }
  }

  const action = (name, props) => { last = name; emit(name, props); };

  const tracker = {
    listView: safe(({ total, sel, sort, mode }) => { currentSel = sel || ''; emit('list_view', { total, sel, sort, mode }); }),
    filterApply: safe((p) => { appliedAt.set(`${p.f}=${p.val}`, now()); action('filter_apply', p); }),
    filterRemove: safe((p) => {
      const key = `${p.f}=${p.val}`;
      const at = appliedAt.get(key);
      appliedAt.delete(key);
      action('filter_remove', { ...p, held_ms: at === undefined ? undefined : now() - at });
    }),
    filtersClear: safe((p) => { appliedAt.clear(); action('filters_clear', p); }),
    rangeApply: safe((p) => action('range_apply', p)),
    rangeRemove: safe((p) => action('range_remove', p)),
    sortChange: safe((p) => action('sort_change', p)),
    keyword: safe(({ term, after }) => later('keyword', () => action('keyword', { term: maskTerm(term), after }))),
    /** After every change of the products: 0 products is a dead end, reported with the whole selection and the last action. */
    results: safe(({ count, sel }) => {
      currentSel = sel || '';
      if (count === 0 && last) emit('zero_results', { sel: currentSel, last });
    }),
    moreProducts: safe((p) => action('more_products', p)),
    pageChange: safe((p) => action('page_change', p)),
    facetMore: safe((p) => emit('facet_more', p)),
    facetSearch: safe(({ f, text }) => later(`facet:${f}`, () => emit('facet_search', { f, len: String(text ?? '').length }))),
    /** The browser is about to leave: sent at once. */
    productClick: safe((p) => { clicked = true; emit('product_click', p); queue.flush(); }),
    search: safe(({ term, results, corrected }) => emit('search', {
      term: maskTerm(term), results, corrected: corrected ? maskTerm(corrected) : undefined,
    })),
    suggestPick: safe(({ pid, term, pos }) => emit('suggest_pick', { pid, term: term === undefined ? undefined : maskTerm(term), pos })),
    leave: safe(() => {
      if (left) return;
      left = true;
      runPending();
      emit('list_leave', { ms: now() - startedAt, sel: currentSel, clicked });
      queue.flush();
    }),
    flush: safe(() => queue.flush()),
  };

  try {
    const doc = win.document;
    doc?.addEventListener?.('visibilitychange', () => {
      if (doc.visibilityState === 'hidden') tracker.leave(); else left = false;
    });
    win.addEventListener?.('pagehide', () => tracker.leave());
  } catch (e) { onError(e); }

  return tracker;
}

/** Collect this page? Decided once per session when ids are kept (so a session is whole or absent), once per page otherwise. */
function decideSample(rate, perSession, win, random) {
  if (rate >= 1) return true;
  if (rate <= 0) return false;
  if (perSession) {
    try {
      const saved = win.sessionStorage.getItem(SAMPLE_KEY);
      if (saved === '1' || saved === '0') return saved === '1';
      const yes = random() < rate;
      win.sessionStorage.setItem(SAMPLE_KEY, yes ? '1' : '0');
      return yes;
    } catch { /* fall through to a per-page decision */ }
  }
  return random() < rate;
}
