// The "N products" line above the grid (spec storefront-product-grid, design decision 5). Never on the search page,
// which already carries the count in its own heading ("N results for '…'").
import { qs } from './dom.js';
import { t, tf } from './text.js';

/** "N products" / "1 product"; "Showing M of N" while Load More has not shown everything yet. */
export function countText(total, shown = null) {
  if (shown !== null && shown < total) return tf('Showing {shown} of {total}', { shown, total });
  return tf(total === 1 ? '{count} product' : '{count} products', { count: total });
}

/**
 * Creates #of-count once, directly before the product grid. On a phone #activeFilters moves into the
 * collapsed filter drawer (ensureChipsContainer), but the count line still has to read "above the grid" on
 * the page itself, not hidden behind "Show Filters" — so it anchors to the grid, not to the chips strip.
 */
export function ensureCountContainer({ panel, search }) {
  if (search) return null;
  const existing = qs('#of-count');
  if (existing) return existing;
  const box = document.createElement('div');
  box.id = 'of-count';
  box.setAttribute('aria-live', 'polite');
  const grid = qs('.productGrid');
  if (grid) grid.before(box);
  else panel.prepend(box);
  return box;
}

/** Updates #of-count; a no-op where it was never created (the search page). */
export function renderCount(total, shown = null) {
  const box = qs('#of-count');
  if (box) box.textContent = countText(total, shown);
}
