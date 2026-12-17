// The strip of selected filters. Empty (and without height) when nothing is selected.
import { esc, qs } from './dom.js';
import { t } from './text.js';

/**
 * Creates #activeFilters once: before the product grid on a computer, at the top of the drawer panel on a phone.
 * @param {{ mobile: boolean, panel: HTMLElement }} where
 */
export function ensureChipsContainer({ mobile, panel }) {
  const existing = qs('#activeFilters');
  if (existing) return existing;
  const box = document.createElement('div');
  box.id = 'activeFilters';
  box.setAttribute('aria-live', 'polite');
  const grid = qs('.productGrid');
  if (mobile || !grid) panel.prepend(box); else grid.before(box);
  return box;
}

function chipAttrs(chip) {
  if (chip.type === 'keyword') return 'data-action="chip-keyword"';
  if (chip.type === 'range') return `data-action="chip-range" data-name="${esc(chip.name)}"`;
  return `data-action="chip" data-facet="${esc(chip.facet)}" data-value="${esc(chip.value)}"`;
}

export const chipHtml = (chip) => {
  const attrs = chipAttrs(chip);
  return `<span class="of-chip"><span class="of-chip-label">${esc(chip.label)}</span><button type="button" class="of-chip-x" ${attrs} aria-label="Remove ${esc(chip.label)}" title="Remove">&times;</button></span>`;
};

/** @param {ReturnType<typeof import('../engine/chips.js').activeChips>} chips */
export function renderChips(chips) {
  const box = qs('#activeFilters');
  if (!box) return;
  box.innerHTML = chips.length
    ? `${chips.map(chipHtml).join('')}<button type="button" class="of-clear-all" data-action="clear">${esc(t('Clear all'))}</button>`
    : '';
}
