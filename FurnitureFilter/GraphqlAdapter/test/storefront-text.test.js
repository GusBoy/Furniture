import { test } from 'node:test';
import assert from 'node:assert/strict';
import { setTexts, t } from '../../Scripts/storefront/src/view/text.js';
import { searchHeadingHtml, POPULAR_NOTE } from '../../Scripts/storefront/src/view/heading.js';
import { parseRules } from '../../Scripts/storefront/src/rules.js';

test('t: English by default, the merchant text when set, back to English when cleared', () => {
  setTexts(null);
  assert.equal(t('Show More'), 'Show More');
  setTexts(parseRules({ format: 1, texts: { 'Show More': 'Показать ещё' } }).texts);
  assert.equal(t('Show More'), 'Показать ещё');
  assert.equal(t('Clear All'), 'Clear All');
  setTexts(undefined);
  assert.equal(t('Show More'), 'Show More');
});

test('searchHeadingHtml: popular fallback says nothing matched, with the merchant text and the typed phrase escaped', () => {
  setTexts(null);
  const html = searchHeadingHtml(3, '<b>sofa</b>', false, null, true);
  assert.match(html, /0 results for '&lt;b&gt;sofa&lt;\/b&gt;'/);
  assert.ok(html.includes(POPULAR_NOTE));
  setTexts(parseRules({ format: 1, texts: { [POPULAR_NOTE]: 'Ничего не нашлось, вот популярное' } }).texts);
  assert.match(searchHeadingHtml(3, 'x', false, null, true), /Ничего не нашлось/);
  setTexts(null);
  assert.match(searchHeadingHtml(3, 'x'), /3 results for 'x'/);
});

test('tf and th: the merchant wording with places filled; th strips tags from the wording and escapes values', async () => {
  const { setTexts, tf, th } = await import('../../Scripts/storefront/src/view/text.js');
  const { esc } = await import('../../Scripts/storefront/src/view/dom.js');
  const { countText } = await import('../../Scripts/storefront/src/view/count.js');
  setTexts(new Map([['Showing {shown} of {total}', '{shown} из {total}'], ["No results for '{phrase}'", '<b>Нет</b> «{phrase}»']]));
  try {
    assert.equal(countText(30, 12), '12 из 30');
    assert.equal(countText(1), '1 product');
    assert.equal(tf('{count} products', { count: 5 }), '5 products');
    assert.equal(th("No results for '{phrase}'", { phrase: '<i>x</i>' }, esc), '&lt;b&gt;Нет&lt;/b&gt; «&lt;i&gt;x&lt;/i&gt;»');
  } finally { setTexts(null); }
  assert.equal(th("No results for '{phrase}'", { phrase: "a'b" }, esc), "No results for 'a&#39;b'");
});

test('range chips: "from" and "up to" follow the merchant texts; the default wording is unchanged', async () => {
  const { activeChips } = await import('../../Scripts/storefront/src/engine/chips.js');
  const ranges = { width: { min: '', max: '40' }, depth: { min: '5', max: '' } };
  setTexts(null);
  assert.deepEqual(activeChips(new Map(), ranges).map((c) => c.label), ['Width: up to 40', 'Depth: from 5']);
  setTexts(parseRules({ format: 1, texts: { '{label}: up to {value}': '{label}: до {value}', '{label}: from {value}': '{label}: от {value}' } }).texts);
  assert.deepEqual(activeChips(new Map(), ranges).map((c) => c.label), ['Width: до 40', 'Depth: от 5']);
  setTexts(null);
});
