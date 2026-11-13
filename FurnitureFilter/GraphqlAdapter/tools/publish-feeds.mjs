// Builds the feed of every category of a store and uploads the files to its WebDAV, so a shopper's first visit to a
// category is one file request instead of a build from GraphQL (see src/feedfile.js for how the page uses them).
//
//   node tools/publish-feeds.mjs --origin https://shop.example.com [--folder content/OrangeFilters/feeds]
//                                [--only /bedroom/king/,/living-room/] [--dry-run] [--concurrency 2]
//
// Secrets come from the environment, never from arguments:
//   STOREFRONT_TOKEN   a Storefront API token allowed for the store's origin (read only)
//   DAV_USER, DAV_PASSWORD   the store's WebDAV login (not needed with --dry-run)
//
// --dry-run writes the files to dist/feeds/ and uploads nothing. Uploading uses curl (digest login, which BigCommerce
// WebDAV requires); the password goes to curl through stdin, not through the command line.
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createClient, feedFileName, feedSettings, wrapFeedFile, DEFAULT_MAX_CATEGORY_PRODUCTS } from '../src/index.js';

const args = process.argv.slice(2);
const option = (name, fallback) => { const i = args.indexOf(`--${name}`); return i >= 0 ? args[i + 1] : fallback; };
const flag = (name) => args.includes(`--${name}`);

const origin = (option('origin') ?? '').replace(/\/+$/, '');
const folder = option('folder', 'content/OrangeFilters/feeds').replace(/^\/+|\/+$/g, '');
const only = option('only') ? option('only').split(',').map((p) => p.trim().toLowerCase().replace(/\/+$/, '')) : null;
const concurrency = Number(option('concurrency', 2));
const dryRun = flag('dry-run');
const token = process.env.STOREFRONT_TOKEN;
if (!/^https:\/\//.test(origin) || !token) {
  console.error('usage: STOREFRONT_TOKEN=... node tools/publish-feeds.mjs --origin https://store.example [--folder ...] [--only /a/,/b/] [--dry-run]');
  process.exit(1);
}
if (!dryRun && (!process.env.DAV_USER || !process.env.DAV_PASSWORD)) {
  console.error('DAV_USER and DAV_PASSWORD are needed for an upload (or use --dry-run)');
  process.exit(1);
}

// Node may not send Origin or a browser-like agent by itself; the platform checks the Storefront token against both.
const fetchImpl = (url, init) => fetch(origin + url, { ...init, headers: { ...init.headers, Origin: origin, 'User-Agent': 'Mozilla/5.0 (orange-filters feed publisher)' } });
const client = createClient({ endpoint: '/graphql', token, fetchImpl });
const { settings, signature } = feedSettings();

const started = Date.now();
const all = (await client.loadCategoryTree()).filter((c) => c.productCount > 0);
// a category without an address cannot be a page, so it has no filters to publish
const tree = all.filter((c) => feedFileName(c.path));
if (tree.length < all.length) console.log(`${all.length - tree.length} categories have no page address and are skipped`);
const todo = tree
  .filter((c) => !only || only.includes(c.path.toLowerCase().replace(/\/+$/, '')))
  .sort((a, b) => b.productCount - a.productCount);
console.log(`${tree.length} categories with products, ${todo.length} to publish${dryRun ? ' (dry run)' : ''}`);

const outDir = dryRun ? path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../dist/feeds') : mkdtempSync(path.join(tmpdir(), 'orange-feeds-'));
mkdirSync(outDir, { recursive: true });

const built = [];
const failed = [];
const queue = [...todo];
await Promise.all(Array.from({ length: Math.max(1, concurrency) }, async () => {
  while (queue.length > 0) {
    const node = queue.shift();
    try {
      const category = { id: node.id, name: node.name, path: `${node.path.replace(/\/+$/, '').toLowerCase()}/`, productCount: node.productCount };
      const loaded = await client.loadCategory(category, settings, { maxProducts: DEFAULT_MAX_CATEGORY_PRODUCTS, parallel: true, ranks: 'featured' });
      if (loaded.tooLarge) { failed.push(`${node.path}: too large (${loaded.productCount})`); continue; }
      const name = feedFileName(node.path);
      writeFileSync(path.join(outDir, name), JSON.stringify(wrapFeedFile({ feed: loaded.feed, category, signature })));
      built.push({ name, path: category.path, products: loaded.feed.ProductsView.length });
    } catch (error) {
      failed.push(`${node.path}: ${error.message}`);
    }
  }
}));
writeFileSync(path.join(outDir, 'index.json'), JSON.stringify({ generatedAt: Date.now(), signature, categories: built.map((b) => ({ file: b.name, path: b.path, products: b.products })) }));
console.log(`built ${built.length} files in ${Math.round((Date.now() - started) / 1000)} s, ${failed.length} failed`);
for (const f of failed) console.log('  FAILED', f);

if (dryRun) { console.log(`files are in ${outDir}`); process.exit(failed.length ? 2 : 0); }

// ---- upload
const davBase = `${origin}/dav/${folder}`;
const curl = (extra, url) => spawnSync('curl', ['-s', '-m', '120', '--digest', '-K', '-', '-o', process.platform === 'win32' ? 'NUL' : '/dev/null', '-w', '%{http_code}', ...extra, url],
  { input: `user = "${process.env.DAV_USER}:${process.env.DAV_PASSWORD}"\n`, encoding: 'utf8' }).stdout.trim();

// the folder, one level at a time: what is there is left alone, what is missing is created
const parts = folder.split('/');
for (let i = 1; i <= parts.length; i++) {
  const url = `${origin}/dav/${parts.slice(0, i).join('/')}/`;
  if (curl(['-X', 'PROPFIND', '-H', 'Depth: 0'], url) === '207') continue;
  const code = curl(['-X', 'MKCOL'], url);
  if (code !== '201') { console.error(`cannot create the folder ${parts.slice(0, i).join('/')}: HTTP ${code}`); process.exit(1); }
}

let uploaded = 0;
const uploadFailed = [];
for (const file of [...built.map((b) => b.name), 'index.json']) {
  const code = curl(['-T', path.join(outDir, file)], `${davBase}/${file}`);
  if (code === '201' || code === '204') uploaded++; else uploadFailed.push(`${file}: HTTP ${code}`);
}
rmSync(outDir, { recursive: true, force: true });
console.log(`uploaded ${uploaded} of ${built.length + 1} files to ${davBase}/`);
for (const f of uploadFailed) console.log('  UPLOAD FAILED', f);
process.exit(failed.length || uploadFailed.length ? 2 : 0);
