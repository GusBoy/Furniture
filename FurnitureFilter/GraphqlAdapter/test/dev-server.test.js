import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { startDevServer, decodeCfg, overrideSnippet } from '../tools/dev-server.mjs';

const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'dev-server-test-'));
const feedsDir = path.join(tmp, 'feeds-out');
const srcDir = path.join(tmp, 'src');
const distFile = path.join(tmp, 'dist', 'orange-filters-0.0.0-dev.js');
fs.mkdirSync(path.join(feedsDir, 'feeds', 'b1'), { recursive: true });
fs.mkdirSync(srcDir, { recursive: true });
fs.mkdirSync(path.dirname(distFile), { recursive: true });
fs.writeFileSync(path.join(feedsDir, 'feeds', 'index.json'), JSON.stringify({ build: 'b1' }));
fs.writeFileSync(path.join(feedsDir, 'feeds', 'b1', 'all-products.json'), '{"ProductsView":[]}');
fs.writeFileSync(path.join(tmp, 'secret.txt'), 'must not be served');
fs.writeFileSync(path.join(srcDir, 'main.js'), '// source');

let failBuild = false;
let delayMs = 0;
const build = async () => {
  if (delayMs) await new Promise((r) => setTimeout(r, delayMs));
  if (failBuild) throw new Error('main.js:3 Unexpected token');
  fs.writeFileSync(distFile, 'window.OrangeFiltersVersion = "0.0.0-dev";\nwindow.__clientRan = true;\n');
};

let dev;
before(async () => { dev = await startDevServer({ port: 0, feedsDir, distFile, sourceDirs: [srcDir], build }); });
after(async () => { await dev.close(); fs.rmSync(tmp, { recursive: true, force: true }); });

const touchSource = () => { const t = new Date(Date.now() + 5000); fs.utimesSync(path.join(srcDir, 'main.js'), t, t); };
const cfgOf = (fields) => Buffer.from(JSON.stringify(fields), 'utf8').toString('base64url');

// ---------------------------------------------------------------- feeds and CORS

test('feeds: a file of the folder is served with the CORS headers the store page needs', async () => {
  const response = await fetch(`${dev.url}/feeds/index.json`, { headers: { Origin: 'https://orange5.mybigcommerce.com' } });
  assert.equal(response.status, 200);
  assert.deepEqual(await response.json(), { build: 'b1' });
  assert.equal(response.headers.get('access-control-allow-origin'), '*');
  assert.equal(response.headers.get('access-control-allow-private-network'), 'true');
  assert.equal(response.headers.get('cache-control'), 'no-store');
  assert.equal((await fetch(`${dev.url}/feeds/b1/all-products.json`)).status, 200);
});

test('feeds: a missing file and a path out of the folder are 404', async () => {
  assert.equal((await fetch(`${dev.url}/feeds/b1/none.json`)).status, 404);
  assert.equal((await fetch(`${dev.url}/feeds/..%2F..%2Fsecret.txt`)).status, 404);
  assert.equal((await fetch(`${dev.url}/feeds/%2e%2e/secret.txt`)).status, 404);
  assert.equal((await fetch(`${dev.url}/feeds/b1`)).status, 404, 'a folder is not a file');
});

test('preflight: OPTIONS with Private Network Access is answered 204 with the permission', async () => {
  const response = await fetch(`${dev.url}/feeds/index.json`, {
    method: 'OPTIONS',
    headers: { Origin: 'https://orange5.mybigcommerce.com', 'Access-Control-Request-Method': 'GET', 'Access-Control-Request-Private-Network': 'true' },
  });
  assert.equal(response.status, 204);
  assert.equal(response.headers.get('access-control-allow-private-network'), 'true');
  assert.equal(response.headers.get('access-control-allow-origin'), '*');
});

test('without --feeds the feeds path is 404 and the client still works', async () => {
  const bare = await startDevServer({ port: 0, distFile, sourceDirs: [srcDir], build });
  try {
    assert.equal((await fetch(`${bare.url}/feeds/index.json`)).status, 404);
    assert.equal((await fetch(`${bare.url}/orange-filters.js`)).status, 200);
  } finally { await bare.close(); }
});

// ---------------------------------------------------------------- the client

test('client: built on the first request, with the dev version, and not rebuilt while the sources are older', async () => {
  fs.rmSync(distFile, { force: true });
  const before = dev.builds;
  const response = await fetch(`${dev.url}/orange-filters.js`);
  assert.equal(response.status, 200);
  assert.match(response.headers.get('content-type'), /javascript/);
  assert.match(await response.text(), /window\.OrangeFiltersVersion = "0\.0\.0-dev"/);
  assert.equal(dev.builds, before + 1);
  await fetch(`${dev.url}/orange-filters.js`);
  assert.equal(dev.builds, before + 1, 'second request: the build is fresh');
});

