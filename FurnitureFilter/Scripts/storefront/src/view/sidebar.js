// The filter panel: sort select, Clear link, facet list and range blocks. On a phone the panel sits in a drawer.
import { ASSETS_PATH, sortsFor } from '../config.js';
import { esc, hide, qs, show } from './dom.js';
import { keywordBoxHtml } from './keyword.js';
import { removeThemeFacets } from './theme.js';
import { t } from './text.js';

function findOrCreateSidebar() {
  const existing = qs('aside.page-sidebar');
  if (existing) return existing;
  const aside = document.createElement('aside');
  aside.className = 'page-sidebar';
  aside.id = 'faceted-search-container';
  const anchor = qs('main.page-content') || qs('section.page .page-content');
  if (!anchor) return null;
  anchor.before(aside);
  return aside;
}

/** The sort select; the search page also offers "Relevance". */
export const sortHtml = (sort, search = false) => `<div class="sortDiv1"><label class="form-label" for="sort1">Sort By:</label>
  <select name="sort1" id="sort1" role="listbox">${sortsFor(search).map((s) => `<option value="${s.value}"${s.value === sort ? ' selected' : ''}>${s.title}</option>`).join('')}</select></div>`;

/** `keywordBox` (see keyword.js) goes first, above the Clear link and the facets; empty on the search page. */
export const panelHtml = (keywordBox = '') => `${keywordBox}<div style="height:20px;"><div id="clearDiv" style="display:none;"><br><a style="color: #6293d6; font-size:20px;" data-action="clear" name="">${esc(t('Clear'))}</a></div></div>
  <div id="filterDiv" style="margin-top:-15px;"></div>
  <div><br></div>
  <div class="range" style="margin-bottom:45px;"></div>`;

// a function: the module must load without a page (tests import sortHtml)
const drawerHtml = () => `<div class="sidebar1">
  <div style="display:flex; justify-content:flex-end; width:20px; height:20px; padding:0;"><img class="modal-close" data-action="drawer-close" style="width:20px; height:20px;" src="${window.location.origin}${ASSETS_PATH}/close_icon.png"></div>
  <div class="blocker1" data-action="drawer-close"></div><div class="content1" style="overflow-y:auto!important;"></div></div>`;

const drawerButton = () => `<button type="button" data-action="drawer-toggle" style="width: 100%; margin-top:15px;margin-bottom: 10px; padding: 10px; border: 1px solid #e7e7e7; border-radius:10px;">${esc(t('Show Filters'))}</button>`;

/**
 * Replaces the theme's sidebar with the filter panel.
 * @param {string | null} [keyword]  null: no keyword box (search page, or switched off); a string: the box, holding it
 * @returns {{ panel: HTMLElement } | null} null (page untouched) when there is no place for a sidebar
 */
export function buildSidebar({ sort, mobile, search = false, keyword = null }) {
  const aside = findOrCreateSidebar();
  if (!aside) return null;
  removeThemeFacets();
  aside.innerHTML = sortHtml(sort, search);
  let panel = aside;
  if (mobile) {
    aside.insertAdjacentHTML('beforeend', drawerHtml());
    aside.insertAdjacentHTML('beforebegin', drawerButton());
    panel = qs('.content1', aside);
  } else {
    aside.style.setProperty('width', '25%', 'important');
  }
  panel.insertAdjacentHTML('beforeend', panelHtml(keyword === null ? '' : keywordBoxHtml(keyword)));
  return { panel };
}

export const setClearVisible = (visible) => (visible ? show : hide)(qs('#clearDiv'));

export function setDrawerOpen(open) {
  qs('.sidebar1')?.classList.toggle('visible', open);
  document.body.style.overflow = open ? 'hidden' : '';
}

export const isDrawerOpen = () => Boolean(qs('.sidebar1.visible'));

/** The sort select, kept in sync when the state changes elsewhere. */
export const setSortValue = (sort) => { const select = qs('#sort1'); if (select) select.value = esc(sort); };
