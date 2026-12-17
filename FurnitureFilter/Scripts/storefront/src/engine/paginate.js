import { PAGE_SIZE } from '../config.js';

/** `size`: the merchant's page size (rules.json grid.perPage); 12 without one. */
export const pageCount = (total, size = PAGE_SIZE) => Math.ceil(total / size);

export const clampPage = (page, total, size = PAGE_SIZE) => Math.min(Math.max(Number(page) || 1, 1), Math.max(pageCount(total, size), 1));

export const pageSlice = (items, page, size = PAGE_SIZE) => items.slice((page - 1) * size, page * size);

/** With Load More, `page` counts how many pages have been shown: the first `page * size` items. */
export const shownSlice = (items, page, size = PAGE_SIZE) => items.slice(0, page * size);

/** Page numbers to link: ten behind the current one, seven ahead. */
export function pageWindow(page, pages) {
  const first = Math.max(page - 10, 1);
  const last = Math.min(page + 7, pages);
  const numbers = [];
  for (let n = first; n <= last; n++) numbers.push(n);
  return numbers;
}
