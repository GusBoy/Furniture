/**
 * Built category feeds in the browser's IndexedDB (a big category's feed is ~1 MB: too much for sessionStorage).
 * Everything here is best effort: when IndexedDB is missing, blocked, full or silent, `get` answers null and `set`
 * answers false, and the caller simply loads the data again. Nothing in this file may throw or hang.
 */

/** Bump when the shape of a built feed changes: older entries are then ignored and removed. */
export const FEED_FORMAT_VERSION = 1;
export const DEFAULT_TTL_MS = 24 * 60 * 60 * 1000;

/**
 * @param {object} [options]
 * @param {IDBFactory} [options.indexedDB]
 * @param {() => number} [options.now]     milliseconds, injectable for tests
 * @param {number} [options.ttlMs]         how long an entry is used (at most 24 hours)
 * @param {number} [options.version]       format version stamped on entries
 * @param {number} [options.timeoutMs]     an IndexedDB call that does not answer in this time counts as unavailable
 */
export function createFeedCache({
  indexedDB = globalThis.indexedDB,
  now = Date.now,
  ttlMs = DEFAULT_TTL_MS,
  version = FEED_FORMAT_VERSION,
  dbName = 'orangeFilters',
  storeName = 'feeds',
  timeoutMs = 3000,
} = {}) {
  const ttl = Math.min(ttlMs, DEFAULT_TTL_MS);
  let opening = null;
  let broken = false;

  const withTimeout = (promise) => new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('indexedDB did not answer')), timeoutMs);
    promise.then((v) => { clearTimeout(timer); resolve(v); }, (e) => { clearTimeout(timer); reject(e); });
  });

  function open() {
    if (broken || !indexedDB) return Promise.resolve(null);
    if (!opening) {
      opening = withTimeout(new Promise((resolve, reject) => {
        const request = indexedDB.open(dbName, 1);
        request.onupgradeneeded = () => {
          const db = request.result;
          if (!db.objectStoreNames.contains(storeName)) db.createObjectStore(storeName);
        };
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error ?? new Error('indexedDB open failed'));
        request.onblocked = () => reject(new Error('indexedDB open blocked'));
      })).catch(() => { broken = true; return null; });
    }
    return opening;
  }

  /** Runs one transaction; resolves with the request result once the transaction is complete. */
  function run(db, mode, action) {
    return withTimeout(new Promise((resolve, reject) => {
      const tx = db.transaction(storeName, mode);
      const request = action(tx.objectStore(storeName));
      tx.oncomplete = () => resolve(request.result);
      tx.onerror = () => reject(tx.error ?? new Error('indexedDB transaction failed'));
      tx.onabort = () => reject(tx.error ?? new Error('indexedDB transaction aborted'));
    }));
  }

  async function remove(db, key) {
    try { await run(db, 'readwrite', (store) => store.delete(key)); } catch { /* an old entry staying is harmless */ }
  }

  /** The stored value for `key`, or null when absent, expired, of another format version or unreadable. */
  async function get(key) {
    try {
      const db = await open();
      if (!db) return null;
      const entry = await run(db, 'readonly', (store) => store.get(key));
      if (!entry || typeof entry !== 'object') return null;
      if (entry.version !== version || !(now() - entry.storedAt < ttl) || entry.storedAt > now()) {
        await remove(db, key);
        return null;
      }
      return entry.value ?? null;
    } catch { return null; }
  }

  /** Stores `value` under `key`. Returns whether it was stored. */
  async function set(key, value) {
    try {
      const db = await open();
      if (!db) return false;
      await run(db, 'readwrite', (store) => store.put({ version, storedAt: now(), value }, key));
      return true;
    } catch { return false; }
  }

  async function clear(key) {
    try {
      const db = await open();
      if (db) await remove(db, key);
    } catch { /* nothing to do */ }
  }

  return { get, set, clear, ttlMs: ttl, version };
}
