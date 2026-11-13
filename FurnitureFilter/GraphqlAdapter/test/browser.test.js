// Runs loadForPage in a real browser (headless Chrome or Edge) against the local stub store, with the page tags
// rendered from the stub's Script Manager the way a storefront does. Skipped when no browser is installed or the
// bundle is older than the sources (run `npm run bundle`).
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import net from 'node:net';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { startMockStore } from '../tools/mock-store/server.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const bundle = path.join(root, 'dist', 'adapter.bundle.js');
const BROWSERS = [
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser',
];
const browser = BROWSERS.find((p) => fs.existsSync(p));
const newestSource = Math.max(...fs.readdirSync(path.join(root, 'src')).map((f) => fs.statSync(path.join(root, 'src', f)).mtimeMs));
const bundleFresh = fs.existsSync(bundle) && fs.statSync(bundle).mtimeMs >= newestSource;
const skip = !browser ? 'no Chrome or Edge found' : !bundleFresh ? 'dist/adapter.bundle.js is missing or older than src (npm run bundle)' : false;

let mock;
let profile;
let chrome;
let debugPort;

const freePort = () => new Promise((resolve, reject) => {
  const server = net.createServer();
  server.listen(0, '127.0.0.1', () => { const { port } = server.address(); server.close(() => resolve(port)); });
  server.on('error', reject);
});
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

/** One browser for the whole file: every page load shares its IndexedDB, like a shopper moving between pages. */
before(async () => {
  if (skip) return;
  mock = await startMockStore();
  profile = fs.mkdtempSync(path.join(os.tmpdir(), 'orange-filters-browser-'));
  debugPort = await freePort();
  chrome = spawn(browser, [
    '--headless=new', '--disable-gpu', '--no-sandbox', '--no-first-run', '--disable-extensions', '--disable-sync',
    '--disable-background-networking', '--no-proxy-server', `--user-data-dir=${profile}`,
    `--remote-debugging-port=${debugPort}`, '--remote-allow-origins=*', 'about:blank',
  ], { stdio: 'ignore' });
  for (let i = 0; i < 100; i++) {
    try { await (await fetch(`http://127.0.0.1:${debugPort}/json/version`)).json(); return; } catch { await sleep(100); }
  }
  throw new Error('the browser did not start');
});

after(async () => {
  if (chrome) {
    try { await cdpClose(); } catch { /* killed below */ }
    chrome.kill();
  }
  if (mock) await mock.close();
  if (profile) {
    await sleep(300);
    try { fs.rmSync(profile, { recursive: true, force: true }); } catch { /* the OS may still hold a file; the temp folder is disposable */ }
  }
});

async function cdpClose() {
  const version = await (await fetch(`http://127.0.0.1:${debugPort}/json/version`)).json();
  const socket = new WebSocket(version.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
  socket.send(JSON.stringify({ id: 1, method: 'Browser.close' }));
  await sleep(500);
}

async function management(hash, method, rest, body) {
  const response = await fetch(`${mock.url}/stores/${hash}/${rest}`, {
    method, headers: { 'X-Auth-Token': 'test-access-token', 'content-type': 'application/json' }, body: body ? JSON.stringify(body) : undefined,
  });
  return response.status;
}

/** What the app publishes: the inline config tag and the script tag. */
async function publishTags(hash, config) {
  await management(hash, 'POST', 'v3/content/scripts', {
    name: 'OrangeFilterConfig', kind: 'script_tag', location: 'head', visibility: 'storefront', consent_category: 'essential',
    html: `<script>window.OrangeFiltersConfig=${JSON.stringify(config)};</script>`,
  });
  await management(hash, 'POST', 'v3/content/scripts', {
    name: 'OrangeFilter', kind: 'src', location: 'footer', visibility: 'storefront', consent_category: 'essential', src: '/orange-filters-1.0.0.js',
  });
}

/** Opens the page in a new tab, waits until the driver script marks it done, returns the driver's JSON result. */
async function openPage(pathAndQuery, {
  script = null,
  doneExpression = "Boolean(document.body && document.body.dataset.done === '1')",
  resultExpression = "document.getElementById('result').textContent",
} = {}) {
  const target = await (await fetch(`http://127.0.0.1:${debugPort}/json/new?${encodeURIComponent(`${mock.url}${pathAndQuery}`)}`, { method: 'PUT' })).json();
  const socket = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = () => reject(new Error('devtools socket failed')); });

  let nextId = 0;
  const pending = new Map();
  socket.onmessage = (event) => {
    const message = JSON.parse(event.data);
    if (message.id && pending.has(message.id)) { pending.get(message.id)(message); pending.delete(message.id); }
  };
  const evaluate = (expression) => new Promise((resolve) => {
    const id = ++nextId;
    pending.set(id, resolve);
    socket.send(JSON.stringify({ id, method: 'Runtime.evaluate', params: { expression, returnByValue: true } }));
  });

  try {
    if (script) {
      for (let i = 0; i < 300; i++) {
        const ready = await evaluate("document.readyState === 'complete' && location.href !== 'about:blank'");
        if (ready.result?.result?.value === true) break;
        await sleep(100);
      }
      await evaluate(script); // like pasting it into the DevTools console
    }
    for (let i = 0; i < 300; i++) {
      const done = await evaluate(doneExpression);
      if (done.result?.result?.value === true) {
        const text = await evaluate(resultExpression);
        return JSON.parse(text.result.result.value);
      }
      await sleep(100);
    }
    const state = await evaluate('document.documentElement.outerHTML.slice(0, 500)');
    assert.fail(`the page never finished:
${state.result?.result?.value}`);
  } finally {
    socket.close();
    await fetch(`http://127.0.0.1:${debugPort}/json/close/${target.id}`).catch(() => {});
  }
}

