// The frame every facet is drawn in: the heading with its collapse button and the body under it (view/facets.js, view/tree.js).
import { esc, slug } from './dom.js';

/** @param {string} name  facet name  @param {boolean} collapsed  @param {string} body  markup of the values  @param {string} [extraClass] */
export function facetFrameHtml(name, collapsed, body, extraClass = '') {
  const id = slug(name);
  const state = collapsed ? { cls: 'collapse', expanded: 'false', style: ' style="display:none;"' } : { cls: 'collapse in', expanded: 'true', style: '' };
  return `<div id="filterApp${esc(id)}" class="filterApp of-facet${extraClass ? ` ${extraClass}` : ''}${collapsed ? ' of-collapsed' : ''}"><h1><label><button id="${esc(id)}id" type="button" class="of-head ${state.cls}" aria-expanded="${state.expanded}" data-action="collapse" data-facet="${esc(name)}">${esc(name)}<span class="of-chevron" aria-hidden="true"></span></button></label></h1>`
    + `<div id="demo${esc(id)}" class="${state.cls}" aria-expanded="${state.expanded}"${state.style}>${body}</div></div>`;
}
