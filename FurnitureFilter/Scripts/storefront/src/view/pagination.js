import { pageWindow } from '../engine/paginate.js';
import { qs } from './dom.js';

const link = (n, current) => (current
  ? `<li class="pagination-item pagination-item--current"><a class="pagination-link" href="" data-pageindex="${n}" aria-current="page" aria-label="Page ${n}">${n}</a></li>`
  : `<li class="pagination-item"><a class="pagination-link" href="" data-pageindex="${n}" aria-label="Page ${n}">${n}</a></li>`);

export function renderPagination(page, pages) {
  const root = qs('.pagination');
  if (!root) return;
  if (pages <= 1) { root.innerHTML = ''; return; }
  const next = Math.min(page + 1, pages);
  root.innerHTML = `<ul class="pagination-list" style="width:100% !important;">${pageWindow(page, pages).map((n) => link(n, n === page)).join('')}`
    + `<li class="pagination-item pagination-item--next"><div id="nextBottom"><a class="pagination-link" data-pageindex="${next}" href="" aria-label="Next"> Next`
    + `<i class="icon" data-pageindex="${next}" aria-hidden="true"><svg class="pagination-link" data-pageindex="${next}"><use data-pageindex="${next}" xmlns:xlink="http://www.w3.org/1999/xlink" xlink:href="#icon-chevron-right"></use></svg></i></a></div></li></ul>`;
}

export function scrollToGrid() {
  const grid = qs('.productGrid');
  if (grid) window.scrollTo({ top: grid.getBoundingClientRect().top + window.scrollY, behavior: 'smooth' });
}
