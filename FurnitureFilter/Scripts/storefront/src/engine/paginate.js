import { PAGE_SIZE } from '../config.js';

export const pageCount = (total) => Math.ceil(total / PAGE_SIZE);

export const clampPage = (page, total) => Math.min(Math.max(Number(page) || 1, 1), Math.max(pageCount(total), 1));

export const pageSlice = (items, page) => items.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);

/** Page numbers to link: ten behind the current one, seven ahead. */
export function pageWindow(page, pages) {
  const first = Math.max(page - 10, 1);
  const last = Math.min(page + 7, pages);
  const numbers = [];
  for (let n = first; n <= last; n++) numbers.push(n);
  return numbers;
}
