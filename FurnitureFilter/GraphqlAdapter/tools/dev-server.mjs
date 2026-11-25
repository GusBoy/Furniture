// Dev server for the "Orange Filters Dev" Chrome extension (FurnitureFilter/DevExtension).
// The extension redirects a live store's requests here, so the store runs the client built from the working tree:
//
//   GET /orange-filters.js[?cfg=<base64url JSON>]  the client (build-storefront.mjs, version 0.0.0-dev), rebuilt when a source file is newer
//                                                  than the last build; cfg = fields laid over window.OrangeFiltersConfig before the client starts
//   GET /feeds/<path>                              files of <--feeds>/feeds/<path> (the layout of browser-check-feeds.mjs --feeds)
//
//   npm run dev -- [--port 5173] [--feeds <folder holding feeds/index.json>]
//
// Every answer allows any origin (the page is the store's), passes the Private Network Access preflight and is never cached.
import { execFile } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = fileURLToPath(new URL('..', import.meta.url)); // FurnitureFilter/GraphqlAdapter
export const DEV_VERSION = '0.0.0-dev';

const CORS = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Private-Network': 'true',
  'Access-Control-Allow-Headers': '*',
  'Access-Control-Allow-Methods': 'GET, HEAD, OPTIONS',
  'Access-Control-Max-Age': '600',
  'Cache-Control': 'no-store',
};

/** Newest modification time of the files under the given folders (0 when none). */
export function newestMtime(dirs) {
  let newest = 0;
  const walk = (dir) => {
    let entries;
    try { entries = fs.readdirSync(dir, { withFileTypes: true }); } catch { return; }
    for (const entry of entries) {
      const full = path.join(dir, entry.name);
      if (entry.isDirectory()) walk(full);
      else { try { newest = Math.max(newest, fs.statSync(full).mtimeMs); } catch { /* removed meanwhile */ } }
    }
  };
  dirs.forEach(walk);
  return newest;
}

/** The default build: tools/build-storefront.mjs with the dev version; resolves when the file is written, rejects with the output. */
function runBuildScript() {
  return new Promise((resolve, reject) => {
    execFile(process.execPath, [path.join(ROOT, 'tools', 'build-storefront.mjs'), DEV_VERSION], { cwd: ROOT, windowsHide: true },
      (error, stdout, stderr) => (error ? reject(new Error(`${stderr || ''}${stdout || ''}${error.message}`.trim())) : resolve()));
  });
}

/** The fields of ?cfg= (base64url of a UTF-8 JSON object), or null when it is absent; throws when it is not an object. */
export function decodeCfg(value) {
  if (!value) return null;
  const parsed = JSON.parse(Buffer.from(value, 'base64url').toString('utf8'));
  if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) throw new Error('cfg must be a JSON object');
  return parsed;
}

/** One line of JavaScript that lays the fields over the page's config (the config tag runs earlier, in <head>). */
export function overrideSnippet(fields) {
  const json = JSON.stringify(fields).replace(new RegExp('[' + String.fromCharCode(0x2028) + ']', 'g'), '\\u2028').replace(new RegExp('[' + String.fromCharCode(0x2029) + ']', 'g'), '\\u2029');
  return `(function(o){var c=window.OrangeFiltersConfig=window.OrangeFiltersConfig||{};for(var k in o)c[k]=o[k];})(${json});\n`;
}

const consoleError = (message) => `console.error(${JSON.stringify(`[orange-filters dev] ${message}`)});\n`;

/**
 * Starts the server. Options (all optional): port (0 = any), feedsDir, distFile, sourceDirs, build (async function writing distFile).
 * Resolves with { url, port, builds, close }; `builds` counts started builds.
 */
