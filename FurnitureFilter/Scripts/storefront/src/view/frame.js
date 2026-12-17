// The frame every facet is drawn in: the heading with its collapse button and the body under it (view/facets.js, view/tree.js).
import { esc, slug } from './dom.js';

/**
 * @param {string} name  facet name  @param {boolean} collapsed  @param {string} body  markup of the values  @param {string} [extraClass]
 * @param {{ label?: string, tooltip?: string }} [heading]  label: the text of the heading (the name by default); tooltip: the merchant's plain-text hint
 */
export function facetFrameHtml(name, collapsed, body, extraClass = '', { label = name, tooltip = '' } = {}) {
  const tip = tooltip ? `<span class="of-tip" title="${esc(tooltip)}" aria-label="${esc(tooltip)}">?</span>` : '';
  const id = slug(name);
  const state = collapsed ? { cls: 'collapse', expanded: 'false', style: ' style="display:none;"' } : { cls: 'collapse in', expanded: 'true', style: '' };
  return `<div id="filterApp${esc(id)}" class="filterApp of-facet${extraClass ? ` ${extraClass}` : ''}${collapsed ? ' of-collapsed' : ''}"><h1><label><button id="${esc(id)}id" type="button" class="of-head ${state.cls}" aria-expanded="${state.expanded}" data-action="collapse" data-facet="${esc(name)}">${esc(label)}<span class="of-chevron" aria-hidden="true"></span></button>${tip}</label></h1>`
    + `<div id="demo${esc(id)}" class="${state.cls}" aria-expanded="${state.expanded}"${state.style}>${body}</div></div>`;
}
