// Ready-made category feeds published as static files (WebDAV): the first visit to a category then costs one file
// request instead of a build from GraphQL. A file is only a shortcut: a missing, old, unreadable or differently
// configured one is ignored and the page loads from GraphQL as before.
import { pathVariants } from './address.js';

export const FEED_FILE_FORMAT = 1;
export const DEFAULT_FEED_MAX_AGE_MS = 24 * 60 * 60 * 1000;

/** `/Bedroom/Bedroom-Sets/` -> `bedroom__bedroom-sets.json` (null for the home page). */
export function feedFileName(address) {
  const variants = pathVariants(address);
  if (!variants) return null;
  const parts = variants.withoutSlash.toLowerCase().split('/').filter(Boolean).map((p) => encodeURIComponent(p));
  return `${parts.join('__')}.json`;
}

/** What a publisher writes: the feed plus what a reader needs to decide whether it may use it. */
export function wrapFeedFile({ feed, category, signature, now = Date.now() }) {
  return { format: FEED_FILE_FORMAT, generatedAt: now, signature, category, feed };
}

/**
 * The feed inside a downloaded file, or null when it must not be used: other format, other feed settings
 * (`signature`), older than `maxAgeMs`, from the future, or without products data.
 */
export function readFeedFile(file, { signature, now = Date.now(), maxAgeMs = DEFAULT_FEED_MAX_AGE_MS }) {
  if (!file || typeof file !== 'object') return null;
  if (file.format !== FEED_FILE_FORMAT || file.signature !== signature) return null;
  if (!Number.isFinite(file.generatedAt) || file.generatedAt > now + 60_000 || now - file.generatedAt >= maxAgeMs) return null;
  if (!Array.isArray(file.feed?.ProductsView)) return null;
  return { feed: file.feed, category: file.category };
}

/** Downloads and checks one file. Never throws: any trouble is "no file". */
export async function fetchFeedFile(baseUrl, address, { signature, fetchImpl = globalThis.fetch, now, maxAgeMs, timeoutMs = 4000 } = {}) {
  const name = feedFileName(address);
  if (!name || !baseUrl || !fetchImpl) return null;
  const controller = typeof AbortController === 'function' ? new AbortController() : null;
  const timer = controller ? setTimeout(() => controller.abort(), timeoutMs) : null;
  try {
    const response = await fetchImpl(`${String(baseUrl).replace(/\/+$/, '')}/${name}`, { credentials: 'omit', signal: controller?.signal });
    if (!response.ok) return null;
    return readFeedFile(await response.json(), { signature, now: now?.() ?? Date.now(), maxAgeMs });
  } catch {
    return null;
  } finally {
    if (timer) clearTimeout(timer);
  }
}
