// The Category facet as a tree (spec storefront-filter-panel, design decisions 8-12 of filter-panel-search-and-tree).
//
// The file of a category lists its subcategories ({ Id, ParentId, Name, Path, SortOrder }) and every product carries its own categories
// inside the file (CategoryIds). A product's values of the Category facet become the ids of its nodes AND of all their ancestors, so the
// facet engine (engine/facets.js) needs nothing new: a picked node lets its whole branch through, a node's count is its branch, a product
// of two branches counts in both. What is left here: the tree itself, the three-state selection and the keys of the address.
//
// Node ids are strings everywhere (selection values and data-value attributes are strings).
import { compareValues } from './order.js';

/** True when the file describes a tree; otherwise the Category facet stays the flat list it always was. */
export const hasTree = (subcategories) => Array.isArray(subcategories) && subcategories.length > 0;

const norm = (path) => String(path ?? '').trim().toLowerCase().replace(/\/+$/, '');
const ID_PREFIX = 'id:';

/**
 * @param {{ rootId: number, rootName: string, subcategories: object[] }} data  rootId and rootName: the category of the page
 * @param {object[]} products  the file's products (for the node of the category itself and the products' node sets)
 * @returns {{ nodes: Map<string, { id: string, name: string, path: string|null, parent: string|null, children: string[], own: boolean }>,
 *   roots: string[], nodesOf: (product: object) => Set<string> }}
 */
export function buildTree({ rootId, rootName, subcategories }, products = []) {
  const root = String(rootId);
  const entries = new Map();
  for (const s of Array.isArray(subcategories) ? subcategories : []) {
    if (!s || !Number.isFinite(Number(s.Id)) || String(s.Id) === root || entries.has(String(s.Id))) continue;
    entries.set(String(s.Id), s);
  }
  const parentOf = (id) => {
    const p = String(entries.get(id).ParentId);
    return p !== root && entries.has(p) ? p : null; // a parent outside the list makes a root
  };

  // nodes reachable from the roots; an entry caught in a cycle never is, and is dropped
  const nodes = new Map();
  const order = (a, b) => (Number(entries.get(a).SortOrder) || 0) - (Number(entries.get(b).SortOrder) || 0)
    || compareValues('Category', String(entries.get(a).Name ?? ''), String(entries.get(b).Name ?? ''));
  const childrenOf = new Map();
  for (const id of entries.keys()) {
    const p = parentOf(id);
    if (!childrenOf.has(p)) childrenOf.set(p, []);
    childrenOf.get(p).push(id);
  }
  const visit = (id, parent) => {
    if (nodes.has(id)) return;
    const s = entries.get(id);
    const node = { id, name: String(s.Name ?? ''), path: s.Path ? String(s.Path) : null, parent, children: [], own: false };
    nodes.set(id, node);
    for (const child of (childrenOf.get(id) || []).sort(order)) {
      if (nodes.has(child)) continue;
      node.children.push(child);
      visit(child, id);
    }
  };
  let roots = (childrenOf.get(null) || []).sort(order);
  for (const id of roots) visit(id, null);

  // a subcategory with no product of the file anywhere below it is left out: it could only ever show 0, and picking a parent's other
  // children (unchecking one of them) must not pick an empty one
  if (products.length) {
    const used = new Set();
    for (const p of products) {
      for (const c of Array.isArray(p?.CategoryIds) ? p.CategoryIds : []) {
        for (let id = String(c); id !== null && nodes.has(id) && !used.has(id); id = nodes.get(id).parent) used.add(id);
      }
    }
    for (const id of [...nodes.keys()]) if (!used.has(id)) nodes.delete(id);
    for (const node of nodes.values()) node.children = node.children.filter((c) => nodes.has(c));
    roots = roots.filter((id) => nodes.has(id));
  }

  // the category itself, last, when products sit directly in it (a leaf: picking every other root never turns into it)
  if (products.some((p) => Array.isArray(p?.CategoryIds) && p.CategoryIds.some((c) => String(c) === root))) {
    nodes.set(root, { id: root, name: String(rootName ?? ''), path: null, parent: null, children: [], own: true });
    roots.push(root);
  }

  const cache = new WeakMap();
  const nodesOf = (product) => {
    if (!product || typeof product !== 'object') return new Set();
    let set = cache.get(product);
    if (set) return set;
    set = new Set();
    for (const c of Array.isArray(product.CategoryIds) ? product.CategoryIds : []) {
      for (let id = String(c); id !== null && nodes.has(id) && !set.has(id); id = nodes.get(id).parent) set.add(id);
    }
    cache.set(product, set);
    return set;
  };

  return { nodes, roots, nodesOf };
}

