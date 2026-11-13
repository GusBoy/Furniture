// Local stand-in for a BigCommerce store, for checks that must not touch a real one. No dependencies.
//
//   node tools/mock-store/server.mjs [port]      prints "LISTENING <port>" and runs until stopped
//   import { startMockStore } from './server.mjs'   (used by the tests)
//
// It answers three kinds of requests:
//   POST /graphql                      Storefront GraphQL over the catalog in catalog.mjs (the queries of src/query.js)
//   /stores/<hash>/v2|v3/...           management API: store info, Storefront tokens, Script Manager
//   GET  /<any path>                   a bare storefront page that renders the Script Manager tags of the store
//                                      (add ?driver=1 to also run loadForPage there, ?store=<hash>, ?q=<search phrase>)
//   /__state/<hash>, /__counters, POST /__reset    inspection for tests
//
// What it copies from the real platform (checked on orange5): 50 items per list at most, a bad or expired token is
// 401, tags are visible only to the API client that created them, 403 without the scope. What it only assumes (not
// yet confirmed against a real store): a PUT on a script accepts a partial body, enum values are lower case.
//
// Management API tokens:  test-access-token (the filter app)   legacy-access-token (the old generator)
// Storefront tokens:      test-token (never expires)   expired-token (always refused)   or any token it issued
// Special stores:         noscope -> 403 on store info and token issue   down -> 503 on everything
//                         orange5 and old* start with the generator's own OrangeFilter tag (invisible to the app)

import http from 'node:http';
import zlib from 'node:zlib';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { CATEGORIES, PRODUCTS, categoryById, categoryByPath, productsOfCategory, toNode } from './catalog.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const BUNDLE = path.resolve(here, '../../dist/adapter.bundle.js');

const APP_TOKEN = 'test-access-token';
const LEGACY_TOKEN = 'legacy-access-token';
const LOCATIONS = ['head', 'footer'];
const VISIBILITIES = ['storefront', 'all_pages', 'checkout', 'order_confirmation'];
const KINDS = ['src', 'script_tag'];

