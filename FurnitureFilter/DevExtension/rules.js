// What the extension does to a store page, as data: settings in, declarativeNetRequest rules out.
// No chrome.* here: background.js and popup.js import it, and GraphqlAdapter/test/dev-extension-rules.test.js runs it in Node.
//
// regexSubstitution replaces only the part of the URL the regex matched, so every pattern below covers the whole URL
// (^ ... $): a `?v=1` after the script name must not survive into the new address.

export const DEFAULTS = Object.freeze({
  enabled: true,
  devServer: 'http://localhost:5173',
  backend: 'http://localhost:8080',
  prodHosts: ['bigapp.orange5.com'],
  stores: ['orange5.mybigcommerce.com'],
  feeds: 'store', // 'store': the files on the store's WebDAV as they are; 'local': the dev server's folder
  overrides: '', // JSON object laid over window.OrangeFiltersConfig
});

/** Length of the ?cfg= value above which the popup warns (the address of the script is read by every proxy and log on the way). */
export const CFG_WARN_LENGTH = 6000;

export const RULE_IDS = Object.freeze({ script: 1, feeds: 2, backend: 3 });

/** `http://localhost:5173/` -> `http://localhost:5173`; null when it is not an http(s) address without spaces or backslashes. */
export function normalizeAddress(value) {
  const text = String(value ?? '').trim().replace(/\/+$/, '');
  if (!/^https?:\/\/[^\s\\/?#]+(\/[^\s\\?#]*)?$/i.test(text)) return null;
  return text;
}

/** A host name from what a person types: `https://Shop.example.com:8443/path` -> `shop.example.com`; null when nothing usable is left. */
export function normalizeHost(value) {
  let text = String(value ?? '').trim().toLowerCase().replace(/^[a-z][a-z0-9+.-]*:\/\//, '');
  text = text.split(/[/?#]/)[0].replace(/:\d+$/, '').replace(/\.$/, '');
  return /^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)*$/.test(text) ? text : null;
}

/** A list from an array or from text separated by commas, spaces or new lines; every item through `each`, unusable ones and repeats dropped. */
export function normalizeList(value, each) {
  const items = Array.isArray(value) ? value : String(value ?? '').split(/[\s,;]+/);
  return [...new Set(items.map((item) => each(item)).filter(Boolean))];
}

/** The overrides text as { ok, empty, value, error }: empty text is fine (nothing to override), anything but a JSON object is not. */
export function parseOverrides(text) {
  const raw = String(text ?? '').trim();
  if (!raw) return { ok: true, empty: true, value: {} };
  let value;
  try { value = JSON.parse(raw); } catch (error) { return { ok: false, empty: false, value: {}, error: error.message }; }
  if (!value || typeof value !== 'object' || Array.isArray(value)) return { ok: false, empty: false, value: {}, error: 'нужен объект { ... }' };
  return { ok: true, empty: Object.keys(value).length === 0, value };
}

/** Settings as stored by the popup (possibly partial, possibly typed by hand) -> complete, clean settings; unusable fields fall back to the defaults. */
export function normalizeSettings(raw = {}) {
  const input = raw && typeof raw === 'object' ? raw : {};
  const stores = normalizeList(input.stores ?? DEFAULTS.stores, normalizeHost);
  const prodHosts = normalizeList(input.prodHosts ?? DEFAULTS.prodHosts, normalizeHost);
  return {
    enabled: input.enabled === undefined ? DEFAULTS.enabled : Boolean(input.enabled),
    devServer: normalizeAddress(input.devServer) ?? DEFAULTS.devServer,
    backend: normalizeAddress(input.backend) ?? DEFAULTS.backend,
    // an emptied list means "none", not "the defaults": the person removed them on purpose
    prodHosts: input.prodHosts === undefined ? [...DEFAULTS.prodHosts] : prodHosts,
    stores: input.stores === undefined ? [...DEFAULTS.stores] : stores,
    feeds: input.feeds === 'local' ? 'local' : 'store',
    overrides: typeof input.overrides === 'string' ? input.overrides : DEFAULTS.overrides,
  };
}

/** base64url of the UTF-8 JSON of the overrides: the ?cfg= value; null when there is nothing to override or the text is not a JSON object. */
export function cfgParameter(overridesText) {
  const parsed = parseOverrides(overridesText);
  if (!parsed.ok || parsed.empty) return null;
  const bytes = new TextEncoder().encode(JSON.stringify(parsed.value));
  let binary = '';
  for (const byte of bytes) binary += String.fromCharCode(byte);
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

/** True when the page of this address belongs to one of the stores (the store itself or a subdomain of it). */
export function isStoreUrl(url, stores) {
  let host;
  try { host = new URL(url).hostname.toLowerCase(); } catch { return false; }
  return stores.some((store) => host === store || host.endsWith(`.${store}`));
}

/**
 * The dynamic rules for these settings. Nothing is replaced while the extension is off, and nothing without a store to replace it on.
 *   1  script   <store>/content/OrangeFilters/js/orange-filters-*.js      -> <devServer>/orange-filters.js[?cfg=...]
 *   2  feeds    <store>/content/OrangeFilters/feeds/*  (feeds: 'local')   -> <devServer>/feeds/*
 *   3  backend  every request of a store page to a production host        -> <backend>, path and query kept
 */
export function buildRules(rawSettings) {
  const settings = normalizeSettings(rawSettings);
  if (!settings.enabled || settings.stores.length === 0) return [];
  const rules = [];

  const cfg = cfgParameter(settings.overrides);
  rules.push({
    id: RULE_IDS.script,
    priority: 1,
    action: { type: 'redirect', redirect: { regexSubstitution: `${settings.devServer}/orange-filters.js${cfg ? `?cfg=${cfg}` : ''}` } },
    condition: {
      regexFilter: '^https?://[^/]+/content/OrangeFilters/js/orange-filters-[^/?#]*\\.js(\\?.*)?$',
      requestDomains: settings.stores,
      resourceTypes: ['script'],
    },
  });

  if (settings.feeds === 'local') {
    rules.push({
      id: RULE_IDS.feeds,
      priority: 1,
      action: { type: 'redirect', redirect: { regexSubstitution: `${settings.devServer}/feeds/\\1` } },
      condition: {
        regexFilter: '^https?://[^/]+/content/OrangeFilters/feeds/([^?#]*)(\\?.*)?$',
        requestDomains: settings.stores,
        resourceTypes: ['xmlhttprequest'],
      },
    });
  }

  if (settings.prodHosts.length > 0) {
    rules.push({
      id: RULE_IDS.backend,
      priority: 1,
      action: { type: 'redirect', redirect: { regexSubstitution: `${settings.backend}\\1` } },
      condition: {
        regexFilter: '^https?://[^/]+([^#]*)$',
        requestDomains: settings.prodHosts,
        initiatorDomains: settings.stores,
        resourceTypes: ['xmlhttprequest', 'ping', 'other'],
      },
    });
  }
  return rules;
}
