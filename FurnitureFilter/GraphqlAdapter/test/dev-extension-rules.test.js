import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  DEFAULTS, RULE_IDS, buildRules, cfgParameter, isStoreUrl, normalizeAddress, normalizeHost, normalizeList, normalizeSettings, parseOverrides,
} from '../../DevExtension/rules.js';
import { decodeCfg } from '../tools/dev-server.mjs';

const STORE = 'https://orange5.mybigcommerce.com';
const SCRIPT = `${STORE}/content/OrangeFilters/js/orange-filters-1.2.1.js`;
const FEED_INDEX = `${STORE}/content/OrangeFilters/feeds/index.json`;
const LOG = 'https://bigapp.orange5.com/Home/LogFiltersError';

/** What the browser does with these rules for one request: the address it ends up at (the request's own address when no rule applies). */
function route(rules, { url, type = 'xmlhttprequest', initiator = STORE }) {
  const host = new URL(url).hostname;
  const initiatorHost = initiator ? new URL(initiator).hostname : null;
  const within = (domains, h) => domains.some((d) => h === d || h.endsWith(`.${d}`));
  for (const rule of [...rules].sort((a, b) => b.priority - a.priority)) {
    const c = rule.condition;
    if (c.resourceTypes && !c.resourceTypes.includes(type)) continue;
    if (c.requestDomains && !within(c.requestDomains, host)) continue;
    if (c.initiatorDomains && !(initiatorHost && within(c.initiatorDomains, initiatorHost))) continue;
    const match = new RegExp(c.regexFilter).exec(url);
    if (!match) continue;
    return url.replace(new RegExp(c.regexFilter), rule.action.redirect.regexSubstitution.replace(/\\(\d)/g, '$$$1'));
  }
  return url;
}

const on = (extra = {}) => ({ ...DEFAULTS, ...extra });

// ---------------------------------------------------------------- off / nothing to do

test('off: no rules, whatever else is set', () => {
  assert.deepEqual(buildRules(on({ enabled: false, feeds: 'local', overrides: '{"On":false}' })), []);
});

test('no stores: no rules (nothing to replace anything on)', () => {
  assert.deepEqual(buildRules(on({ stores: [] })), []);
  assert.deepEqual(buildRules(on({ stores: '/// , *.x.com, -bad' })), [], 'nothing usable is left of what was typed');
});

// ---------------------------------------------------------------- the script

test('script: any name of the client file goes to the dev server, with or without a query', () => {
  const rules = buildRules(on());
  assert.equal(route(rules, { url: SCRIPT, type: 'script' }), 'http://localhost:5173/orange-filters.js');
  assert.equal(route(rules, { url: `${STORE}/content/OrangeFilters/js/orange-filters-1.6.0.js`, type: 'script' }), 'http://localhost:5173/orange-filters.js');
  assert.equal(route(rules, { url: `${SCRIPT}?v=3&x=1`, type: 'script' }), 'http://localhost:5173/orange-filters.js', 'the old query does not survive');
});

test('script: other files of the store are left alone', () => {
  const rules = buildRules(on());
  for (const url of [`${SCRIPT}.map`, `${STORE}/content/OrangeFilters/js/other.js`, `${STORE}/content/OrangeFilters/css/filterApp2.css`, `${STORE}/theme/orange-filters-1.2.1.js`]) {
    assert.equal(route(rules, { url, type: 'script' }), url, url);
  }
  assert.equal(route(rules, { url: SCRIPT, type: 'image' }), SCRIPT, 'only a script request');
});

test('script: a subdomain of a store is a store, another site is not', () => {
  const rules = buildRules(on());
  const sub = 'https://cdn.orange5.mybigcommerce.com/content/OrangeFilters/js/orange-filters-1.2.1.js';
  assert.equal(route(rules, { url: sub, type: 'script' }), 'http://localhost:5173/orange-filters.js');
  const other = 'https://evil-orange5.mybigcommerce.com.example.org/content/OrangeFilters/js/orange-filters-1.2.1.js';
  assert.equal(route(rules, { url: other, type: 'script' }), other);
  const lookalike = 'https://notorange5.mybigcommerce.com/content/OrangeFilters/js/orange-filters-1.2.1.js';
  assert.equal(route(rules, { url: lookalike, type: 'script' }), lookalike);
});

test('script: a store on plain http (the local mock store) works the same', () => {
  const rules = buildRules(on({ stores: 'localhost', feeds: 'local' }));
  const page = 'http://localhost:3000';
  assert.equal(route(rules, { url: `${page}/content/OrangeFilters/js/orange-filters-1.2.1.js`, type: 'script', initiator: page }), 'http://localhost:5173/orange-filters.js');
  assert.equal(route(rules, { url: `${page}/content/OrangeFilters/feeds/index.json`, initiator: page }), 'http://localhost:5173/feeds/index.json');
});

