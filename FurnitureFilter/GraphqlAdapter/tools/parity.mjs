// Compares what the adapter builds from Storefront GraphQL with the feeds the generator published.
//
//   node tools/parity.mjs --store https://orange5.mybigcommerce.com --token-file <file> [options]
//
//   --category /bedroom/bedroom-sets/king   one category (repeatable); default: every category
//   --max-products 500                      categories above this count stay on feeds (skipped)
//   --folder OrangeFilters                  folder under /content/ holding Category/*.json
//   --out report.md   --json report.json    where to write the report (default: print only)
//   --no-options                            do not turn product options into facets
//   --no-ranks                              skip the BEST_SELLING pass
//
// Git Bash rewrites arguments that look like paths: run with MSYS_NO_PATHCONV=1 when using --category.
//
// Products are matched by ID, never by position: published ProductIds are unreliable (the "Feed
// defects" section counts exactly that), so the comparison must not inherit the defect.
import { readFileSync, writeFileSync } from 'node:fs';
import { createClient } from '../src/client.js';
import { compareCategory, feedDefects } from '../src/parity.js';

const args = process.argv.slice(2);
const flag = (name) => args.includes(name);
const option = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
const options = (name) => args.flatMap((a, i) => (a === name ? [args[i + 1]] : []));

const store = (option('--store') ?? '').replace(/\/$/, '');
const tokenFile = option('--token-file');
if (!store || !(tokenFile || process.env.STOREFRONT_TOKEN)) {
  console.error('usage: node tools/parity.mjs --store <https://shop> --token-file <file> [--category /path] [--out report.md]');
  process.exit(2);
}
const token = process.env.STOREFRONT_TOKEN ?? readFileSync(tokenFile, 'utf8').trim();
const maxProducts = Number(option('--max-products') ?? 500);
const folder = option('--folder') ?? 'OrangeFilters';
const only = options('--category').map((c) => c.toLowerCase());

const UA = { 'User-Agent': 'Mozilla/5.0' };
const client = createClient({
  endpoint: `${store}/graphql`,
  token,
  fetchImpl: (url, init) => fetch(url, { ...init, headers: { ...init.headers, ...UA } }),
});

const slug = (path) => `${path.toLowerCase().replaceAll('/', '_')}.json`;

async function publishedFeed(path) {
  const response = await fetch(`${store}/content/${folder}/Category/${slug(path)}`, { headers: UA });
  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`feed ${path}: HTTP ${response.status}`);
  return JSON.parse((await response.text()).replace(/^﻿/, ''));
}

const started = Date.now();
const tree = await client.loadCategoryTree();
const selected = tree.filter((c) => c.productCount > 0 && (only.length === 0 || only.includes(c.path.toLowerCase())));
console.error(`${tree.length} categories, ${selected.length} selected`);

const rows = [];
for (const [i, category] of selected.entries()) {
  const row = { path: category.path, productCount: category.productCount };
  try {
    if (category.productCount > maxProducts) {
      Object.assign(row, { status: 'skipped', reason: `over ${maxProducts} products stays on feeds` });
    } else {
      const published = await publishedFeed(category.path);
      if (!published) {
        Object.assign(row, { status: 'no-feed', reason: 'no published feed for this category' });
      } else {
        const { feed, warnings, nodes } = await client.loadCategory(
          category, { includeOptions: !flag('--no-options') }, { maxProducts, ranks: !flag('--no-ranks') });
        // Any category the product really belongs to is a valid `Category` value: the generator also leaks sibling categories.
        const valid = new Map(nodes.map((n) => [n.entityId, new Set((n.categories?.edges ?? []).map((e) => e.node?.name))]));
        const result = compareCategory(feed, published, valid);
        Object.assign(row, {
          status: 'compared',
          adapterProducts: feed.ProductsView.length,
          feedProducts: published.ProductsView.length,
          common: result.common,
          onlyFeed: result.onlyFeed.length,
          onlyGraphql: result.onlyGraphql.length,
          onlyFeedIds: result.onlyFeed,
          onlyGraphqlIds: result.onlyGraphql,
          acceptedCategory: result.acceptedCategory.length,
          fieldDiffs: Object.fromEntries([...result.diffs].map(([k, v]) => [k, v.length])),
          examples: Object.fromEntries([...result.diffs].map(([k, v]) => [k, v.slice(0, 3)])),
          feedDefects: feedDefects(published),
          feedUpdated: published.Updated ?? null,
          warnings: warnings.length,
        });
      }
    }
  } catch (error) {
    Object.assign(row, { status: 'error', reason: error.message });
  }
  rows.push(row);
  console.error(`[${i + 1}/${selected.length}] ${category.path}: ${row.status}`);
}