test('client: a source newer than the build starts a rebuild', async () => {
  await fetch(`${dev.url}/orange-filters.js`);
  const before = dev.builds;
  const builtAt = fs.statSync(distFile).mtimeMs;
  touchSource();
  await fetch(`${dev.url}/orange-filters.js`);
  assert.equal(dev.builds, before + 1);
  assert.ok(fs.statSync(distFile).mtimeMs > builtAt, 'the file is written again');
});

test('client: requests that arrive during a build share it', async () => {
  await fetch(`${dev.url}/orange-filters.js`);
  const before = dev.builds;
  touchSource();
  delayMs = 150;
  try {
    const answers = await Promise.all([1, 2, 3].map(() => fetch(`${dev.url}/orange-filters.js`).then((r) => r.text())));
    assert.equal(dev.builds, before + 1, 'one build for three requests');
    for (const text of answers) assert.match(text, /__clientRan/);
  } finally { delayMs = 0; }
});

test('client: a failed build is told to the page console and the previous build is not served', async () => {
  await fetch(`${dev.url}/orange-filters.js`);
  touchSource();
  failBuild = true;
  try {
    const text = await (await fetch(`${dev.url}/orange-filters.js`)).text();
    assert.match(text, /^console\.error\(/);
    assert.match(text, /build failed/);
    assert.match(text, /main\.js:3 Unexpected token/);
    assert.doesNotMatch(text, /__clientRan/);
    const logged = [];
    vm.runInNewContext(text, { console: { error: (m) => logged.push(m) } });
    assert.match(logged[0], /^\[orange-filters dev\] build failed/);
  } finally { failBuild = false; }
  touchSource();
  assert.match(await (await fetch(`${dev.url}/orange-filters.js`)).text(), /__clientRan/, 'the next request builds again');
});

// ---------------------------------------------------------------- ?cfg=

test('cfg: the fields are laid over the page config, the rest of it stays', async () => {
  const text = await (await fetch(`${dev.url}/orange-filters.js?cfg=${cfgOf({ On: false, synonyms: 'couch, sofa' })}`)).text();
  const window = { OrangeFiltersConfig: { On: true, feedsUrl: 'x' } };
  vm.runInNewContext(text, { window });
  assert.equal(window.OrangeFiltersConfig.On, false);
  assert.equal(window.OrangeFiltersConfig.synonyms, 'couch, sofa');
  assert.equal(window.OrangeFiltersConfig.feedsUrl, 'x');
  assert.equal(window.__clientRan, true, 'and the client runs after it');
});

test('cfg: runs before the client, so the client sees the fields', async () => {
  const text = await (await fetch(`${dev.url}/orange-filters.js?cfg=${cfgOf({ On: false })}`)).text();
  assert.ok(text.indexOf('OrangeFiltersConfig') < text.indexOf('__clientRan'));
});

test('cfg: a page without a config tag gets one made of the fields; non-ASCII survives', async () => {
  const text = await (await fetch(`${dev.url}/orange-filters.js?cfg=${cfgOf({ synonyms: 'диван, софа' })}`)).text();
  const window = {};
  vm.runInNewContext(text, { window });
  assert.equal(window.OrangeFiltersConfig.synonyms, 'диван, софа');
});

test('cfg: not a JSON object gives a console error and the client without overrides', async () => {
  for (const bad of ['!!!not-base64!!!', Buffer.from('[1,2]').toString('base64url'), Buffer.from('"text"').toString('base64url'), Buffer.from('{oops').toString('base64url')]) {
    const text = await (await fetch(`${dev.url}/orange-filters.js?cfg=${bad}`)).text();
    const logged = [];
    const window = { OrangeFiltersConfig: { On: true } };
    vm.runInNewContext(text, { window, console: { error: (m) => logged.push(m) } });
    assert.match(logged[0] ?? '', /cfg of the request is not usable/, bad);
    assert.equal(window.OrangeFiltersConfig.On, true, bad);
    assert.equal(window.__clientRan, true, bad);
  }
});

test('cfg helpers: decode and the snippet escape what would break a script', () => {
  assert.equal(decodeCfg(null), null);
  assert.equal(decodeCfg(''), null);
  assert.deepEqual(decodeCfg(cfgOf({ a: 1 })), { a: 1 });
  assert.throws(() => decodeCfg(Buffer.from('7').toString('base64url')));
  const tricky = 'a' + String.fromCharCode(0x2028) + 'b' + String.fromCharCode(0x2029) + 'c';
  const snippet = overrideSnippet({ s: tricky });
  assert.ok(!snippet.includes(String.fromCharCode(0x2028)) && !snippet.includes(String.fromCharCode(0x2029)));
  const out = {};
  vm.runInNewContext(snippet, { window: out });
  assert.equal(out.OrangeFiltersConfig.s, tricky);
});
