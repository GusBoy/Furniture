// Product cards are the store's own: they are taken from the theme's search page, so they look like native ones.
import { qs } from './dom.js';

export const MAX_SEARCH_PAGES = 10;
/** Cards asked from the search at once: the page's 12 plus room for look-alike SKUs it also matches. */
export const SEARCH_LIMIT = 24;
let generation = 0;
/** Cards seen in this page's lifetime, ID -> markup. In memory only: the markup carries session-bound links. */
const cardCache = new Map();

const searchTerm = (product, byName = false) => `%22${product.Sku && !byName ? encodeURIComponent(product.Sku) : encodeURI(product.Name)}%22%2C`;

/** Address of one page of the store's search for the SKUs (names when there is no SKU) of `products`. */
export const searchUrl = (origin, products, page, sort, byName = false) =>
  `${origin}/search.php?page=${page}&limit=${SEARCH_LIMIT}&search_query=${products.map((p) => searchTerm(p, byName)).join('')}&ignore=true&arg=undefined&pageCount=1&sort=${sort}`;

/**
 * Picks the cards of the wanted products out of one search page.
 * `cards` are the markup of the page's `li.product` elements; a card belongs to a product when it holds `id="<ID>"`.
 * Returns Map ID -> markup; cards of other products (look-alike SKUs) are not in it.
 */
export function matchCards(cards, ids) {
  const wanted = new Set(ids.map(String));
  const table = new Map();
  for (const html of cards) {
    for (const id of wanted) {
      if (html.indexOf(`id="${id}"`) > 0) {
        table.set(id, html.replace('gb-animate-me', ''));
        wanted.delete(id);
        break;
      }
    }
  }
  return table;
}

/** Markup of the cards in the order of `products`, skipping products whose card was not found. */
export const orderCards = (products, table) =>
  products.map((p) => table.get(String(p.ID))).filter((html) => html !== undefined);

/**
 * Collects the cards of `products` from the search: the first page normally holds them all; next pages are asked
 * only while some are missing (up to MAX_SEARCH_PAGES). `fetchPage(url)` resolves to the cards' markup of that page.
 * `isCurrent()` is checked after each answer; when it turns false the work is dropped and null is returned.
 */
export async function collectCards(products, { origin, sort, fetchPage, isCurrent = () => true, cache = new Map() }) {
  const table = new Map();
  for (const p of products) if (cache.has(String(p.ID))) table.set(String(p.ID), cache.get(String(p.ID)));
  const wanted = products.filter((p) => !table.has(String(p.ID)));
  for (let page = 1; table.size < products.length && page <= MAX_SEARCH_PAGES; page++) {
    const missing = products.filter((p) => !table.has(String(p.ID)));
    const cards = await fetchPage(searchUrl(origin, wanted, page, sort));
    if (!isCurrent()) return null;
    if (cards.length === 0) break;
    for (const [id, html] of matchCards(cards, missing.map((p) => p.ID))) { table.set(id, html); cache.set(id, html); }
  }

  // A batch query can lose a product (many look-alike SKUs fill the answer, long SKUs with slashes): ask for each lost one on its own,
  // by SKU, then by name. A request per lost product, only for those, so the usual page costs nothing extra.
  const lost = products.filter((p) => !table.has(String(p.ID)));
  await Promise.all(lost.map(async (product) => {
    for (const byName of product.Sku ? [false, true] : [true]) {
      if (byName && !product.Name) return;
      const cards = await fetchPage(searchUrl(origin, [product], 1, sort, byName));
      if (!isCurrent()) return;
      const found = matchCards(cards, [product.ID]);
      if (found.size > 0) { for (const [id, html] of found) { table.set(id, html); cache.set(id, html); } return; }
    }
  }));
  if (!isCurrent()) return null;
  return table;
}

async function fetchPageFromStore(url) {
  const response = await fetch(url, { credentials: 'same-origin' });
  const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
  return Array.from(doc.querySelectorAll('li.product'), (card) => card.outerHTML);
}

/**
 * Replaces the grid with the cards of `products` in their order, then calls `onLoaded`.
 * The cards on the page stay until the new ones are all there and are swapped in at once, so the grid never
 * flashes empty. A newer call cancels an older one, so a slow answer never lands in the wrong page.
 * Cards already fetched in this page's lifetime are reused without a request. `env` is for tests: { grid, origin, fetchPage, cache }.
 */
export async function loadCards(products, { sort, onLoaded }, env = {}) {
  const run = ++generation;
  const grid = env.grid ?? qs('.productGrid');
  if (!grid) return;
  if (products.length === 0) { grid.replaceChildren(); return; }

  let table;
  try {
    table = await collectCards(products, {
      origin: env.origin ?? window.location.origin,
      sort,
      fetchPage: env.fetchPage ?? fetchPageFromStore,
      isCurrent: () => run === generation,
      cache: env.cache ?? cardCache,
    });
  } catch { return; }
  if (table === null || run !== generation) return;
  grid.innerHTML = orderCards(products, table).join('');
  if (onLoaded) onLoaded();
}