export function startDevServer({
  port = 5173,
  feedsDir = null,
  distFile = path.join(ROOT, 'dist', `orange-filters-${DEV_VERSION}.js`),
  sourceDirs = [path.join(ROOT, '..', 'Scripts', 'storefront', 'src'), path.join(ROOT, 'src')],
  build = runBuildScript,
} = {}) {
  const feedsRoot = feedsDir ? path.resolve(feedsDir, 'feeds') : null;
  const state = { builds: 0, pending: null };

  const isStale = () => {
    let built = 0;
    try { built = fs.statSync(distFile).mtimeMs; } catch { return true; }
    return newestMtime(sourceDirs) > built;
  };

  /** One build for all requests that arrive while it runs; resolves with an error text or null. */
  const ensureBuilt = () => {
    if (!isStale()) return Promise.resolve(null);
    if (!state.pending) {
      state.builds += 1;
      state.pending = Promise.resolve().then(build).then(() => null, (error) => String(error.message ?? error))
        .finally(() => { state.pending = null; });
    }
    return state.pending;
  };

  function send(res, status, body, type) {
    res.writeHead(status, { ...CORS, 'Content-Type': type, 'Content-Length': Buffer.byteLength(body) });
    res.end(body);
  }

  async function client(url, res) {
    let prefix = '';
    try {
      const fields = decodeCfg(url.searchParams.get('cfg'));
      if (fields) prefix = overrideSnippet(fields);
    } catch (error) {
      prefix = consoleError(`the cfg of the request is not usable, the client starts with the page's own config: ${error.message}`);
    }
    const failure = await ensureBuilt();
    if (failure) return send(res, 200, consoleError(`build failed:\n${failure}`), 'application/javascript; charset=utf-8');
    send(res, 200, prefix + fs.readFileSync(distFile, 'utf8'), 'application/javascript; charset=utf-8');
  }

  function feed(url, res, head) {
    if (!feedsRoot) return send(res, 404, 'no --feeds folder given', 'text/plain; charset=utf-8');
    let relative;
    try { relative = decodeURIComponent(url.pathname.slice('/feeds/'.length)); } catch { return send(res, 404, 'not found', 'text/plain; charset=utf-8'); }
    const file = path.resolve(feedsRoot, relative);
    const inside = file === feedsRoot || file.startsWith(feedsRoot + path.sep);
    if (!inside || !fs.existsSync(file) || !fs.statSync(file).isFile()) return send(res, 404, 'not found', 'text/plain; charset=utf-8');
    const body = fs.readFileSync(file);
    res.writeHead(200, { ...CORS, 'Content-Type': 'application/json; charset=utf-8', 'Content-Length': body.length });
    res.end(head ? undefined : body);
  }

  const server = http.createServer((req, res) => {
    const url = new URL(req.url, 'http://localhost');
    if (req.method === 'OPTIONS') { res.writeHead(204, CORS); return void res.end(); }
    if (req.method !== 'GET' && req.method !== 'HEAD') return send(res, 405, 'method not allowed', 'text/plain; charset=utf-8');
    if (url.pathname === '/orange-filters.js') return void client(url, res).catch((error) => send(res, 500, consoleError(error.message), 'application/javascript; charset=utf-8'));
    if (url.pathname.startsWith('/feeds/')) return void feed(url, res, req.method === 'HEAD');
    send(res, 404, 'not found', 'text/plain; charset=utf-8');
  });

  return new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(port, '127.0.0.1', () => {
      const { port: actual } = server.address();
      resolve({
        url: `http://localhost:${actual}`,
        port: actual,
        get builds() { return state.builds; },
        /** Builds now when the build is stale (the command line does it at start, so the first page load does not wait for esbuild). */
        warm: ensureBuilt,
        close: () => new Promise((done) => { server.close(() => done()); server.closeAllConnections?.(); }),
      });
    });
  });
}

// ---- command line
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2);
  const option = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : null; };
  const feedsDir = option('--feeds');
  const port = Number(option('--port') ?? 5173);
  if (feedsDir && !fs.existsSync(path.join(feedsDir, 'feeds', 'index.json'))) {
    console.error(`${path.join(feedsDir, 'feeds', 'index.json')} not found: --feeds is the folder that holds feeds/index.json`);
    process.exit(2);
  }
  try {
    const server = await startDevServer({ port, feedsDir });
    console.log(`orange-filters dev server: ${server.url}`);
    console.log(`  client  ${server.url}/orange-filters.js   (version ${DEV_VERSION}, rebuilt from the sources when they change)`);
    console.log(feedsDir ? `  feeds   ${server.url}/feeds/*   from ${path.resolve(feedsDir, 'feeds')}` : '  feeds   not served (no --feeds folder): the extension\'s "Locally" feeds mode will get 404');
    const failure = await server.warm();
    console.log(failure ? `  build   FAILED, the page console will show it:\n${failure}` : '  build   ready');
  } catch (error) {
    console.error(error.code === 'EADDRINUSE' ? `port ${port} is in use: pass --port` : error.message);
    process.exit(1);
  }
}