test('script: several stores', () => {
  const rules = buildRules(on({ stores: 'orange5.mybigcommerce.com, shop.example.com' }));
  assert.equal(route(rules, { url: 'https://shop.example.com/content/OrangeFilters/js/orange-filters-1.5.1.js', type: 'script' }), 'http://localhost:5173/orange-filters.js');
  assert.equal(rules.find((r) => r.id === RULE_IDS.script).condition.requestDomains.length, 2);
});

test('script: the dev server address is the one in the settings', () => {
  const rules = buildRules(on({ devServer: 'http://127.0.0.1:6000/' }));
  assert.equal(route(rules, { url: SCRIPT, type: 'script' }), 'http://127.0.0.1:6000/orange-filters.js');
});

// ---------------------------------------------------------------- overrides

test('overrides: empty or {} add nothing, a JSON object goes in ?cfg= and comes out unchanged', () => {
  assert.equal(route(buildRules(on({ overrides: '' })), { url: SCRIPT, type: 'script' }), 'http://localhost:5173/orange-filters.js');
  assert.equal(route(buildRules(on({ overrides: '  {}  ' })), { url: SCRIPT, type: 'script' }), 'http://localhost:5173/orange-filters.js');
  const fields = { On: false, synonyms: 'диван, софа', ranges: { price: [0, 500] } };
  const target = route(buildRules(on({ overrides: JSON.stringify(fields) })), { url: SCRIPT, type: 'script' });
  const cfg = new URL(target).searchParams.get('cfg');
  assert.match(cfg, /^[A-Za-z0-9_-]+$/, 'base64url: safe in a query string as it is');
  assert.deepEqual(decodeCfg(cfg), fields, 'the dev server reads what the popup wrote');
});

test('overrides: text that is not a JSON object is not applied', () => {
  for (const bad of ['{oops', '[1]', '"text"', '7', 'null']) {
    assert.equal(route(buildRules(on({ overrides: bad })), { url: SCRIPT, type: 'script' }), 'http://localhost:5173/orange-filters.js', bad);
  }
});

test('overrides: parse result tells what is wrong', () => {
  assert.deepEqual(parseOverrides(''), { ok: true, empty: true, value: {} });
  assert.equal(parseOverrides('{"a":1}').empty, false);
  assert.equal(parseOverrides('{}').empty, true);
  const broken = parseOverrides('{oops');
  assert.equal(broken.ok, false);
  assert.ok(broken.error);
  assert.equal(parseOverrides('[1]').ok, false);
  assert.equal(cfgParameter('{oops'), null);
});

// ---------------------------------------------------------------- feeds

test('feeds: "store" mode has no feeds rule, the files come from the store as they are', () => {
  const rules = buildRules(on({ feeds: 'store' }));
  assert.equal(rules.some((r) => r.id === RULE_IDS.feeds), false);
  assert.equal(route(rules, { url: FEED_INDEX }), FEED_INDEX);
});

test('feeds: "local" mode sends the files to the dev server with the rest of the path', () => {
  const rules = buildRules(on({ feeds: 'local' }));
  assert.equal(route(rules, { url: FEED_INDEX }), 'http://localhost:5173/feeds/index.json');
  assert.equal(route(rules, { url: `${STORE}/content/OrangeFilters/feeds/20261123-0412/all-products.json` }), 'http://localhost:5173/feeds/20261123-0412/all-products.json');
  assert.equal(route(rules, { url: `${FEED_INDEX}?t=1` }), 'http://localhost:5173/feeds/index.json');
  assert.equal(route(rules, { url: `${STORE}/content/OrangeFilters/css/filterApp2.css`, type: 'stylesheet' }), `${STORE}/content/OrangeFilters/css/filterApp2.css`);
  const other = 'https://example.org/content/OrangeFilters/feeds/index.json';
  assert.equal(route(rules, { url: other, initiator: 'https://example.org' }), other, 'not a store');
});

// ---------------------------------------------------------------- the backend

test('backend: a request to a production host from a store page goes to the local backend, path and query kept', () => {
  const rules = buildRules(on());
  assert.equal(route(rules, { url: LOG }), 'http://localhost:8080/Home/LogFiltersError');
  assert.equal(route(rules, { url: `${LOG}?a=1&b=%D0%B0` }), 'http://localhost:8080/Home/LogFiltersError?a=1&b=%D0%B0');
  assert.equal(route(rules, { url: 'https://bigapp.orange5.com/' }), 'http://localhost:8080/');
  assert.equal(route(rules, { url: 'https://bigapp.orange5.com' }), 'http://localhost:8080', 'no path at all');
  assert.equal(route(rules, { url: 'http://bigapp.orange5.com/api/new/endpoint', type: 'ping' }), 'http://localhost:8080/api/new/endpoint', 'a new endpoint needs no change');
});

