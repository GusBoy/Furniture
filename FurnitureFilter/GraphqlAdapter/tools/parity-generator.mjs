// Compares the server generator's files (FurnitureFeed, built from the REST Admin API) with what the adapter builds from Storefront GraphQL
// for the same categories. The adapter is the reference: its rules were compared with the files orange5 publishes (parity-orange5.md).
//
//   node tools/parity-generator.mjs --store https://orange5.mybigcommerce.com --token-file <file> --feeds <folder holding feeds/index.json>
//                                   [--category /living-room] [--out report.md] [--json report.json] [--options]
//
//   --feeds      the generator's output folder: FurnitureService.Checks writes one with FEED_PARITY_OUT=<folder> (see its README), a store's
//                folder downloaded from WebDAV works as well
//   --category   one category (repeatable); default: every category in the index
//   --options    the adapter turns product options into facets (the generator does so only for a store without a name, so off by default)
//
// Products are matched by ID, never by position. The token is read from a file or STOREFRONT_TOKEN and is never printed.
import { readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { createClient } from '../src/client.js';
import { compareCategory, feedDefects } from '../src/parity.js';

const args = process.argv.slice(2);
const flag = (name) => args.includes(name);
const option = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
const options = (name) => args.flatMap((a, i) => (a === name ? [args[i + 1]] : []));

const store = (option('--store') ?? '').replace(/\/$/, '');
const tokenFile = option('--token-file');
const feedsDir = option('--feeds');
if (!store || !feedsDir || !(tokenFile || process.env.STOREFRONT_TOKEN)) {
  console.error('usage: node tools/parity-generator.mjs --store <https://shop> --token-file <file> --feeds <folder> [--category /path] [--out report.md]');
  process.exit(2);
}
const token = process.env.STOREFRONT_TOKEN ?? readFileSync(tokenFile, 'utf8').trim();
const norm = (p) => String(p).toLowerCase().replace(/\/+$/, '');
const only = options('--category').map(norm);

const UA = { 'User-Agent': 'Mozilla/5.0', Origin: store };
const client = createClient({
  endpoint: `${store}/graphql`,
  token,
  fetchImpl: (url, init) => fetch(url, { ...init, headers: { ...init.headers, ...UA } }),
});

const readJson = (file) => JSON.parse(readFileSync(file, 'utf8').replace(/^﻿/, ''));
const index = readJson(path.join(feedsDir, 'feeds', 'index.json'));
const entries = index.categories.filter((c) => only.length === 0 || only.includes(norm(c.path)));
const started = Date.now();
const tree = await client.loadCategoryTree();
console.error(`${entries.length} generator files, ${tree.length} categories in the store, build ${index.build}`);

const rows = [];
for (const [i, entry] of entries.entries()) {
  const row = { path: entry.path, generatorProducts: entry.products };
  try {
    const category = tree.find((c) => norm(c.path) === norm(entry.path));
    if (!category) {
      Object.assign(row, { status: 'no-category', reason: 'the store has no category with this address' });
    } else {
      const generator = readJson(path.join(feedsDir, 'feeds', index.build, entry.file)).feed;
      const loaded = await client.loadCategory({ ...category, path: entry.path }, { includeOptions: flag('--options') }, { maxProducts: 5000, ranks: false, parallel: true });
      if (loaded.tooLarge) {
        Object.assign(row, { status: 'skipped', reason: `over the size limit (${loaded.productCount})` });
      } else {
        const valid = new Map(loaded.nodes.map((n) => [n.entityId, new Set((n.categories?.edges ?? []).map((e) => e.node?.name))]));
        const result = compareCategory(loaded.feed, generator, valid);
        Object.assign(row, {
          status: 'compared',
          adapterProducts: loaded.feed.ProductsView.length,
          common: result.common,
          onlyGenerator: result.onlyFeed.length,
          onlyAdapter: result.onlyGraphql.length,
          onlyGeneratorIds: result.onlyFeed,
          onlyAdapterIds: result.onlyGraphql,
          acceptedCategory: result.acceptedCategory.length,
          acceptedExamples: result.acceptedCategory.slice(0, 5),
          fieldDiffs: Object.fromEntries([...result.diffs].map(([k, v]) => [k, v.length])),
          examples: Object.fromEntries([...result.diffs].map(([k, v]) => [k, v.slice(0, 3)])),
          generatorDefects: feedDefects(generator),
          adapterDefects: feedDefects(loaded.feed),
        });
      }
    }
  } catch (error) {
    Object.assign(row, { status: 'error', reason: error.message });
  }
  rows.push(row);
  console.error(`[${i + 1}/${entries.length}] ${entry.path}: ${row.status}`);
}

const compared = rows.filter((r) => r.status === 'compared');
const withDiffs = compared.filter((r) => Object.keys(r.fieldDiffs).length > 0 || r.onlyGenerator > 0 || r.onlyAdapter > 0 || r.acceptedCategory > 0);
const sum = (key) => compared.reduce((s, r) => s + r[key], 0);
const byField = {};
for (const r of compared) for (const [k, n] of Object.entries(r.fieldDiffs)) byField[k] = (byField[k] ?? 0) + n;
const defects = compared.reduce((s, r) => ({
  total: s.total + r.generatorDefects.total,
  outOfBounds: s.outOfBounds + r.generatorDefects.outOfBounds,
  wrongTarget: s.wrongTarget + r.generatorDefects.wrongTarget,
}), { total: 0, outOfBounds: 0, wrongTarget: 0 });

const summary = {
  store, date: new Date().toISOString(), seconds: Math.round((Date.now() - started) / 1000), build: index.build,
  files: rows.length, compared: compared.length, errors: rows.filter((r) => r.status === 'error').length,
  withDifferences: withDiffs.length, fieldDifferencesByField: byField,
  products: { common: sum('common'), onlyGenerator: sum('onlyGenerator'), onlyAdapter: sum('onlyAdapter') },
  acceptedCategoryChoices: sum('acceptedCategory'), generatorFacetDefects: defects,
};

const lines = [];
lines.push(`# Parity report: generator and adapter, ${store}`, '');
lines.push(`Generated ${summary.date} in ${summary.seconds} s. Generator build \`${index.build}\` (REST Admin API, files of FurnitureFeed); reference: the adapter on Storefront GraphQL. Products are matched by ID.`, '');
lines.push('## Summary', '');
lines.push(`- generator files: ${summary.files}; compared: ${summary.compared}; errors or not found: ${summary.files - summary.compared}`);
lines.push(`- categories with a difference (a field, a facet value, or a product on one side only): **${summary.withDifferences}** of ${summary.compared}`);
lines.push(`- products in both: ${summary.products.common}; only in the generator: ${summary.products.onlyGenerator}; only in the adapter: ${summary.products.onlyAdapter}`);
lines.push(`- field differences by field: ${Object.keys(byField).length === 0 ? 'none' : Object.entries(byField).map(([k, n]) => `${k} ${n}`).join(', ')}`);
lines.push(`- generator facet references: ${defects.total}; outside ProductsView: ${defects.outOfBounds}; pointing at a product without that value: ${defects.wrongTarget}`);
lines.push(`- products whose Category facet names another valid category than the adapter's (accepted, the adapter's own rule is only one of the valid picks): ${summary.acceptedCategoryChoices}`, '');
lines.push('## Not compared on purpose', '');
lines.push('- `SortOrder`, `TotalSold`: the generator writes the platform\'s `sort_order` and `total_sold`; the adapter writes ranks from its FEATURED / BEST_SELLING order.');
lines.push('- Image URL: compared by product id and image id, the URL shape differs between REST and GraphQL.');
lines.push('- Empty facets (names without values) are not compared.', '');
lines.push('## Per category', '', '| category | generator | adapter | common | only generator | only adapter | field differences | status |', '|---|---:|---:|---:|---:|---:|---|---|');
for (const r of rows) {
  lines.push(`| ${r.path} | ${r.generatorProducts} | ${r.adapterProducts ?? ''} | ${r.common ?? ''} | ${r.onlyGenerator ?? ''} | ${r.onlyAdapter ?? ''} | ${r.fieldDiffs ? (Object.entries(r.fieldDiffs).map(([k, n]) => `${k} ${n}`).join(', ') || 'none') : ''} | ${r.status}${r.reason ? `: ${r.reason}` : ''} |`);
}
lines.push('');
if (withDiffs.length > 0) {
  lines.push('## Examples', '');
  const shown = new Set();
  for (const r of withDiffs) {
    for (const [field, items] of Object.entries(r.examples)) {
      if (shown.has(field)) continue;
      shown.add(field);
      for (const e of items) lines.push(`- ${field} (${r.path}, product ${e.id}): adapter=${JSON.stringify(e.adapter)} generator=${JSON.stringify(e.feed)}`);
    }
    for (const e of r.acceptedExamples ?? []) lines.push(`- Category facet, another valid category (${r.path}, product ${e.id}): adapter=${e.adapter} generator=${e.feed}`);
    if (r.onlyGenerator > 0) lines.push(`- only in the generator (${r.path}): ${r.onlyGeneratorIds.slice(0, 10).join(', ')}`);
    if (r.onlyAdapter > 0) lines.push(`- only in the adapter (${r.path}): ${r.onlyAdapterIds.slice(0, 10).join(', ')}`);
  }
  lines.push('');
}

const report = lines.join('\n');
console.log(report);
if (option('--out')) writeFileSync(option('--out'), report);
if (option('--json')) writeFileSync(option('--json'), JSON.stringify({ summary, rows }, null, 1));
