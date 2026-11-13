// Builds the one file a store loads: dist/orange-filters-<version>.js = the storefront client
// (Scripts/storefront/src: it reads the files the server generator publishes, no GraphQL and no token) bundled by esbuild.
//
//   npm run storefront                 version from package.json
//   npm run storefront -- 1.2.0        explicit version
//
// Prints the file name, version and size, and fails when the result does not parse as JavaScript.
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';

const root = new URL('..', import.meta.url);
const version = (process.argv[2] ?? JSON.parse(readFileSync(new URL('package.json', root), 'utf8')).version).trim();
if (!/^\d+\.\d+\.\d+([-.][\w.]+)?$/.test(version)) {
  console.error(`not a version: ${version}`);
  process.exit(1);
}

// the client bundles MiniSearch (src/minisearch.js): `npm ci` first
const miniSearchPackage = new URL('node_modules/minisearch/package.json', root);
let miniSearchVersion;
try {
  miniSearchVersion = JSON.parse(readFileSync(miniSearchPackage, 'utf8')).version;
} catch {
  console.error('node_modules/minisearch is missing: run `npm ci` in FurnitureFilter/GraphqlAdapter first');
  process.exit(1);
}

const esbuild = (args) => execFileSync('npx', ['--yes', 'esbuild@0.25.0', ...args, '--log-level=warning'],
  { stdio: 'inherit', shell: process.platform === 'win32', cwd: fileURLToPath(root) });

// MiniSearch goes in minified (18 KB instead of 66 KB with its doc comments); the client's own code stays readable
const miniSearchMin = 'dist/minisearch.min.mjs';
esbuild(['node_modules/minisearch/dist/es/index.js', '--bundle', '--minify', '--format=esm', '--target=es2020', `--outfile=${miniSearchMin}`]);

const entry = fileURLToPath(new URL('../Scripts/storefront/src/main.js', root));
const clientBundle = fileURLToPath(new URL('dist/client.bundle.js', root));
esbuild([entry, '--bundle', '--format=iife', '--target=es2020', `--alias:minisearch=./${miniSearchMin}`, `--outfile=${clientBundle}`]);

const output = [
  `/*! orange-filters ${version} | built ${new Date().toISOString()} | storefront client, data from published files */`,
  `/*! includes MiniSearch ${miniSearchVersion} | (c) Luca Ongaro | MIT License | https://github.com/lucaong/minisearch */`,
  `window.OrangeFiltersVersion = ${JSON.stringify(version)};`,
  readFileSync(clientBundle, 'utf8'),
].join('\n');

try {
  new vm.Script(output, { filename: `orange-filters-${version}.js` });
} catch (error) {
  console.error(`the built file does not parse: ${error.message}`);
  process.exit(1);
}

const out = `dist/orange-filters-${version}.js`;
writeFileSync(new URL(out, root), output);
console.log(`${out}: version ${version}, ${Math.round(Buffer.byteLength(output) / 1024)} KB, syntax ok`);
