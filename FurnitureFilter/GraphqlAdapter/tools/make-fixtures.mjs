// Builds test/fixtures/* from real published data. Re-run to refresh; commit the results.
//
//   node tools/make-fixtures.mjs
//   node tools/make-fixtures.mjs --orange5-graphql <dump.json> --orange5-feed <_living-room.json>
//
// The first form needs network only (public feeds). The orange5 part needs a GraphQL dump of one
// category (array of product nodes, as produced by tools/pull-category.mjs) and the matching
// published feed; it keeps 80 products that exist in both.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const out = join(root, 'test', 'fixtures');
mkdirSync(out, { recursive: true });

const args = process.argv.slice(2);
const arg = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
const parse = (text) => JSON.parse(text.replace(/^﻿/, ''));
const fetchJson = async (url) => {
  const r = await fetch(url, { headers: { 'User-Agent': 'Mozilla/5.0' } });
  if (!r.ok) throw new Error(`${url} -> HTTP ${r.status}`);
  return parse(await r.text());
};
const shape = (s) => String(s).replace(/\d+(\.\d+)?/g, '9');

// Dimensions: raw custom field text and the Width/Height/Depth the generator produced.
// Up to 8 samples per distinct text shape so every format is covered.
const hilton = await fetchJson('https://hiltonfurnitureandmattress.com/content/Filter/AllProducts/ProductsViewAll.json');
const perShape = new Map();
for (const p of hilton) {
  if (!p.Dimensions) continue;
  const key = shape(p.Dimensions);
  const list = perShape.get(key) ?? [];
  if (list.length < 8 && !list.some((x) => x.raw === p.Dimensions)) {
    list.push({ raw: p.Dimensions, Width: p.Width, Height: p.Height, Depth: p.Depth });
    perShape.set(key, list);
  }
}
const dimensions = [...perShape].flatMap(([key, items]) => items.map((i) => ({ shape: key, ...i })));
writeFileSync(join(out, 'dimensions.json'), JSON.stringify({
  source: 'https://hiltonfurnitureandmattress.com/content/Filter/AllProducts/ProductsViewAll.json',
  note: 'Width/Height/Depth are the final feed values: they come from the Dimensions text only when it parses, otherwise from the product fields.',
  cases: dimensions,
}, null, 1));
console.log(`dimensions.json: ${dimensions.length} cases, ${perShape.size} shapes`);

// MonthlyPrice: raw "monthly price" custom field and the resulting prices.
const bci = await fetchJson('https://bcirents.com/content/Filter/AllProducts/ProductsViewAll.json');
const monthly = bci.filter((p) => p.MonthlyPrice).slice(0, 12).map((p) => ({
  raw: p.MonthlyPrice, SalePrice: p.SalePrice, SalePriceStr: p.SalePriceStr, PriceStr: p.PriceStr, RetailPriceStr: p.RetailPriceStr,
}));
writeFileSync(join(out, 'monthly-price.json'), JSON.stringify({
  source: 'https://bcirents.com/content/Filter/AllProducts/ProductsViewAll.json',
  note: 'SalePrice is a float32 in the generator, so it is compared with Math.fround.',
  cases: monthly,
}, null, 1));
console.log(`monthly-price.json: ${monthly.length} cases`);

// orange5: GraphQL nodes and the generator's ProductsView entries for the same products.
const gqlPath = arg('--orange5-graphql');
const feedPath = arg('--orange5-feed');
if (gqlPath && feedPath) {
  const nodes = parse(readFileSync(gqlPath, 'utf8'));
  const feed = parse(readFileSync(feedPath, 'utf8'));
  const byId = new Map(feed.ProductsView.map((p) => [p.ID, p]));
  const common = nodes.filter((n) => byId.has(n.entityId));
  // spread over the whole category instead of taking the first 80
  const step = Math.max(1, Math.floor(common.length / 80));
  const picked = common.filter((_, i) => i % step === 0).slice(0, 80);
  writeFileSync(join(out, 'orange5-products.graphql.json'), JSON.stringify(picked));
  writeFileSync(join(out, 'orange5-products.feed.json'), JSON.stringify(picked.map((n) => byId.get(n.entityId))));
  console.log(`orange5 fixtures: ${picked.length} products (of ${common.length} present in both)`);
}