test('backend: only requests of a store page, only to the listed hosts', () => {
  const rules = buildRules(on());
  assert.equal(route(rules, { url: LOG, initiator: 'https://example.org' }), LOG, 'a page of another site');
  assert.equal(route(rules, { url: LOG, initiator: null }), LOG, 'no initiator (typed in the address bar)');
  assert.equal(route(rules, { url: 'https://api.bigcommerce.com/stores/x/v3/catalog', initiator: STORE }), 'https://api.bigcommerce.com/stores/x/v3/catalog');
  assert.equal(route(rules, { url: LOG, type: 'main_frame' }), LOG, 'a navigation is not an API call');
});

test('backend: several hosts and a backend with a path prefix', () => {
  const rules = buildRules(on({ prodHosts: ['bigapp.orange5.com', 'bigapp.other.com'], backend: 'http://localhost:8080/api' }));
  assert.equal(route(rules, { url: 'https://bigapp.other.com/Home/LogFiltersError' }), 'http://localhost:8080/api/Home/LogFiltersError');
});

test('backend: an emptied host list means no backend rule', () => {
  const rules = buildRules(on({ prodHosts: [] }));
  assert.equal(rules.some((r) => r.id === RULE_IDS.backend), false);
  assert.equal(route(rules, { url: LOG }), LOG);
});

// ---------------------------------------------------------------- shape of the rules

test('rules: unique ids, redirect actions, no condition key Chrome does not know', () => {
  const rules = buildRules(on({ feeds: 'local' }));
  assert.deepEqual(rules.map((r) => r.id), [1, 2, 3]);
  const known = new Set(['regexFilter', 'requestDomains', 'initiatorDomains', 'resourceTypes']);
  for (const rule of rules) {
    assert.equal(rule.action.type, 'redirect');
    assert.ok(Number.isInteger(rule.priority) && rule.priority >= 1);
    for (const key of Object.keys(rule.condition)) assert.ok(known.has(key), key);
    assert.doesNotThrow(() => new RegExp(rule.condition.regexFilter));
    assert.ok(rule.condition.regexFilter.length < 1500);
  }
});

test('rules: the settings object is not changed', () => {
  const settings = on({ feeds: 'local', stores: ['a.example.com'] });
  const copy = JSON.parse(JSON.stringify(settings));
  buildRules(settings);
  assert.deepEqual(JSON.parse(JSON.stringify(settings)), copy);
});

// ---------------------------------------------------------------- normalisation

test('normalizeSettings: defaults for a fresh install, nonsense falls back, lists are cleaned', () => {
  assert.deepEqual(normalizeSettings(undefined), { ...DEFAULTS, prodHosts: [...DEFAULTS.prodHosts], stores: [...DEFAULTS.stores] });
  assert.deepEqual(normalizeSettings({}), normalizeSettings(null));
  const s = normalizeSettings({ enabled: 0, devServer: 'ftp://x', backend: 'localhost:8080', feeds: 'weird', prodHosts: 'A.com, a.com ;; https://B.com:9/x', stores: ['https://Shop.example.com/', ''] });
  assert.equal(s.enabled, false);
  assert.equal(s.devServer, DEFAULTS.devServer);
  assert.equal(s.backend, DEFAULTS.backend);
  assert.equal(s.feeds, 'store');
  assert.deepEqual(s.prodHosts, ['a.com', 'b.com']);
  assert.deepEqual(s.stores, ['shop.example.com']);
});

test('normalizeAddress / normalizeHost / normalizeList', () => {
  assert.equal(normalizeAddress(' http://localhost:5173/// '), 'http://localhost:5173');
  assert.equal(normalizeAddress('https://x.test/api/'), 'https://x.test/api');
  for (const bad of ['', 'localhost:5173', 'ftp://x', 'http://', 'http://a b', 'http://x\\y', 'http://x?q=1', null]) assert.equal(normalizeAddress(bad), null, String(bad));
  assert.equal(normalizeHost('HTTPS://Orange5.MyBigCommerce.com:443/path?x#y'), 'orange5.mybigcommerce.com');
  assert.equal(normalizeHost('localhost'), 'localhost');
  for (const bad of ['', '  ', '/', 'a b', '-x.com', 'x..com', '*.x.com']) assert.equal(normalizeHost(bad), null, JSON.stringify(bad));
  assert.deepEqual(normalizeList('a.com b.com,\nc.com', normalizeHost), ['a.com', 'b.com', 'c.com']);
});

test('isStoreUrl: the store and its subdomains only', () => {
  const stores = ['orange5.mybigcommerce.com'];
  assert.equal(isStoreUrl(`${STORE}/living-room/`, stores), true);
  assert.equal(isStoreUrl('https://www.orange5.mybigcommerce.com/', stores), true);
  assert.equal(isStoreUrl('https://notorange5.mybigcommerce.com/', stores), false);
  assert.equal(isStoreUrl('chrome://extensions', stores), false);
  assert.equal(isStoreUrl('not a url', stores), false);
  assert.equal(isStoreUrl(undefined, stores), false);
});
