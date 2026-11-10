import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fmtCurrency, fmtFloat, parseFloatLike } from '../src/format.js';
import { applyDimensions } from '../src/dimensions.js';
import { fillProduct } from '../src/fillProduct.js';

const fixture = (name) => JSON.parse(readFileSync(new URL(`./fixtures/${name}`, import.meta.url), 'utf8'));
const f32 = Math.fround;

test('fmtFloat matches C# float.ToString()', () => {
  assert.equal(fmtFloat(879.99), '879.99');
  assert.equal(fmtFloat(41), '41');
  assert.equal(fmtFloat(0), '0');
  assert.equal(fmtFloat(30.5), '30.5');
  assert.equal(fmtFloat(79.9899979), '79.99');
  assert.equal(fmtFloat(120.5), '120.5');
});

test('fmtCurrency matches the generator format string', () => {
  assert.equal(fmtCurrency(1234.5), '$1,234.50');
  assert.equal(fmtCurrency(0), 'Zero');
  assert.equal(fmtCurrency(-5), '($5.00)');
});

test('parseFloatLike fails where C# float.Parse throws', () => {
  assert.equal(parseFloatLike(' 30 '), 30);
  assert.equal(parseFloatLike('10.'), 10);
  assert.equal(parseFloatLike('1,299.50'), 1299.5);
  for (const bad of ['', '  ', '30-45', 'abc', '30in', null, undefined]) assert.ok(Number.isNaN(parseFloatLike(bad)), String(bad));
});

test('dimensions: real Hilton texts give the generator values', () => {
  const { cases } = fixture('dimensions.json');
  let standard = 0;
  for (const c of cases) {
    // The feed value is what the generator produced from the product's own value and this text.
    // Applying the text on top of that value must not change it (a different parse would).
    const asFeed = { Width: c.Width, Height: c.Height, Depth: c.Depth };
    const again = applyDimensions(asFeed, c.raw);
    for (const key of ['Width', 'Height', 'Depth']) {
      assert.equal(f32(again[key]), f32(c[key]), `${key} of "${c.raw}"`);
    }
    // The common "30W x 20H x 10D" shapes must be fully recovered from nothing.
    if (/^\d+(\.\d+)?W x \d+(\.\d+)?H x \d+(\.\d+)?D\.?$/i.test(c.raw)) {
      standard++;
      const r = applyDimensions({ Width: 0, Height: 0, Depth: 0 }, c.raw);
      assert.deepEqual([f32(r.Width), f32(r.Height), f32(r.Depth)], [f32(c.Width), f32(c.Height), f32(c.Depth)], c.raw);
    }
  }
  assert.ok(standard >= 2, 'fixture contains the standard W/H/D shape');
});

test('dimensions: unparsable parts keep the product values', () => {
  const base = { Width: 11, Height: 22, Depth: 33 };
  assert.deepEqual(applyDimensions(base, 'see description'), base);
  assert.deepEqual(applyDimensions(base, '30-45"W x ?H x D'), base);
});

test('dimensions: positional fallback fills only empty values', () => {
  assert.deepEqual(applyDimensions({ Width: 0, Height: 0, Depth: 0 }, '30 x 20 x 10'), { Width: 30, Height: 20, Depth: 10 });
  assert.deepEqual(applyDimensions({ Width: 99, Height: 0, Depth: 0 }, '30 x 20 x 10'), { Width: 99, Height: 20, Depth: 10 });
});

const node = (extra = {}) => ({
  entityId: 1, sku: 'S1', name: 'Chair', path: '/chair/',
  brand: { entityId: 5, name: 'Acme' },
  defaultImage: { url: 'https://cdn/x.jpg' },
  prices: { price: { value: 100 }, basePrice: { value: 100 }, salePrice: null, retailPrice: null },
  width: { value: 10 }, height: { value: 20 }, depth: { value: 30 }, weight: { value: 0 },
  customFields: { edges: [] },
  ...extra,
});
const cf = (name, value) => ({ node: { name, value } });
const ctx = (extra = {}) => ({ categoryName: 'Chairs', filterList: [], ...extra });

