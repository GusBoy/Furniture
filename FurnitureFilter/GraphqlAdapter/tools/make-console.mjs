// dist/console.js       = adapter bundle + tools/live-probe.js   (runs the old live client on adapter data)
// dist/console-check.js = adapter bundle + tools/live-check.js   (read-only check of the new storefront module)
// Each is one file to paste into the DevTools console of a store page.
import { readFileSync, writeFileSync } from 'node:fs';
const root = new URL('..', import.meta.url);
const bundle = readFileSync(new URL('dist/adapter.bundle.js', root), 'utf8');

for (const [out, source] of [['dist/console.js', 'tools/live-probe.js'], ['dist/console-check.js', 'tools/live-check.js']]) {
  const part = readFileSync(new URL(source, root), 'utf8');
  writeFileSync(new URL(out, root), `${bundle}\n${part}`);
  console.log(`${out}: ${Math.round((bundle.length + part.length) / 1024)} KB`);
}
