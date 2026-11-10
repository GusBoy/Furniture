// dist/console.js = dist/adapter.bundle.js + tools/live-probe.js: one file to paste into a store page's console.
import { readFileSync, writeFileSync } from 'node:fs';
const root = new URL('..', import.meta.url);
const bundle = readFileSync(new URL('dist/adapter.bundle.js', root), 'utf8');
const probe = readFileSync(new URL('tools/live-probe.js', root), 'utf8');
writeFileSync(new URL('dist/console.js', root), `${bundle}\n${probe}`);
console.log(`dist/console.js: ${Math.round((bundle.length + probe.length) / 1024)} KB`);