test('monthly price: real bcirents values give the generator prices', () => {
  const { cases } = fixture('monthly-price.json');
  assert.ok(cases.length > 0);
  for (const c of cases) {
    const v = fillProduct(node({ customFields: { edges: [cf('monthly price', c.raw)] } }), ctx());
    assert.equal(f32(v.SalePrice), f32(c.SalePrice), c.raw);
    assert.equal(v.SalePriceStr, c.SalePriceStr, c.raw);
    assert.equal(v.MonthlyPrice, c.raw);
  }
});

test('monthly price: unparsable value keeps the product and its own price', () => {
  const v = fillProduct(node({ customFields: { edges: [cf('Monthly Price', 'call us')] } }), ctx());
  assert.ok(v, 'product is not dropped (the generator would drop it)');
  assert.equal(v.SalePrice, 100);
  assert.equal(v.SalePriceStr, '100');
});

test('weight: product weight wins, custom field fills only an empty weight', () => {
  const heavy = fillProduct(node({ weight: { value: 50 }, customFields: { edges: [cf('weight', '99 lbs')] } }), ctx());
  assert.equal(heavy.Weight, 50);
  const empty = fillProduct(node({ customFields: { edges: [cf('weight', '99 lbs')] } }), ctx());
  assert.equal(empty.Weight, 99);
  assert.equal(empty.WeightStr, '0', 'the string is formatted before the override, as in the generator');
});

test('weight: "lbs." and stray non-ASCII text parse; garbage is skipped without dropping the product', () => {
  assert.equal(fillProduct(node({ customFields: { edges: [cf('weight', '12.5 lbs.')] } }), ctx()).Weight, 12.5);
  // the generator strips non-ASCII characters in its second attempt, so "12 lbs." followed by a no-break space parses
  assert.equal(fillProduct(node({ customFields: { edges: [cf('weight', '8 lbs. ')] } }), ctx()).Weight, 8);
  const junk = fillProduct(node({ customFields: { edges: [cf('weight', 'heavy')] } }), ctx());
  assert.ok(junk && junk.Weight === 0);
});

test('products without a name or an image are dropped', () => {
  assert.equal(fillProduct(node({ name: '' }), ctx()), null);
  assert.equal(fillProduct(node({ defaultImage: null }), ctx()), null);
});

test('prices: sale price wins, zero retail/price give empty strings', () => {
  const v = fillProduct(node({ prices: { basePrice: { value: 100 }, salePrice: { value: 80 }, retailPrice: { value: 150 } } }), ctx());
  assert.equal(v.SalePrice, 80);
  assert.equal(v.SalePriceStr, '80');
  assert.equal(v.PriceStr, '$100');
  assert.equal(v.RetailPriceStr, '$150');
  const free = fillProduct(node({ prices: { basePrice: { value: 0 }, salePrice: null, retailPrice: null } }), ctx());
  assert.equal(free.PriceStr, '');
  assert.equal(free.RetailPriceStr, '');
});

test('custom fields: Category and Brand first, whitelist applies, dimensions are not facets', () => {
  const edges = [cf('Color', 'Red'), cf('Quality', 'A'), cf('Dimensions', '30"W x 20"D x 40"H')];
  const all = fillProduct(node({ customFields: { edges } }), ctx());
  assert.deepEqual(all.CustomField.map((c) => `${c.Name}=${c.Value}`), ['Category=Chairs', 'Brand=Acme', 'Color=Red', 'Quality=A']);
  assert.equal(all.Width, 30);
  assert.equal(all.Depth, 20);
  assert.equal(all.Height, 40);
  assert.equal(all.Dimensions, '30"W x 20"D x 40"H');

  const limited = fillProduct(node({ customFields: { edges } }), ctx({ filterList: ['color'] }));
  assert.deepEqual(limited.CustomField.map((c) => c.Name), ['Category', 'Brand', 'Color']);
  assert.equal(limited.Width, 10, 'Dimensions is skipped too when the whitelist does not name it, as in the generator');
});

test('custom fields: DontAddCatsToFilter drops the Category facet', () => {
  const v = fillProduct(node(), ctx({ dontAddCatsToFilter: true }));
  assert.deepEqual(v.CustomField.map((c) => c.Name), ['Brand']);
});