export function startMockStore({ port = 0, slashStyle = 'with' } = {}) {
  const stores = new Map();
  const counters = { graphql: 0, byOperation: {}, management: 0 };
  const issued = new Map(); // storefront token -> { expiresAt }

  function store(hash) {
    if (!stores.has(hash)) {
      const scripts = [];
      if (hash === 'orange5' || hash.startsWith('old')) {
        scripts.push({
          uuid: 'legacy-1', owner: 'legacy', name: 'OrangeFilter', description: 'OrangeFilter', kind: 'src', location: 'footer',
          visibility: 'storefront', load_method: 'default', consent_category: 'essential', auto_uninstall: true,
          src: `https://${hash}.example.test/content/OrangeFilters/js/filterOrangeAppCat5.js`, enabled: true,
        });
      }
      stores.set(hash, { scripts, seq: 0 });
    }
    return stores.get(hash);
  }

  // ---------------------------------------------------------------- Storefront GraphQL

  const PAGE = 50;
  const validStorefrontToken = (token) => {
    if (token === 'test-token') return true;
    const entry = issued.get(token);
    return Boolean(entry) && entry.expiresAt * 1000 > Date.now();
  };

  function connection(items, variables, nodeOf, { totalOnly = false } = {}) {
    const start = variables.cursor ? Number(variables.cursor) : 0;
    const page = items.slice(start, totalOnly ? start + 1 : start + PAGE);
    const end = start + page.length;
    return {
      site: { search: { searchProducts: { products: {
        pageInfo: { hasNextPage: !totalOnly && end < items.length, endCursor: !totalOnly && end < items.length ? String(end) : null },
        collectionInfo: { totalItems: items.length },
        edges: page.map((p) => ({ node: nodeOf(p) })),
      } } } },
    };
  }

  const inRange = (p, v) => p.price >= (v.min ?? -Infinity) && p.price <= (v.max ?? Infinity);
  const sorted = (items, sort) => (sort === 'BEST_SELLING' ? [...items].reverse() : items); // FEATURED and RELEVANCE: id order
  const matches = (term) => {
    const words = String(term ?? '').toLowerCase().split(/\s+/).filter(Boolean);
    return PRODUCTS.filter((p) => words.every((w) => `${p.name} ${p.sku}`.toLowerCase().includes(w)));
  };

  function routeNode(pathname) {
    const wantsSlash = pathname.endsWith('/');
    const category = categoryByPath(pathname);
    if (category && (slashStyle === 'both' || (slashStyle === 'with') === wantsSlash)) {
      return { node: { __typename: 'Category', entityId: category.id, name: category.name } };
    }
    const product = PRODUCTS.find((p) => `/${p.name.toLowerCase().replace(/\s+/g, '-')}/` === pathname);
    return product ? { node: { __typename: 'Product' } } : { node: null };
  }

  function graphql(query, v) {
    const operation = /query\s+(\w+)/.exec(query)?.[1] ?? 'anonymous';
    counters.byOperation[operation] = (counters.byOperation[operation] ?? 0) + 1;

    const limit = /first:\s*(\d+)/g;
    for (let m = limit.exec(query); m; m = limit.exec(query)) {
      if (Number(m[1]) > PAGE) return { status: 400, body: { errors: [{ message: "Argument 'first' cannot exceed 50" }] } };
    }

    // The tiny query the live check uses to see whether a token works (the real platform answers it, too).
    if (/settings\s*\{\s*storeName/.test(query)) return { body: { data: { site: { settings: { storeName: 'Mock store' } } } } };

    // Category tree (top of the tree, or one branch for `rootEntityId`): nested nodes with their product counts.
    if (/categoryTree/.test(query)) {
      const node = (c) => ({
        entityId: c.id, name: c.name, path: c.path, productCount: productsOfCategory(c.id).length,
        children: CATEGORIES.filter((child) => child.parent === c.id).map(node),
      });
      const roots = v.root != null ? CATEGORIES.filter((c) => c.id === v.root) : CATEGORIES.filter((c) => c.parent === null);
      return { body: { data: { site: { categoryTree: roots.map(node) } } } };
    }

    switch (operation) {
      case 'CategoryByPath':
        return { body: { data: { site: { withSlash: routeNode(v.withSlash), withoutSlash: routeNode(v.withoutSlash) } } } };
      case 'CategoryTotal':
        return { body: { data: connection(productsOfCategory(v.categoryId), v, toNode, { totalOnly: true }) } };
      case 'CategoryProducts':
        return { body: { data: connection(sorted(productsOfCategory(v.categoryId), v.sort), v, toNode) } };
      case 'CategoryOrder':
        return { body: { data: connection(sorted(productsOfCategory(v.categoryId), v.sort), v, (p) => ({ entityId: p.id })) } };
      case 'CategoryPriceRange':
        return { body: { data: connection(productsOfCategory(v.categoryId).filter((p) => inRange(p, v)), v, toNode) } };
      case 'SearchTotal':
        return { body: { data: connection(matches(v.term), v, toNode, { totalOnly: true }) } };
      case 'SearchProducts':
        return { body: { data: connection(sorted(matches(v.term), v.sort), v, toNode) } };
      case 'SearchPriceRange':
        return { body: { data: connection(matches(v.term).filter((p) => inRange(p, v)), v, toNode) } };
      default:
        return { status: 400, body: { errors: [{ message: `the mock store does not know the query ${operation}` }] } };
    }
  }

  // ---------------------------------------------------------------- management API

  const gz = (res, status, body) => {
    const payload = zlib.gzipSync(Buffer.from(JSON.stringify(body)));
    res.writeHead(status, { 'content-type': 'application/json', 'content-encoding': 'gzip', 'content-length': payload.length });
    res.end(payload);
  };
  const problem = (res, status, title, errors) => gz(res, status, { status, title, type: `https://example.test/errors/${status}`, ...(errors ? { errors } : {}) });

  function validateScript(body, existing) {
    const merged = { ...existing, ...body };
    const errors = {};
    if (!merged.name) errors.name = 'required';
    if (!KINDS.includes(merged.kind)) errors.kind = `must be one of ${KINDS.join(', ')}`;
    if (merged.kind === 'script_tag' && !merged.html) errors.html = 'required for script_tag';
    if (merged.kind === 'src' && !merged.src) errors.src = 'required for src';
    if (merged.location && !LOCATIONS.includes(merged.location)) errors.location = `must be one of ${LOCATIONS.join(', ')}`;
    if (merged.visibility && !VISIBILITIES.includes(merged.visibility)) errors.visibility = `must be one of ${VISIBILITIES.join(', ')}`;
    return errors;
  }

  const publicScript = ({ owner, ...rest }) => rest;

  function management(req, res, hash, rest, query, bodyText) {
    counters.management++;
    if (hash === 'down') return problem(res, 503, 'Service unavailable');

    const client = req.headers['x-auth-token'] === APP_TOKEN ? 'app' : req.headers['x-auth-token'] === LEGACY_TOKEN ? 'legacy' : null;
    if (!client) return problem(res, 401, 'Unauthorized');
    const body = bodyText ? JSON.parse(bodyText) : {};

    if (req.method === 'GET' && rest === 'v2/store') {
      if (hash === 'noscope') return problem(res, 403, 'The requested resource requires an OAuth scope the app does not have');
      return gz(res, 200, { id: hash, domain: `shop-${hash}.example.test`, secure_url: `https://shop-${hash}.example.test` });
    }

    if (req.method === 'POST' && rest === 'v3/storefront/api-token') {
      if (hash === 'noscope') return problem(res, 403, 'The requested resource requires an OAuth scope the app does not have');
      if (!Number.isInteger(body.expires_at) || !Array.isArray(body.allowed_cors_origins)) {
        return problem(res, 422, 'expires_at and allowed_cors_origins are required');
      }
      const token = `mock-sf-${issued.size + 1}`;
      issued.set(token, { expiresAt: body.expires_at, origins: body.allowed_cors_origins, channel: body.channel_id ?? 1, hash });
      return gz(res, 200, { data: { token }, meta: {} });
    }

    const scriptMatch = /^v3\/content\/scripts(?:\/([\w-]+))?$/.exec(rest);
    if (scriptMatch) {
      const state = store(hash);
      const mine = () => state.scripts.filter((s) => s.owner === client);
      const uuid = scriptMatch[1];

      if (!uuid && req.method === 'GET') return gz(res, 200, { data: mine().map(publicScript), meta: { pagination: { total: mine().length } } });

      if (!uuid && req.method === 'POST') {
        const errors = validateScript(body, {});
        if (Object.keys(errors).length) return problem(res, 422, 'Invalid script', errors);
        const script = {
          uuid: `s${hash}-${++state.seq}`, owner: client, enabled: true, auto_uninstall: false, load_method: 'default',
          location: 'head', visibility: 'storefront', consent_category: 'essential', date_created: new Date().toISOString(), ...body,
        };
        state.scripts.push(script);
        return gz(res, 200, { data: publicScript(script), meta: {} });
      }

      const target = uuid ? mine().find((s) => s.uuid === uuid) : null;
      if (uuid && !target) return problem(res, 404, 'Script not found');

      if (uuid && req.method === 'PUT') {
        const errors = validateScript(body, target);
        if (Object.keys(errors).length) return problem(res, 422, 'Invalid script', errors);
        Object.assign(target, body, { date_modified: new Date().toISOString() });
        return gz(res, 200, { data: publicScript(target), meta: {} });
      }

      if (uuid && req.method === 'DELETE') {
        state.scripts.splice(state.scripts.indexOf(target), 1);
        res.writeHead(204);
        return res.end();
      }
    }

    return problem(res, 404, `the mock store does not know ${req.method} ${rest}`);
  }

  // ---------------------------------------------------------------- bare storefront page

  function page(hash, driver) {
    const tags = store(hash).scripts;
    const at = (location) => tags.filter((s) => s.location === location && (s.visibility === 'storefront' || s.visibility === 'all_pages'))
      .map((s) => (s.kind === 'script_tag' ? s.html : `<script src="${s.src}"></script>`)).join('\n');
    const driverHtml = driver ? `
<script src="/__adapter.bundle.js"></script>
<script>
(async () => {
  const reports = [];
  const cfg = window.OrangeFiltersConfig || {};
  const url = new URL(location.href);
  const result = await OrangeFiltersAdapter.loadForPage(
    { token: cfg.token, tokenExpires: cfg.tokenExpires, endpoint: '/graphql', page: { pathname: url.pathname, searchTerm: url.searchParams.get('q') || '' } },
    { report: (e, c) => reports.push({ message: e.message, ...c }) });
  const graphqlRequests = performance.getEntriesByType('resource').filter((e) => e.name.endsWith('/graphql')).length;
  document.getElementById('result').textContent = JSON.stringify({
    kind: result.kind, reason: result.reason, fromCache: result.fromCache, productCount: result.productCount,
    products: result.feed ? result.feed.ProductsView.length : null, category: result.feed ? result.feed.CategoryName : null,
    facets: result.feed ? result.feed.CustomFilds.map((f) => f.CustomFieldName) : null,
    error: result.error ? result.error.message : null, reports, graphqlRequests, config: window.OrangeFiltersConfig || null });
  document.body.dataset.done = '1';
})();
</script>` : '';
    const demo = (p, extra = '') => `<li><a href="${p}?store=${hash}&amp;driver=1${extra}">${p}${extra ? ` ${extra.replace('&amp;', '')}` : ''}</a></li>`;
    const hint = driver ? '' : `
<p>This is a bare test page: nothing is drawn on it on purpose (the filter client is not connected yet).
Open it with <code>&amp;driver=1</code> to run <code>loadForPage</code> and see the result, or paste
<code>dist/console-check.js</code> into the DevTools console.</p>
<ul>
${demo('/bedroom/beds/')}
${demo('/living-room/')}
${demo('/search.php', '&amp;q=sofa')}
${demo('/about-us/')}
</ul>`;
    return `<!doctype html><html><head><meta charset="utf-8"><title>Mock storefront</title>
${at('head')}
</head><body><h1>Mock storefront page</h1>${hint}<pre id="result"></pre>
${at('footer')}${driverHtml}
</body></html>`;
  }

  // ---------------------------------------------------------------- HTTP plumbing

  const server = http.createServer((req, res) => {
    const chunks = [];
    req.on('data', (c) => chunks.push(c));
    req.on('end', () => {
      try {
        route(req, res, Buffer.concat(chunks).toString('utf8'));
      } catch (error) {
        res.writeHead(500, { 'content-type': 'text/plain' });
        res.end(`mock store failed: ${error.message}`);
      }
    });
  });

  function route(req, res, bodyText) {
    const url = new URL(req.url, 'http://mock.local');
    const json = (status, body) => { res.writeHead(status, { 'content-type': 'application/json' }); res.end(JSON.stringify(body)); };

    if (url.pathname === '/graphql' && req.method === 'POST') {
      counters.graphql++;
      const token = /^Bearer (.+)$/.exec(req.headers.authorization ?? '')?.[1];
      if (!validStorefrontToken(token)) return json(401, { errors: [{ message: 'Unauthorized' }] });
      const { query, variables = {} } = JSON.parse(bodyText);
      const answer = graphql(query, variables);
      return json(answer.status ?? 200, answer.body);
    }

    const managed = /^\/stores\/([\w-]+)\/(.+)$/.exec(url.pathname);
    if (managed) return management(req, res, managed[1], managed[2], url.searchParams, bodyText);

    if (url.pathname.startsWith('/__state/')) {
      const state = store(url.pathname.slice('/__state/'.length));
      return json(200, { scripts: state.scripts, issuedTokens: Object.fromEntries(issued) });
    }
    if (url.pathname === '/__counters') return json(200, counters);
    if (url.pathname === '/__reset' && req.method === 'POST') {
      stores.clear(); issued.clear(); counters.graphql = 0; counters.management = 0; counters.byOperation = {};
      return json(200, { ok: true });
    }
    if (url.pathname === '/__adapter.bundle.js') {
      if (!fs.existsSync(BUNDLE)) { res.writeHead(404); return res.end('run npm run bundle first'); }
      res.writeHead(200, { 'content-type': 'text/javascript' });
      return res.end(fs.readFileSync(BUNDLE));
    }
    if (/^\/orange-filters-[\w.-]+\.js$/.test(url.pathname)) {
      res.writeHead(200, { 'content-type': 'text/javascript' });
      return res.end(`window.__orangeFiltersScript = ${JSON.stringify(url.pathname)};`);
    }
    if (url.pathname === '/favicon.ico') { res.writeHead(204); return res.end(); }
    // Published files (feeds, settings.json of the old system) do not exist on this store.
    if (url.pathname.startsWith('/content/')) { res.writeHead(404, { 'content-type': 'text/plain' }); return res.end('not found'); }

    res.writeHead(200, { 'content-type': 'text/html; charset=utf-8' });
    res.end(page(url.searchParams.get('store') ?? 'abc', url.searchParams.get('driver') === '1'));
  }

  return new Promise((resolve) => {
    server.listen(port, '127.0.0.1', () => {
      const actual = server.address().port;
      resolve({
        port: actual,
        url: `http://127.0.0.1:${actual}`,
        counters,
        stores,
        issued,
        close: () => new Promise((done) => { server.closeAllConnections?.(); server.close(() => done()); }),
      });
    });
  });
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const mock = await startMockStore({ port: Number(process.argv[2] ?? 0) });
  console.log(`LISTENING ${mock.port}`);
}

export { CATEGORIES, categoryById };
