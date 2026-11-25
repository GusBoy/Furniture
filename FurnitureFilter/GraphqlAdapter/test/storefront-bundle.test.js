// The storefront client bundle reads files only: no GraphQL request, no token. Bundles Scripts/storefront/src/main.js with esbuild
// (the same call as tools/build-storefront.mjs) and looks at the result. Skipped when esbuild cannot be run (no network for npx).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const entry = path.resolve(root, '../Scripts/storefront/src/main.js');

let bundle = null;
let skip = false;
const dir = mkdtempSync(path.join(tmpdir(), 'storefront-bundle-'));
try {
  const out = path.join(dir, 'client.js');
  execFileSync('npx', ['--yes', 'esbuild@0.25.0', entry, '--bundle', '--format=iife', '--target=es2020', `--outfile=${out}`, '--log-level=error'],
    { stdio: 'pipe', shell: process.platform === 'win32' });
  bundle = readFileSync(out, 'utf8');
} catch (error) {
  skip = `esbuild is not available: ${String(error.message).split('\n')[0]}`;
} finally {
  rmSync(dir, { recursive: true, force: true });
}

test('bundle: the client has no GraphQL code and no token', { skip }, () => {
  assert.ok(bundle.length > 10_000, 'the client is in the bundle');
  assert.equal(/\/graphql/i.test(bundle), false, 'no /graphql address');
  assert.equal(/graphql/i.test(bundle), false, 'no GraphQL query or client');
  assert.equal(/bearer|authorization/i.test(bundle), false, 'no token is sent');
  assert.equal(/storefront.?token|tokenExpires/i.test(bundle), false, 'the config has no token');
});

test('bundle: what it does read are the published files', { skip }, () => {
  assert.ok(bundle.includes('index.json') && bundle.includes('all-products.json'), 'index and all-products files');
  assert.ok(bundle.includes('suggest.json.gz') && bundle.includes('DecompressionStream'), 'the suggestions\' light file, unpacked in the browser');
  assert.ok(bundle.includes('feedsUrl'), 'the folder comes from the page config');
});
