// What the client does to the store's own page: stylesheet, loader, the theme's native facets.
import { ASSETS_PATH, THEME_CSS_PATH } from '../config.js';
import { addStyle, hide, qs, qsa } from './dom.js';

// The theme's rules for these blocks must not win against the layout the client builds.
const REVEAL_CSS = `.grid-bg, .productGrid .product, .pagination-list, .sidebarBlock, .actionBar, .page-sidebar {
  display: inline-block !important;
}`;

const MOBILE_AGENT = /Android|webOS|iPhone|iPad|iPod|BlackBerry|BB|PlayBook|IEMobile|Windows Phone|Kindle|Silk|Opera Mini/i;
export const isMobileDevice = () => MOBILE_AGENT.test(navigator.userAgent);

export function loadStylesheet() {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.type = 'text/css';
  link.href = window.location.origin + THEME_CSS_PATH;
  document.head.appendChild(link);
}

/** The page has something to filter: a product grid, or a category list that gets one. */
export function ensureProductGrid() {
  const grid = qs('.productGrid');
  if (grid) return grid;
  const content = qs('.page-content');
  if (!content || !qs('.navList')) return null;
  content.insertAdjacentHTML('beforeend', "<ul class='productGrid'></ul><nav class='pagination' aria-label='pagination'></nav>");
  return qs('.productGrid');
}

export function startLoader() {
  document.body.classList.add('body_loading');
  document.body.insertAdjacentHTML('beforeend', `<div class="loader_c">
    <div class="full_loader_img"><img style="width:50px;" src="${window.location.origin}${ASSETS_PATH}/hourglass3.svg"></div>
    <div class="ajax-loader"><div class="ajax-loader-circle"><svg class="ajax-loader-circle-svg" viewBox="0 0 500 500"><circle cx="250" cy="250" r="233"></circle></svg></div></div>
  </div>`);
}

export function stopLoader() {
  hide(qs('.loader_c'));
  document.body.classList.remove('body_loading');
}

/** Removes the theme's own facet blocks (the first two .sidebarBlock) that the client replaces. */
export function removeThemeFacets() {
  qsa('.sidebarBlock').slice(0, 2).forEach((block) => block.remove());
}

/** The theme's subcategory tiles sit above the products and push them down: hidden while a filter is on, back when none is. */
export function setSubcategoriesVisible(visible) {
  for (const el of qsa('.subcategory-grid')) {
    if (visible) el.style.removeProperty('display'); else el.style.setProperty('display', 'none', 'important');
  }
}

export function revealTheme({ search }) {
  addStyle(REVEAL_CSS);
  const container = qs('#product-listing-container');
  if (container) {
    container.classList.remove('u-hidden');
    if (search) container.style.setProperty('display', 'inline-block', 'important');
  }
  const actionBar = qs('.actionBar');
  if (actionBar) actionBar.innerHTML = '';
  if (!search) {
    qsa('.subcat').forEach((el) => el.style.setProperty('float', 'none', 'important'));
    qsa('.grid-bg').forEach((el) => el.style.setProperty('display', 'flex', 'important'));
  }
  const icon = qs('.search-icon.submit');
  if (icon) icon.style.marginTop = '25px';
}
