// Visitor and session ids (spec filter-analytics, design decisions 2 and 3). Kept only in mode `full`, with the shopper's consent
// (the store's Analytics-category tag sets window.OrangeFiltersAnalyticsConsent) and without Global Privacy Control. Otherwise any
// id left from an earlier visit is removed. No cookies. Storage that throws simply means no ids.

export const VISITOR_KEY = 'of_vid';
export const SESSION_KEY = 'of_sid';
const VISITOR_TTL_MS = 395 * 24 * 3600 * 1000; // 13 months
export const SESSION_IDLE_MS = 30 * 60 * 1000;

/** Ids may be kept and sent: mode full, the consent flag, no Global Privacy Control. */
export const idsAllowed = (mode, win) => mode === 'full' && win.OrangeFiltersAnalyticsConsent === true
  && win.navigator?.globalPrivacyControl !== true;

const read = (storage, key) => {
  const value = JSON.parse(storage.getItem(key) || 'null');
  return value && typeof value.id === 'string' && /^[0-9a-f-]{36}$/.test(value.id) ? value : null;
};

/** Removes both ids (consent withdrawn, mode counts). */
export function forgetIds(win) {
  try { win.localStorage.removeItem(VISITOR_KEY); } catch { /* blocked storage keeps nothing anyway */ }
  try { win.sessionStorage.removeItem(SESSION_KEY); } catch { /* same */ }
}

/**
 * The ids for an event at `now`: the visitor id (created when missing or older than 13 months) and the session id (a new one after
 * 30 idle minutes; the time of this event is kept as the session's last). Returns {} when storage fails.
 * @returns {{ vid?: string, sid?: string }}
 */
export function touchIds(win, now, uuid) {
  try {
    let visitor = read(win.localStorage, VISITOR_KEY);
    if (!visitor || !(now - visitor.at < VISITOR_TTL_MS)) {
      visitor = { id: uuid(), at: now };
      win.localStorage.setItem(VISITOR_KEY, JSON.stringify(visitor));
    }
    let session = read(win.sessionStorage, SESSION_KEY);
    if (!session || !(now - session.last <= SESSION_IDLE_MS)) session = { id: uuid(), last: now };
    session.last = now;
    win.sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
    return { vid: visitor.id, sid: session.id };
  } catch {
    return {};
  }
}

/** Random UUID v4 (crypto.randomUUID where the page has it). */
export function uuid4(cryptoObj = globalThis.crypto) {
  if (cryptoObj?.randomUUID) return cryptoObj.randomUUID();
  const b = randomBytes(16, cryptoObj);
  b[6] = (b[6] & 0x0f) | 0x40;
  b[8] = (b[8] & 0x3f) | 0x80;
  return hex(b);
}

/** UUID v7: 48 bits of milliseconds, then random; sorts by time (page views and batches). */
export function uuid7(now, cryptoObj = globalThis.crypto) {
  const b = randomBytes(16, cryptoObj);
  let ms = Math.floor(now);
  for (let i = 5; i >= 0; i--) { b[i] = ms % 256; ms = Math.floor(ms / 256); }
  b[6] = (b[6] & 0x0f) | 0x70;
  b[8] = (b[8] & 0x3f) | 0x80;
  return hex(b);
}

function randomBytes(n, cryptoObj) {
  const b = new Uint8Array(n);
  if (cryptoObj?.getRandomValues) cryptoObj.getRandomValues(b);
  else for (let i = 0; i < n; i++) b[i] = Math.floor(Math.random() * 256);
  return b;
}

const hex = (b) => {
  const h = [...b].map((x) => x.toString(16).padStart(2, '0')).join('');
  return `${h.slice(0, 8)}-${h.slice(8, 12)}-${h.slice(12, 16)}-${h.slice(16, 20)}-${h.slice(20)}`;
};
