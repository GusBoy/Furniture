// The theme's subcategory tiles hidden while a filter is on (spec storefront-filter-panel, "Subcategory tiles do not push the products down").
// The theme's block `.subcategory-grid` of a parent category holds the tiles AND the products: hiding the block hides the products (the bug
// of 1.5.1-1.6.0: any filter chosen on Living Room emptied the page).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { setSubcategoriesVisible, tileElementsOf } from '../../Scripts/storefront/src/view/theme.js';

const style = () => { const s = new Map(); return { setProperty: (k, v, p) => s.set(k, `${v}${p ? ' !important' : ''}`), removeProperty: (k) => s.delete(k), get: (k) => s.get(k) }; };
const el = (tag, cls = '', children = []) => ({ tag, children, style: style(), matches: (sel) => sel.split(',').some((part) => { const [t, c] = part.trim().split('.'); return (!t || t === tag) && (!c || cls.split(' ').includes(c)); }),
  querySelector: (sel) => { const want = sel.replace(/^\./, ''); const walk = (n) => { for (const c of n.children) { if (c.cls && c.cls.split(' ').includes(want)) return c; const f = walk(c); if (f) return f; } return null; }; return walk({ children }); }, cls });
const withCls = (tag, cls, children) => el(tag, cls, children);

const parent = () => {
  const tiles = withCls('ul', 'navList', []);
  const form = withCls('form', '', [withCls('ul', 'productGrid', [])]);
  const block = withCls('div', 'subcategory-grid has-images', [tiles, form, withCls('div', 'pagination', [])]);
  return { block, tiles, form };
};

test('tiles: a block that holds the product grid loses only its tile list when a filter is on', () => {
  const { block, tiles, form } = parent();
  setSubcategoriesVisible(false, [block]);
  assert.equal(tiles.style.get('display'), 'none !important');
  assert.equal(block.style.get('display'), undefined, 'the block itself stays, the products are in it');
  assert.equal(form.style.get('display'), undefined);
  setSubcategoriesVisible(true, [block]);
  assert.equal(tiles.style.get('display'), undefined, 'back when no filter is on');
});

test('tiles: a block without products is hidden whole and comes back', () => {
  const block = withCls('div', 'subcategory-grid', [withCls('ul', 'navList', [])]);
  setSubcategoriesVisible(false, [block]);
  assert.equal(block.style.get('display'), 'none !important');
  setSubcategoriesVisible(true, [block]);
  assert.equal(block.style.get('display'), undefined);
});

test('tiles: products are never hidden - a block with products and no tile list is left alone', () => {
  const block = withCls('div', 'subcategory-grid', [withCls('form', '', [withCls('ul', 'productGrid', [])])]);
  assert.deepEqual(tileElementsOf(block), []);
  setSubcategoriesVisible(false, [block]);
  assert.equal(block.style.get('display'), undefined);
});
