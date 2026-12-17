// Suggestions under the theme's search box (spec storefront-search-suggestions): finds the field, loads the catalog at the first focus,
// draws the panel (view/suggestions.js) while the shopper types and takes the keyboard.
//
// The theme listens for `input` on `document`; ours sits on the field itself and stops the event there, so the theme's own quick results
// neither open nor ask the store anything. If anything fails (the files do not load, the search throws) everything is taken down again:
// the handlers go, the class on <html> goes, the error goes to the client's log, and the field works as the theme made it.
import { DEFAULT_FEEDS_URL, KEYWORD_DELAY_MS } from './config.js';
import { loadSuggestProducts } from './feeds.js';
import { EMPTY_RULES, loadRules } from './rules.js';
import { loadSearchIndex } from './search/index.js';
import { findProducts } from './search/page.js';
import { recentSearches } from './search/recent.js';
import { buildVocabulary } from './search/suggest.js';
import { idleHtml, linksFor } from './view/suggestextras.js';
import { LIST_ID, SUGGEST_MIN_CHARS, suggestionsHtml } from './view/suggestions.js';
import { addSuggestStyle } from './view/style.js';

/** The class on <html> that hides the theme's quick results (view/style.js) while ours are on. */
export const ON_CLASS = 'of-suggest-on';
/** Suggestions wait longer for the file than a page does: a slow download only means the theme's quick results, never a broken page. */
export const SUGGEST_LOAD_TIMEOUT_MS = 10000;
/** The panel is as wide as the field, but not narrower than this (and never wider than the window). */
export const PANEL_MIN_WIDTH = 320;

/** The theme's search field: the quick-search one, else the field of a form that goes to search.php. */
export function findSearchInput(doc) {
  return doc.querySelector('input[data-search-quick]') || doc.querySelector('form[action$="/search.php"] input[name="search_query"]');
}

/**
 * @param {object} options
 * @param {Document} options.doc
 * @param {Window} options.win
 * @param {string} [options.feedsUrl]
 * @param {string[][]} [options.synonyms]
 * @param {string} [options.rulesVersion]  the config's rulesVersion: the merchant's hidden and excluded products and synonyms apply (never redirects while typing)
 * @param {object} [deps]   injectable for tests: loadProducts (default loadSuggestProducts: the light file, else the file of all
 *   products), loadIndex, loadRules, report(error, context), cache, delayMs, addStyle
 * @returns {{ detach(): void, input: object } | null}  null when the page has no search field (nothing was touched)
 */