test('options become facets only without a whitelist (generator behaviour)', () => {
  const options = { edges: [{ node: { displayName: 'Size', values: { edges: [{ node: { label: 'Queen' } }, { node: { label: 'King' } }] } } }] };
  const on = fillProduct(node({ productOptions: options }), ctx({ includeOptions: true }));
  assert.deepEqual(on.CustomField.filter((c) => c.Name === 'Size').map((c) => c.Value), ['Queen', 'King']);
  const off = fillProduct(node({ productOptions: options }), ctx({ includeOptions: false }));
  assert.equal(off.CustomField.some((c) => c.Name === 'Size'), false);
  const listed = fillProduct(node({ productOptions: options }), ctx({ includeOptions: true, filterList: ['Size'] }));
  assert.equal(listed.CustomField.some((c) => c.Name === 'Size'), false);
});

test('modifiers are not option facets, variant options are', () => {
  const choice = (displayName, isVariantOption, label) => ({ node: { displayName, isVariantOption, values: { edges: [{ node: { label } }] } } });
  const options = { edges: [choice('Size', true, 'Queen'), choice('test option', false, 'test')] };
  const v = fillProduct(node({ productOptions: options }), ctx({ includeOptions: true }));
  assert.deepEqual(v.CustomField.filter((c) => c.Name !== 'Category' && c.Name !== 'Brand').map((c) => `${c.Name}=${c.Value}`), ['Size=Queen']);
  const unknown = fillProduct(node({ productOptions: { edges: [{ node: { displayName: 'Old', values: { edges: [{ node: { label: 'x' } }] } } }] } }), ctx({ includeOptions: true }));
  assert.ok(unknown.CustomField.some((c) => c.Name === 'Old'), 'data without the flag is treated as an option');
});

test('price range only when asked, formatted like the generator', () => {
  const variants = { edges: [{ node: { prices: { price: { value: 10 } } } }, { node: { prices: { price: { value: 1234.5 } } } }] };
  const off = fillProduct(node({ variants }), ctx());
  assert.equal(off.MaxPriceStr, null);
  const on = fillProduct(node({ variants }), ctx({ includePriceRange: true }));
  assert.equal(on.MaxPriceStr, '$1,234.50');
  assert.equal(on.MinPriceStr, '$10.00');
});

test('orange5: 80 real products match the generator feed', () => {
  const nodes = fixture('orange5-products.graphql.json');
  const feed = new Map(fixture('orange5-products.feed.json').map((p) => [p.ID, p]));
  const imageKey = (url) => (url.match(/\/products\/(\d+)\/(?:images\/)?(\d+)\//) ?? []).slice(1).join('/');
  const facets = (list) => list.map((c) => `${c.Name}=${c.Value}`).sort();
  const diffs = [];

  for (const n of nodes) {
    const expected = feed.get(n.entityId);
    // The Category facet holds the subcategory a product was merged from; that rule is covered in categories.test.js.
    const facetCategory = expected.CustomField.find((c) => c.Name === 'Category')?.Value;
    const v = fillProduct(n, { categoryName: expected.Category, catName: facetCategory, filterList: [], includeOptions: true });
    assert.ok(v, `product ${n.entityId} is kept`);
    const check = (field, a, b) => { if (a !== b) diffs.push(`${n.entityId} ${field}: adapter=${JSON.stringify(a)} feed=${JSON.stringify(b)}`); };

    check('Sku', v.Sku, expected.Sku);
    check('Name', v.Name, expected.Name);
    check('DetailsUrl', v.DetailsUrl, expected.DetailsUrl);
    check('BrandName', v.BrandName, expected.BrandName);
    check('BrandID', v.BrandID, expected.BrandID);
    check('SalePrice', f32(v.SalePrice), f32(expected.SalePrice));
    check('SalePriceStr', v.SalePriceStr, expected.SalePriceStr);
    check('PriceStr', v.PriceStr, expected.PriceStr);
    check('RetailPriceStr', v.RetailPriceStr, expected.RetailPriceStr);
    for (const k of ['Width', 'Height', 'Depth', 'Weight']) check(k, f32(v[k]), f32(expected[k]));
    for (const k of ['WidthStr', 'HeightStr', 'DepthStr', 'WeightStr']) check(k, v[k], expected[k]);
    check('Image (product/image id)', imageKey(v.Image), imageKey(expected.Image));
    check('facet values', facets(v.CustomField).join('|'), facets(expected.CustomField).join('|'));
  }

  assert.deepEqual(diffs, [], `\n${diffs.slice(0, 20).join('\n')}\n(${diffs.length} differences)`);
});
