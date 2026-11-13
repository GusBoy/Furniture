// MiniSearch for the storefront client (Scripts/storefront/src/search). The client lives outside this package, so neither Node nor
// esbuild would find `node_modules/minisearch` from there; it imports this file instead, as it does with cache.js and feedfile.js.
// MiniSearch is MIT-licensed (https://github.com/lucaong/minisearch), version pinned in package.json.
export { default } from 'minisearch';