export function attachSuggestions({ doc, win, feedsUrl = DEFAULT_FEEDS_URL, synonyms = [], rulesVersion = null }, deps = {}) {
  const input = findSearchInput(doc);
  if (!input) return null;

  const loadProducts = deps.loadProducts ?? loadSuggestProducts;
  const loadIndex = deps.loadIndex ?? loadSearchIndex;
  const getRules = deps.loadRules ?? ((where) => loadRules(where, { report: deps.report }));
  const delayMs = deps.delayMs ?? KEYWORD_DELAY_MS;
  // where the recent searches are kept (localStorage); null when the browser refuses it
  const recentStore = deps.recentStore !== undefined ? deps.recentStore : localStore(win);
  const root = doc.documentElement;

  let panel = null;
  let loading = null; // the promise of { products, categories, index, vocabulary }
  let data = null;
  let timer = null;
  let turn = 0; // answers of an earlier keystroke are dropped
  let selected = -1;
  let open = false;
  let alive = true;
  let fresh = false; // the panel shows results for what is in the field now; a keystroke makes it stale until the next answer is drawn

  const items = () => (panel ? Array.from(panel.querySelectorAll('[role="option"]')) : []);

  function place() {
    const rect = input.getBoundingClientRect();
    const width = Math.min(Math.max(rect.width, PANEL_MIN_WIDTH), Math.max(win.innerWidth - 16, 0) || PANEL_MIN_WIDTH);
    const left = Math.max(Math.min(rect.left, win.innerWidth - width - 8), 8);
    // fixed, in window coordinates: the theme moves the page itself on a phone (its body sits left of the window while the menu is out),
    // so a position measured from the body would put the panel off the screen (seen on orange5, Pixel 7)
    Object.assign(panel.style, { top: `${rect.bottom}px`, left: `${left}px`, width: `${width}px` });
  }

  function select(n) {
    const all = items();
    selected = n;
    all.forEach((el, i) => el.setAttribute('aria-selected', i === n ? 'true' : 'false'));
    if (n >= 0 && all[n]) input.setAttribute('aria-activedescendant', all[n].id); else input.removeAttribute('aria-activedescendant');
  }

  function show(html) {
    if (!panel) {
      panel = doc.createElement('div');
      panel.className = 'of-suggest';
      panel.id = LIST_ID;
      panel.setAttribute('role', 'listbox');
      doc.body.appendChild(panel);
    }
    panel.innerHTML = html;
    panel.hidden = false;
    place();
    open = true;
    input.setAttribute('aria-expanded', 'true');
    select(-1);
  }

  function close() {
    open = false;
    if (panel) panel.hidden = true;
    input.setAttribute('aria-expanded', 'false');
    select(-1);
  }

  function ensureLoading() {
    if (loading) return loading;
    loading = (async () => {
      // the rules load beside the products and never fail (empty rules instead)
      const rulesLoading = rulesVersion ? Promise.resolve(getRules({ feedsUrl, version: rulesVersion })).catch(() => EMPTY_RULES) : Promise.resolve(EMPTY_RULES);
      const loaded = await loadProducts({ feedsUrl }, { timeoutMs: SUGGEST_LOAD_TIMEOUT_MS, cache: deps.cache });
      if (loaded.kind !== 'products') throw new Error(`suggestions: the products did not load (${loaded.reason})`);
      // the same index key as the search page (search:<build>:v1): light products give the index the same words as the full ones
      const { index } = await loadIndex(loaded.products, loaded.build, deps.cache);
      const rules = (await rulesLoading) || EMPTY_RULES;
      data = { products: loaded.products, categories: loaded.categories, index, vocabulary: buildVocabulary(loaded.products), rules };
      return data;
    })();
    return loading;
  }

  function fail(error) {
    if (!alive) return; // one failure is reported once, whichever of the waiting calls sees it first
    try { deps.report?.(error, { stage: 'suggestions' }); } catch { /* the log must never break the page */ }
    detach();
  }

  async function update() {
    timer = null;
    const mine = ++turn;
    const phrase = String(input.value ?? '').trim();
    if (Array.from(phrase).length < SUGGEST_MIN_CHARS) { showIdle(); return; }
    try {
      if (!data) {
        show(suggestionsHtml({ phrase, loading: true }).html);
        await ensureLoading();
        if (mine !== turn || !alive) return;
      }
      const { found, corrected } = findProducts(data.index, data.products, phrase, { synonyms, vocabulary: data.vocabulary, rules: data.rules });
      const links = linksFor(phrase, data.rules.search.links);
      show(suggestionsHtml({ phrase, products: found.products, total: found.products.length, categories: data.categories, corrected, links }).html);
      fresh = true;
    } catch (error) {
      fail(error);
    }
  }

  // an empty field: the shopper's recent searches and the merchant's popular ones, once the rules are in; nothing to list closes the panel
  function showIdle() {
    if (!data) { close(); return; }
    const search = data.rules.search;
    const { html, items: count } = idleHtml({ recent: search.recentSearches ? recentSearches(recentStore) : [], popular: search.popularSearches });
    if (count === 0) { close(); return; }
    show(html);
    fresh = true;
  }

  const onFocus = () => {
    const mine = turn;
    ensureLoading().then(() => {
      // only when nothing was typed since, and the field still holds too little to search
      if (alive && mine === turn && !timer && Array.from(String(input.value ?? '').trim()).length < SUGGEST_MIN_CHARS) showIdle();
    }).catch(fail);
  };

  const onInput = (event) => {
    // the theme listens on document: it never hears this keystroke
    event.stopPropagation();
    fresh = false;
    if (!loading) ensureLoading().catch(fail);
    if (timer) win.clearTimeout(timer);
    timer = win.setTimeout(update, delayMs);
  };

  const onKeydown = (event) => {
    if (!open) return;
    const all = items();
    if (event.key === 'Escape') {
      // a pending or running update must not open the panel again
      if (timer) { win.clearTimeout(timer); timer = null; }
      turn += 1;
      close();
      return;
    }
    // the entries belong to an earlier phrase while a keystroke waits for its answer: the arrows and Enter are the field's then
    // (Enter sends the form with what is typed, not a product the shopper did not ask for)
    if (!fresh || all.length === 0) return;
    if (event.key === 'ArrowDown') { event.preventDefault(); select(selected + 1 >= all.length ? 0 : selected + 1); return; }
    if (event.key === 'ArrowUp') { event.preventDefault(); select(selected <= 0 ? all.length - 1 : selected - 1); return; }
    if (event.key === 'Enter' && selected >= 0 && all[selected]) {
      event.preventDefault();
      win.location.assign(all[selected].getAttribute('href'));
    }
    // Enter with nothing selected is the theme's: the form is sent as usual
  };

  const onViewport = () => { if (open && panel) place(); };

  const onOutside = (event) => {
    if (!open) return;
    const target = event.target;
    if (target === input || (panel && typeof panel.contains === 'function' && panel.contains(target))) return;
    close();
  };

  function detach() {
    if (!alive) return;
    alive = false;
    turn += 1;
    if (timer) win.clearTimeout(timer);
    input.removeEventListener('focus', onFocus);
    input.removeEventListener('input', onInput);
    input.removeEventListener('keydown', onKeydown);
    doc.removeEventListener('mousedown', onOutside);
    win.removeEventListener?.('scroll', onViewport);
    win.removeEventListener?.('resize', onViewport);
    for (const name of ['role', 'aria-autocomplete', 'aria-expanded', 'aria-controls', 'aria-activedescendant']) input.removeAttribute(name);
    root.classList.remove(ON_CLASS);
    if (panel) { panel.hidden = true; panel.remove?.(); panel = null; }
  }

  (deps.addStyle ?? addSuggestStyle)();
  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('aria-expanded', 'false');
  input.setAttribute('aria-controls', LIST_ID);
  input.addEventListener('focus', onFocus);
  input.addEventListener('input', onInput);
  input.addEventListener('keydown', onKeydown);
  doc.addEventListener('mousedown', onOutside);
  win.addEventListener?.('scroll', onViewport, { passive: true });
  win.addEventListener?.('resize', onViewport);
  root.classList.add(ON_CLASS);
  // a field that already has the focus (autofocus) never fires `focus` for us
  if (doc.activeElement === input) onFocus();

  return { detach, input };
}

/** The browser's localStorage, or null where reading it throws (privacy settings). */
export function localStore(win) {
  try { return win?.localStorage ?? null; } catch { return null; }
}

/**
 * The entry from main.js: suggestions on any page that has the theme's search box, independent of the filters, and only where the page
 * config switches them on (`searchSuggestions: true`). Without the switch, or without the box, the field is not touched.
 * @param {{ config: object, settings: { searchSuggestions: boolean, synonyms: string[][] }, doc: Document, win: Window }} page
 * @returns {boolean} whether the suggestions were asked for (they are attached now, or once the page has been read)
 */
export function startSuggestions({ config, settings, doc, win }, deps = {}) {
  if (!settings.searchSuggestions) return false;
  const attach = () => {
    try {
      attachSuggestions({ doc, win, feedsUrl: config.feedsUrl || DEFAULT_FEEDS_URL, synonyms: settings.synonyms, rulesVersion: config.rulesVersion ?? null }, deps);
    } catch (error) {
      try { deps.report?.(error, { stage: 'suggestions' }); } catch { /* the log must never break the page */ }
    }
  };
  if (doc.readyState === 'loading') doc.addEventListener('DOMContentLoaded', attach); else attach();
  return true;
}
