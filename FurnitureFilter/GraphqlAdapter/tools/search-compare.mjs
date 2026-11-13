// Compares the old search of the search page (the phrase as a whole is part of the name, category address, brand or SKU) with the new
// one (Scripts/storefront/src/search) on a real file of all products, and times the index on it.
//
//   node tools/search-compare.mjs <all-products.json> <queries.txt> [--synonyms <groups.json>] [--out report.md]
//
// <all-products.json> is a published `feeds/<build>/all-products.json` ({ products }) or a bare array of products. <queries.txt> has one
// query per line, `#` starts a comment. For every query: how many products each search finds, whether the new one fell back to
// partial matches, its first five names, and the products only the old search finds, with the reason (the phrase sits inside a word).
import { readFileSync, writeFileSync } from 'node:fs';
import { searchProducts } from '../../Scripts/storefront/src/feeds.js';
import { buildSearchIndex } from '../../Scripts/storefront/src/search/index.js';
import { buildQuery, queryWords, searchCatalog, synonymMap } from '../../Scripts/storefront/src/search/query.js';
import { SEARCH_BOOST, synonymsFromConfig } from '../../Scripts/storefront/src/config.js';

const args = process.argv.slice(2);
const option = (name) => { const i = args.indexOf(name); if (i < 0) return null; const [, value] = args.splice(i, 2); return value; };
const out = option('--out');
const synonymsFile = option('--synonyms');
const [productsFile, queriesFile] = args;
if (!productsFile || !queriesFile) {
  console.error('usage: node tools/search-compare.mjs <all-products.json> <queries.txt> [--synonyms <groups.json>] [--out report.md]');
  process.exit(1);
}

const body = JSON.parse(readFileSync(productsFile, 'utf8'));
const products = Array.isArray(body) ? body : body.products;
const queries = readFileSync(queriesFile, 'utf8').split(/\r?\n/).map((l) => l.replace(/#.*/, '').trim()).filter(Boolean);
const synonyms = synonymsFile ? synonymsFromConfig(JSON.parse(readFileSync(synonymsFile, 'utf8'))) : [];

const started = performance.now();
const index = buildSearchIndex(products);
const buildMs = performance.now() - started;

const fields = (p) => ({ name: p.Name, category: p.CategoryUrl, brand: p.BrandName, sku: p.Sku });
/** Why the old search found a product: the field and whether the phrase starts a word there. */
function oldReason(product, phrase) {
  const q = phrase.toLowerCase();
  for (const [field, value] of Object.entries(fields(product))) {
    const v = String(value ?? '').toLowerCase();
    const at = v.indexOf(q);
    if (at < 0) continue;
    const startsWord = at === 0 || !/[\p{L}\p{N}]/u.test(v[at - 1]);
    return `${field} "${value}"${startsWord ? '' : ' (inside a word)'}`;
  }
  return 'not explained';
}

const lines = [];
const say = (line = '') => lines.push(line);
say(`# Search: old against new on ${products.length} products`);
say();
say(`File: \`${productsFile.replace(/\\/g, '/').split('/').slice(-2).join('/')}\`. Index built in ${buildMs.toFixed(0)} ms (${index.documentCount} documents).${synonyms.length ? ` Synonyms: ${JSON.stringify(synonyms)}.` : ''}`);
say();
say('| Query | Old | New | Partial | New: first 5 | Only old | Only new |');
say('|---|---:|---:|:-:|---|---:|---:|');

const details = [];
const extras = [];
let queryMs = 0;
for (const phrase of queries) {
  const old = searchProducts(products, phrase);
  const t = performance.now();
  const found = searchCatalog(index, products, phrase, { synonyms });
  queryMs = Math.max(queryMs, performance.now() - t);
  const newIds = new Set(found.products.map((p) => p.ID));
  const onlyOld = old.filter((p) => !newIds.has(p.ID));
  const oldIds = new Set(old.map((p) => p.ID));
  const onlyNew = found.products.filter((p) => !oldIds.has(p.ID));
  if (onlyNew.length && !found.partial) extras.push({ phrase, list: onlyNew });
  const first = found.products.slice(0, 5).map((p) => p.Name.replace(/\|/g, '/')).join('; ');
  say(`| \`${phrase}\` | ${old.length} | ${found.products.length} | ${found.partial ? 'yes' : ''} | ${first} | ${onlyOld.length} | ${onlyNew.length} |`);
  if (onlyOld.length) {
    const reasons = new Map();
    for (const p of onlyOld) {
      const r = oldReason(p, phrase).replace(/"[^"]*"/, (m) => (m.length > 60 ? `${m.slice(0, 57)}..."` : m));
      const key = r.includes('inside a word') ? 'inside a word' : r;
      if (!reasons.has(key)) reasons.set(key, []);
      reasons.get(key).push(r);
    }
    details.push({ phrase, reasons });
  }
}

say();
say(`Slowest query: ${queryMs.toFixed(1)} ms.`);
if (details.length) {
  say();
  say('## Found only by the old search');
  for (const { phrase, reasons } of details) {
    say();
    say(`\`${phrase}\`:`);
    for (const [key, list] of reasons) say(`- ${key}: ${list.length}${key === 'inside a word' ? ` (e.g. ${list.slice(0, 3).join('; ')})` : ''}`);
  }
}

if (extras.length) {
  say();
  say('## Found only by the new search (not partial): why');
  say();
  say('The matched word of the product, as MiniSearch reports it, and up to three names.');
  for (const { phrase, list } of extras) {
    // the same query tree the search runs, so the reported words are the ones that made the product match
    const hits = index.search(buildQuery(queryWords(phrase), synonymMap(synonyms), 'AND'), { boost: SEARCH_BOOST });
    const termsOf = new Map(hits.map((h) => [h.id, Object.entries(h.match).map(([t, f]) => `${t} (${f.join('/')})`).join(', ')]));
    const byTerm = new Map();
    for (const p of list) {
      const key = termsOf.get(p.ID) || 'via SKU or synonym';
      if (!byTerm.has(key)) byTerm.set(key, []);
      byTerm.get(key).push(p.Name);
    }
    say();
    say(`\`${phrase}\` (+${list.length}):`);
    for (const [key, names] of [...byTerm].sort((a, b) => b[1].length - a[1].length).slice(0, 6)) {
      say(`- ${key}: ${names.length} (e.g. ${names.slice(0, 3).join('; ')})`);
    }
  }
}

const report = lines.join('\n') + '\n';
if (out) { writeFileSync(out, report); console.log(`written ${out}`); } else process.stdout.write(report);