const ancestorsOf = (tree, id) => {
  const out = [];
  for (let p = tree.nodes.get(id)?.parent ?? null; p !== null; p = tree.nodes.get(p)?.parent ?? null) out.push(p);
  return out;
};
const descendantsOf = (tree, id) => (tree.nodes.get(id)?.children || []).flatMap((c) => [c, ...descendantsOf(tree, c)]);

/** 'checked' when the node or an ancestor is picked, 'partial' when a descendant is, '' otherwise. */
export function nodeState(tree, picked, id) {
  if (picked.has(id) || ancestorsOf(tree, id).some((a) => picked.has(a))) return 'checked';
  return descendantsOf(tree, id).some((d) => picked.has(d)) ? 'partial' : '';
}

/**
 * The selection after a click on a node. Always minimal: no node together with its descendant, no full set of children without the parent.
 *  - checking a node drops its descendants, and a parent whose children are now all picked replaces them, up the tree;
 *  - unchecking a node picked through an ancestor drops the ancestor and picks the other nodes along the way down to it.
 * @param {ReturnType<typeof buildTree>} tree
 * @param {Set<string>} picked
 * @param {string} id
 * @returns {Set<string>}
 */
export function toggleNode(tree, picked, id) {
  if (!tree.nodes.has(id)) return new Set(picked);
  const next = new Set(picked);
  if (nodeState(tree, next, id) === 'checked') {
    if (next.has(id)) { next.delete(id); return next; }
    const path = [id, ...ancestorsOf(tree, id)].reverse(); // top ... id
    const top = path.findIndex((a) => next.has(a));
    next.delete(path[top]);
    for (let i = top; i < path.length - 1; i++) {
      for (const c of tree.nodes.get(path[i]).children) if (c !== path[i + 1]) next.add(c);
    }
    return next;
  }
  next.add(id);
  for (const d of descendantsOf(tree, id)) next.delete(d);
  for (let p = tree.nodes.get(id).parent; p !== null; p = tree.nodes.get(p).parent) {
    const children = tree.nodes.get(p).children;
    if (!children.every((c) => next.has(c))) break;
    for (const c of children) next.delete(c);
    next.add(p);
  }
  return next;
}

/** The minimal selection for a set of nodes (from an address): each node checked in turn. */
export function normalizeSelection(tree, ids) {
  let picked = new Set();
  for (const id of ids) if (tree.nodes.has(id) && nodeState(tree, picked, id) !== 'checked') picked = toggleNode(tree, picked, id);
  return picked;
}

/** The value written to the address for a node: its name, or its address (or id:<n>) when another node has the same name. */
export function urlKeyOf(tree, id) {
  const node = tree.nodes.get(id);
  if (!node) return id;
  const twins = [...tree.nodes.values()].filter((n) => n.name === node.name).length;
  if (twins === 1) return node.name;
  return node.path ? norm(node.path) : `${ID_PREFIX}${node.id}`;
}

/** The nodes an address value means: every node of that name (an old link to the flat list meant them all), or the node of that address or id. */
export function nodesForUrl(tree, value) {
  const v = String(value ?? '');
  if (v.startsWith(ID_PREFIX)) return tree.nodes.has(v.slice(ID_PREFIX.length)) ? [v.slice(ID_PREFIX.length)] : [];
  const byName = [...tree.nodes.values()].filter((n) => n.name === v).map((n) => n.id);
  if (byName.length) return byName;
  const path = norm(v);
  return path ? [...tree.nodes.values()].filter((n) => n.path && norm(n.path) === path).map((n) => n.id) : [];
}

/** Display name of a node (chips). */
export const nodeName = (tree, id) => tree.nodes.get(id)?.name ?? id;