const compared = rows.filter((r) => r.status === 'compared');
const withDiffs = compared.filter((r) => Object.keys(r.fieldDiffs).length > 0);
const sum = (key) => compared.reduce((s, r) => s + r[key], 0);
const byField = {};
for (const r of compared) for (const [k, n] of Object.entries(r.fieldDiffs)) byField[k] = (byField[k] ?? 0) + n;
const defects = compared.reduce((s, r) => ({
  total: s.total + r.feedDefects.total,
  outOfBounds: s.outOfBounds + r.feedDefects.outOfBounds,
  wrongTarget: s.wrongTarget + r.feedDefects.wrongTarget,
}), { total: 0, outOfBounds: 0, wrongTarget: 0 });
const ageHours = (r) => { const t = Date.parse(r.feedUpdated ?? ''); return Number.isNaN(t) ? null : (Date.now() - t) / 3600000; };
const stale = compared.filter((r) => (ageHours(r) ?? 0) > 48);
const categoriesWithDefects = compared.filter((r) => r.feedDefects.outOfBounds + r.feedDefects.wrongTarget > 0).length;

const summary = {
  store, date: new Date().toISOString(), seconds: Math.round((Date.now() - started) / 1000),
  categories: rows.length, compared: compared.length,
  skipped: rows.filter((r) => r.status === 'skipped').length,
  noFeed: rows.filter((r) => r.status === 'no-feed').length,
  errors: rows.filter((r) => r.status === 'error').length,
  withFieldDifferences: withDiffs.length, fieldDifferencesByField: byField,
  products: { common: sum('common'), onlyInFeed: sum('onlyFeed'), onlyInGraphql: sum('onlyGraphql') },
  acceptedCategoryChoices: sum('acceptedCategory'),
  feedDefects: defects, categoriesWithFeedDefects: categoriesWithDefects, staleFeeds: stale.length,
};

const pct = (a, b) => (b === 0 ? '0' : ((a / b) * 100).toFixed(1));
const lines = [];
lines.push(`# Parity report: ${store}`, '', `Generated ${summary.date} in ${summary.seconds} s. Products are matched by ID.`, '');
lines.push('## Summary', '');
lines.push(`- categories with products: ${summary.categories}; compared: ${summary.compared}; skipped (too large): ${summary.skipped}; no published feed: ${summary.noFeed}; errors: ${summary.errors}`);
lines.push(`- categories with field or facet differences on common products: **${summary.withFieldDifferences}** of ${summary.compared}`);
lines.push(`- products in both: ${summary.products.common}; only in the published feed: ${summary.products.onlyInFeed}; only in GraphQL: ${summary.products.onlyInGraphql}`);
lines.push(`- field differences by field: ${Object.keys(byField).length === 0 ? 'none' : Object.entries(byField).map(([k, n]) => `${k} ${n}`).join(', ')}`, '');
lines.push('## Feed defects (not adapter differences)', '');
lines.push(`- published facet references: ${defects.total}; outside ProductsView: ${defects.outOfBounds} (${pct(defects.outOfBounds, defects.total)}%); pointing at a product without that value: ${defects.wrongTarget} (${pct(defects.wrongTarget, defects.total)}%)`);
lines.push(`- categories whose published feed has at least one such reference: ${categoriesWithDefects} of ${compared.length}`);
lines.push(`- feeds older than 48 h: ${stale.length} of ${compared.length}${stale.length ? ` (oldest published ${stale.map((r) => r.feedUpdated).sort()[0]})` : ''}`, '');
lines.push(`- products whose Category facet names another valid category than the published one: ${summary.acceptedCategoryChoices} (accepted, see below)`, '');
lines.push('## Not compared on purpose', '');
lines.push('- `SortOrder`, `TotalSold`: the platform has no such fields; the adapter writes ranks from its FEATURED / BEST_SELLING order.');
lines.push('- Image URL: compared by product id and image id, the URL shape differs between REST and GraphQL.');
lines.push('- Empty facets (names without values) are not compared; the generator writes a facet name for every custom field of every category.');
lines.push('- `Category` facet of a product that sits in several categories of the subtree: the published feeds pick one of them inconsistently (the same pair of candidates gives King for one product and Cal King for the next); a pick that is another real category of the product is counted as accepted, not as a difference.', '');

if (withDiffs.length > 0) {
  lines.push('## Categories with differences', '', '| category | common | only feed | only GraphQL | field differences |', '|---|---:|---:|---:|---|');
  for (const r of withDiffs.slice(0, 80)) lines.push(`| ${r.path} | ${r.common} | ${r.onlyFeed} | ${r.onlyGraphql} | ${Object.entries(r.fieldDiffs).map(([k, n]) => `${k} ${n}`).join(', ')} |`);
  lines.push('', '### Examples', '');
  const shown = new Set();
  for (const r of withDiffs) {
    for (const [field, items] of Object.entries(r.examples)) {
      if (shown.has(field)) continue;
      shown.add(field);
      for (const e of items) lines.push(`- ${field} (${r.path}, product ${e.id}): adapter=${JSON.stringify(e.adapter)} feed=${JSON.stringify(e.feed)}`);
    }
  }
  lines.push('');
}
const others = rows.filter((r) => r.status !== 'compared');
if (others.length > 0) {
  lines.push('## Skipped and failed', '', '| category | products | status | reason |', '|---|---:|---|---|');
  for (const r of others) lines.push(`| ${r.path} | ${r.productCount} | ${r.status} | ${r.reason} |`);
  lines.push('');
}

const report = lines.join('\n');
console.log(report);
if (option('--out')) writeFileSync(option('--out'), report);
if (option('--json')) writeFileSync(option('--json'), JSON.stringify({ summary, rows }, null, 1));