const goodConfig = { On: true, hiddenFacets: [], ranges: ['Price'], sorting: 'featured', token: 'test-token', tokenExpires: 4102444800, channelId: 1, version: '1.0.0' };

test('browser: a category builds from the tags\' config, and the return visit needs no GraphQL request', { skip }, async () => {
  await publishTags('abc', goodConfig);

  const first = await openPage('/bedroom/beds/?driver=1&store=abc');
  assert.equal(first.kind, 'category');
  assert.equal(first.fromCache, false);
  assert.equal(first.category, 'Beds');
  assert.equal(first.products, 34);
  assert.equal(first.config.token, 'test-token', 'the config came from the Script Manager tag in the page');
  assert.ok(first.graphqlRequests >= 3, `route, total and products: saw ${first.graphqlRequests}`);
  assert.ok(first.facets.includes('Size') && first.facets.includes('Color'), first.facets.join(','));

  const again = await openPage('/bedroom/beds/?driver=1&store=abc');
  assert.equal(again.kind, 'category');
  assert.equal(again.fromCache, true, 'served from IndexedDB');
  assert.equal(again.graphqlRequests, 0, 'no request to the platform on the return visit');
  assert.equal(again.products, 34);
});

test('browser: the address without the trailing slash finds the same category and shares the cache', { skip }, async () => {
  const result = await openPage('/bedroom/beds?driver=1&store=abc');
  assert.equal(result.kind, 'category');
  assert.equal(result.fromCache, true);
  assert.equal(result.graphqlRequests, 0);
});

test('browser: a big category loads completely in parallel ranges', { skip }, async () => {
  const result = await openPage('/living-room/?driver=1&store=abc');
  assert.equal(result.kind, 'category');
  assert.equal(result.products, 829);
  assert.ok(result.graphqlRequests > 3, `parallel ranges: ${result.graphqlRequests} requests`);
});

test('browser: a page that is not a category is left alone', { skip }, async () => {
  const result = await openPage('/about-us/?driver=1&store=abc');
  assert.deepEqual([result.kind, result.reason], ['skip', 'not-category']);
  assert.deepEqual(result.reports, []);
});

test('browser: search builds the filters from platform search', { skip }, async () => {
  const result = await openPage('/search.php?driver=1&store=abc&q=sofa');
  assert.equal(result.kind, 'search');
  assert.equal(result.products, 400);
  assert.ok(result.facets.includes('Category'));
});

test('browser: an expired token leaves the page alone and reports the error', { skip }, async () => {
  await publishTags('expired', { ...goodConfig, token: 'expired-token' });
  const result = await openPage('/bedroom/dressers/?driver=1&store=expired');
  assert.equal(result.kind, 'error');
  assert.match(result.error, /Unauthorized/);
  assert.ok(result.reports.some((r) => r.stage === 'load'));
  assert.equal(result.products, null);
});

test('browser: a token that is close to expiring is reported but filters still work', { skip }, async () => {
  const soon = Math.floor(Date.now() / 1000) + 10 * 86400;
  await publishTags('soon', { ...goodConfig, tokenExpires: soon });
  const result = await openPage('/bedroom/dressers/?driver=1&store=soon');
  assert.equal(result.kind, 'category');
  assert.equal(result.products, 60);
  assert.ok(result.reports.some((r) => r.stage === 'token' && r.level === 'warning'));
});

// The file a person pastes into the console of a real store page: it must work on a page it has never seen, and it
// must not change anything (read-only: only GraphQL queries, no store writes).
test('browser: the live-check console file runs on a store page and reports PASS for everything it can verify', { skip }, async () => {
  // a prompt would block a headless page forever: make it answer nothing, so a missing token fails the test instead
  const checkScript = `window.prompt = () => null;
${fs.readFileSync(bundle, 'utf8')}\n${fs.readFileSync(path.join(root, 'tools', 'live-check.js'), 'utf8')}`;
  const writesBefore = mock.counters.management;

  const summary = await openPage('/bedroom/dressers/?store=abc', {
    script: checkScript,
    doneExpression: 'Boolean(window.OrangeFiltersLiveCheck && window.OrangeFiltersLiveCheck.done)',
    resultExpression: 'JSON.stringify(window.OrangeFiltersLiveCheck)',
  });

  const byStatus = (status) => summary.checks.filter((c) => c.status === status).map((c) => c.text);
  assert.deepEqual(byStatus('FAIL'), [], `failed checks: ${byStatus('FAIL').join(' | ')}`);
  assert.equal(summary.failed, 0);
  assert.ok(byStatus('PASS').some((t) => /route returns the category name: "Dressers"/.test(t)));
  assert.ok(byStatus('PASS').some((t) => /cold build: 60 products/.test(t)));
  assert.ok(byStatus('PASS').some((t) => /return visit: fromCache=true, 0 requests/.test(t)));
  assert.ok(byStatus('PASS').some((t) => /search "bed": 34 products/.test(t)));
  assert.equal(summary.cold.products, 60);
  assert.equal(JSON.stringify(summary).includes('test-token'), false, 'the token is never part of the report');
  assert.equal(mock.counters.management, writesBefore, 'nothing was sent to the management API (no writes to the store)');
});
