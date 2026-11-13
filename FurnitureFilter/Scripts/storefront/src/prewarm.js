// Fills the browser cache with every category in idle time, biggest first, so the next click on the store is instant.
// It runs after the page has its own filters, and only where it is cheap and useful.
import { warmCategories } from '../../../GraphqlAdapter/src/index.js';

const STATE_KEY = 'orangeFilters.warm';
const FRESH_MS = 23 * 60 * 60 * 1000; // the cache keeps a feed for 24 hours: warm again a little before that
const BEAT_MS = 4000;                  // a running warm-up refreshes its lock this often...
const LOCK_MS = 10000;                 // ...and a lock older than this belongs to a page that is gone

const onSlowConnection = () => {
  const c = navigator.connection;
  return Boolean(c && (c.saveData || /^(slow-2g|2g|3g)$/.test(c.effectiveType || '')));
};

// pages with a file extension (cart, account, checkout) are not part of browsing categories; the search page is
const isBrowsingPage = () => !/\.[a-z]+$/i.test(window.location.pathname) || window.location.pathname === '/search.php';

const readState = () => { try { return JSON.parse(window.localStorage.getItem(STATE_KEY) || '{}'); } catch { return {}; } };
const writeState = (patch) => { try { window.localStorage.setItem(STATE_KEY, JSON.stringify({ ...readState(), ...patch })); } catch { /* best effort */ } };

/** One warm-up at a time across tabs. A shopper clicking on to the next page releases the lock as the page goes. */
function claim() {
  const state = readState();
  const now = Date.now();
  if (now - (state.doneAt || 0) < FRESH_MS || now < (state.lockUntil || 0)) return false;
  writeState({ lockUntil: now + LOCK_MS });
  return true;
}

/** Keeps the lock alive while this page warms, and drops it when the page goes (navigation, tab closed). */
function holdLock() {
  const beat = setInterval(() => writeState({ lockUntil: Date.now() + LOCK_MS }), BEAT_MS);
  const lock = { leaving: false };
  const release = () => { clearInterval(beat); writeState({ lockUntil: 0 }); };
  window.addEventListener('pagehide', () => { lock.leaving = true; release(); }, { once: true });
  return { release, lock };
}

/** Starts warming when the browser is idle. `config` is window.OrangeFiltersConfig; `prewarm: false` turns it off. */
export function schedulePrewarm(config, report) {
  if (config.prewarm === false || onSlowConnection() || !isBrowsingPage()) return;
  window.OrangeFiltersWarm = { state: 'scheduled' }; // what the warm-up did on this page, for checking in the console
  const run = () => {
    if (!claim()) { window.OrangeFiltersWarm = { state: 'not claimed' }; return; }
    window.OrangeFiltersWarm = { state: 'running' };
    const { release, lock } = holdLock();
    warmCategories(
      { token: config.token, tokenExpires: config.tokenExpires, endpoint: '/graphql', feedsUrl: config.feedsUrl },
      { report },
      { concurrency: 2, parallel: true, shouldStop: () => lock.leaving }, // finish each category fast: leaving the page cuts a running one short
    ).then((stats) => {
      window.OrangeFiltersWarm = { state: 'finished', ...stats };
      release();
      // interrupted or failing: no "done", so the next page carries on (what is cached is skipped)
      if (!lock.leaving && !stats.stopped && stats.failed === 0) writeState({ doneAt: Date.now() });
    }, release);
  };
  if ('requestIdleCallback' in window) window.requestIdleCallback(run, { timeout: 3000 });
  else setTimeout(run, 2000);
}
