// The Category facet drawn as a tree (spec storefront-filter-panel): +/- to open a branch, guide lines, a count per node, a dash on a
// parent with some picked children. Plain strings, so the markup can be tested without a page; the dash is set by renderFacets afterwards
// (indeterminate is a property, not an attribute).
import { FACET_SCROLL_MIN } from '../config.js';
import { nodeState } from '../engine/tree.js';
import { esc } from './dom.js';
import { facetFrameHtml } from './frame.js';
import { t } from './text.js';

/**
 * @param {{ name: string, values: { name: string, count: number, checked: boolean }[] }} facet  the Category facet of computeView (values are node ids)
 * @param {{ tree: object, picked: Set<string>, expanded: Set<string>, closed: Set<string> }} treeView  closed: branches the shopper shut
 * @param {{ collapsed?: boolean, search?: string }} [options]
 * @returns {string} '' when no node has products
 */
export function treeFacetHtml(facet, { tree, picked, expanded, closed }, { collapsed = false, search = '' } = {}) {
  const counts = new Map(facet.values.map((v) => [v.name, v.count]));
  const state = (id) => nodeState(tree, picked, id);
  const visible = (id) => (counts.get(id) || 0) > 0 || state(id) !== '';
  const needle = search.trim().toLowerCase();
  const matchMemo = new Map();
  // with a search text: the node matches, or a node below it does
  const leadsToMatch = (id) => {
    if (!matchMemo.has(id)) {
      const node = tree.nodes.get(id);
      matchMemo.set(id, visible(id) && (node.name.toLowerCase().includes(needle) || node.children.some(leadsToMatch)));
    }
    return matchMemo.get(id);
  };
  const shown = (id) => visible(id) && (!needle || leadsToMatch(id));
  const lone = tree.roots.filter(shown).length === 1;

  let rows = 0;
  const nodeHtml = (id) => {
    if (!shown(id)) return '';
    rows++;
    const node = tree.nodes.get(id);
    const s = state(id);
    const kids = node.children.filter(shown);
    const open = kids.length > 0 && ((needle && kids.some(leadsToMatch)) || (!closed.has(id) && (expanded.has(id) || s === 'partial' || (lone && node.parent === null))));
    const toggle = kids.length
      ? `<button type="button" class="of-tree-toggle" data-action="tree-toggle" data-node="${esc(id)}" aria-expanded="${open}" aria-label="${esc(t(open ? 'Collapse' : 'Expand'))} ${esc(node.name)}">${open ? '−' : '+'}</button>`
      : '<span class="of-tree-toggle of-tree-leaf" aria-hidden="true"></span>';
    const box = `<input type="checkbox"${s === 'checked' ? ' checked' : ''}${s === 'partial' ? ' data-partial="1"' : ''} class="Category" name="${esc(node.name)}" data-tree-node="${esc(id)}">`;
    const inner = open ? kids.map(nodeHtml).join('') : '';
    return `<li class="of-node"><div class="of-node-row">${toggle}<label class="of-row">${box}<span class="of-name">${esc(node.name)}</span><span class="of-count">${counts.get(id) || 0}</span></label></div>${inner ? `<ul class="of-tree">${inner}</ul>` : ''}</li>`;
  };
  const list = tree.roots.map(nodeHtml).join('');
  if (!list && !needle) return '';

  const body = `<input type="search" class="of-search" data-of-search="${esc(facet.name)}" placeholder="${esc(t('Refine Search...'))}" value="${esc(search)}" autocomplete="off">`
    + (list ? `<div class="of-list${rows > FACET_SCROLL_MIN ? ' of-scroll' : ''}"><ul class="of-tree of-tree-root">${list}</ul></div>` : `<div class="of-none">${esc(t('No matches'))}</div>`);
  return facetFrameHtml(facet.name, collapsed, body, 'of-tree-facet', { tooltip: facet.tooltip || '' });
}
