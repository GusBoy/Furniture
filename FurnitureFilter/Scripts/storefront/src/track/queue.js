// Batches events and sends them (design, decision 6): at 20 events at once, otherwise 5 s after the first unsent one, and
// everything at once when the page is hidden. sendBeacon with a text/plain body (no CORS preflight), fetch keepalive if the
// beacon is refused. Each batch has its own id (bid) so the ingest can drop a batch that arrives twice. Nothing here throws.

export const BATCH_MAX = 20;
export const BATCH_DELAY_MS = 5000;

/**
 * @param {{ endpoint: string, win: object, setTimeout: Function, clearTimeout: Function, header: () => object, onError: (e: Error) => void }} o
 *   header(): the batch fields at the moment of sending (sv, k, pv, bid, and vid/sid when allowed)
 */
export function createQueue({ endpoint, win, setTimeout, clearTimeout, header, onError }) {
  let events = [];
  let timer = null;

  function send(body) {
    try {
      const nav = win.navigator;
      if (nav && typeof nav.sendBeacon === 'function' && nav.sendBeacon(endpoint, new Blob([body], { type: 'text/plain' }))) return;
    } catch (e) { onError(e); }
    try {
      const p = win.fetch(endpoint, { method: 'POST', body, keepalive: true, mode: 'no-cors', credentials: 'omit', headers: { 'Content-Type': 'text/plain' } });
      if (p && typeof p.catch === 'function') p.catch(onError);
    } catch (e) { onError(e); }
  }

  function flush() {
    if (timer !== null) { clearTimeout(timer); timer = null; }
    if (events.length === 0) return;
    const e = events;
    events = [];
    let body;
    try { body = JSON.stringify({ ...header(), e }); } catch (err) { onError(err); return; }
    send(body);
  }

  function push(event) {
    events.push(event);
    if (events.length >= BATCH_MAX) flush();
    else if (timer === null) timer = setTimeout(() => { timer = null; flush(); }, BATCH_DELAY_MS);
  }

  return { push, flush };
}
