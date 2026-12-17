import { pageWindow } from '../engine/paginate.js';
import { esc, qs } from './dom.js';
import { t } from './text.js';

const link = (n, current) => (current
  ? `<li class="pagination-item pagination-item--current"><a class="pagination-link" href="" data-pageindex="${n}" aria-current="page" aria-label="Page ${n}">${n}</a></li>`
  : `<li class="pagination-item"><a class="pagination-link" href="" data-pageindex="${n}" aria-label="Page ${n}">${n}</a></li>`);

const loadMoreHtml = () => `<ul class="pagination-list" style="width:100% !important; justify-content:center;">`
  + `<li class="pagination-item"><button type="button" class="pagination-link" data-action="more-products" style="cursor:pointer; border:0; background:none;">${esc(t('Load more'))}</button></li></ul>`;

/**
 * `loadMore`: a single "Load more" button instead of page numbers, shown only while some products are not yet displayed
 * (design, decision 3). Without it, the usual numbered pagination, unchanged.
 */
export function renderPagination(page, pages, { loadMore = false } = {}) {
  const root = qs('.pagination');
  if (!root) return;
  if (pages <= 1) { root.innerHTML = ''; return; }
  if (loadMore) { root.innerHTML = page < pages ? loadMoreHtml() : ''; return; }
  const next = Math.min(page + 1, pages);
  root.innerHTML = `<ul class="pagination-list" style="width:100% !important;">${pageWindow(page, pages).map((n) => link(n, n === page)).join('')}`
    + `<li class="pagination-item pagination-item--next"><div id="nextBottom"><a class="pagination-link" data-pageindex="${next}" href="" aria-label="Next"> Next`
    + `<i class="icon" data-pageindex="${next}" aria-hidden="true"><svg class="pagination-link" data-pageindex="${next}"><use data-pageindex="${next}" xmlns:xlink="http://www.w3.org/1999/xlink" xlink:href="#icon-chevron-right"></use></svg></i></a></div></li></ul>`;
}

export function scrollToGrid() {
  const grid = qs('.productGrid');
  if (grid) window.scrollTo({ top: grid.getBoundingClientRect().top + window.scrollY, behavior: 'smooth' });
}
