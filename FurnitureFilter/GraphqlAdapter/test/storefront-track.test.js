// Storefront event tracker (src/track), spec openspec/changes/filter-analytics: every test name is a scenario of
// features/storefront-tracker.feature, word for word (design, decision 16); tracking-plan.test.js checks that none is missing.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { analyticsFromConfig } from '../../Scripts/storefront/src/config.js';
import { startTracking, NOOP } from '../../Scripts/storefront/src/track/index.js';
import { maskTerm, selString } from '../../Scripts/storefront/src/track/events.js';

const plan = JSON.parse(readFileSync(new URL('../../Scripts/storefront/tracking-plan.json', import.meta.url), 'utf8'));
const ENDPOINT = 'https://events.example.test/e';

class MemoryStorage {
  constructor(throws = false) { this.map = new Map(); this.throws = throws; }
  getItem(k) { if (this.throws) throw new Error('denied'); return this.map.has(k) ? this.map.get(k) : null; }
  setItem(k, v) { if (this.throws) throw new Error('denied'); this.map.set(k, String(v)); }
  removeItem(k) { if (this.throws) throw new Error('denied'); this.map.delete(k); }
  has(k) { return this.map.has(k); }
}

/** A fake clock: timers run only when the test moves the time. */
function fakeClock(start = 1_800_000_000_000) {
  let now = start;
  let nextId = 1;
  const timers = new Map();
  return {
    now: () => now,
    setTimeout: (fn, ms) => { const id = nextId++; timers.set(id, { fn, at: now + ms }); return id; },
    clearTimeout: (id) => { timers.delete(id); },
    advance(ms) {
      const until = now + ms;
      for (;;) {
        const due = [...timers.entries()].filter(([, t]) => t.at <= until).sort((a, b) => a[1].at - b[1].at)[0];
        if (!due) break;
        timers.delete(due[0]);
        now = due[1].at;
        due[1].fn();
      }
      now = until;
    },
  };
}

/** A fake page: records what the tracker sends and which listeners it adds. */
function fakePage({
  consent = false, gpc = false, webdriver = false, href = 'https://store.example.com/sofas/', local, session,
  beaconThrows = false, fetchThrows = false,
} = {}) {
  const sent = [];
  const listeners = {};
  const docListeners = {};
  const win = {
    location: { href },
    localStorage: local || new MemoryStorage(),
    sessionStorage: session || new MemoryStorage(),
    navigator: {
      webdriver,
      globalPrivacyControl: gpc,
      sendBeacon(url, blob) {
        if (beaconThrows) throw new Error('beacon blocked');
        sent.push({ url, blob, via: 'beacon' });
        return true;
      },
    },
    fetch(url, init) {
      if (fetchThrows) throw new Error('fetch blocked');
      sent.push({ url, body: init.body, via: 'fetch' });
      return Promise.resolve({});
    },
    addEventListener(type, fn) { (listeners[type] ||= []).push(fn); },
    document: {
      visibilityState: 'visible',
      addEventListener(type, fn) { (docListeners[type] ||= []).push(fn); },
    },
  };
  if (consent) win.OrangeFiltersAnalyticsConsent = true;
  return {
    win,
    sent,
    hide() { win.document.visibilityState = 'hidden'; (docListeners.visibilitychange || []).forEach((fn) => fn()); },
    async batches() {
      return Promise.all(sent.map(async (s) => ({ ...JSON.parse(s.blob ? await s.blob.text() : s.body), type: s.blob?.type, via: s.via })));
    },
  };
}

const pageConfig = (analytics, extra = {}) => ({ On: true, ...(analytics === undefined ? {} : { analytics }), ...extra });
const counts = (extra = {}) => ({ mode: 'counts', key: 'k-orange5', endpoint: ENDPOINT, ...extra });
const full = (extra = {}) => counts({ mode: 'full', ...extra });

function track(page, analytics, { clock = fakeClock(), random = () => 0.1, report = () => {}, extra } = {}) {
  const tracker = startTracking(pageConfig(analytics, extra), {
    win: page.win, now: clock.now, setTimeout: clock.setTimeout, clearTimeout: clock.clearTimeout, random, report,
    page: { type: 'category', categoryId: 23, version: '1.12.0', build: 'b1' },
  });
  return { tracker, clock };
}

const pickGrey = (tracker, after = 34) => tracker.filterApply({ f: 'Color', val: 'Grey', via: 'box', before: 90, after });

// ---- config and when nothing is collected

test('Старый конфиг без analytics', async () => {
  const page = fakePage({ consent: true });
  const { tracker, clock } = track(page, undefined);
  assert.equal(tracker, NOOP);
  pickGrey(tracker);
  clock.advance(10_000);
  page.hide();
  assert.equal(page.sent.length, 0);
  for (const k of ['of_vid', 'of_sid']) {
    assert.equal(page.win.localStorage.has(k), false);
    assert.equal(page.win.sessionStorage.has(k), false);
  }
});

test('Ничего не собирается', () => {
  const cases = {
    'On = false': { extra: { On: false } },
    'navigator.webdriver = true': { page: { webdriver: true } },
    'ignore=true в адресе': { page: { href: 'https://store.example.com/sofas/?ignore=true' } },
    'пустым analytics.key': { analytics: counts({ key: '' }) },
  };
  for (const [condition, c] of Object.entries(cases)) {
    const page = fakePage({ consent: true, ...c.page });
    const { tracker, clock } = track(page, c.analytics || counts(), { extra: c.extra });
    pickGrey(tracker);
    clock.advance(10_000);
    page.hide();
    assert.equal(page.sent.length, 0, condition);
  }
});

test('analytics в конфиге: неверные значения выключают сбор', () => {
  assert.deepEqual(analyticsFromConfig({}), { mode: 'off', key: '', endpoint: '', sample: 1 });
  assert.equal(analyticsFromConfig({ analytics: { mode: 'all', key: 'k', endpoint: ENDPOINT } }).mode, 'off');
  assert.equal(analyticsFromConfig({ analytics: { mode: 'counts', key: 'k', endpoint: 'http://events.example.test/e' } }).mode, 'off', 'https only');
  assert.equal(analyticsFromConfig({ analytics: { mode: 'counts', key: 'k', endpoint: ENDPOINT, sample: 2 } }).sample, 1);
  assert.equal(analyticsFromConfig({ analytics: { mode: 'counts', key: 'k', endpoint: ENDPOINT, sample: 0.25 } }).sample, 0.25);
  assert.equal(analyticsFromConfig({ analytics: { mode: 'counts', key: 'k', endpoint: ENDPOINT, sample: 'x' } }).sample, 1);
});

// ---- ids and consent

test('Режим counts без ID', async () => {
  const page = fakePage({ consent: true });
  const { tracker } = track(page, counts());
  pickGrey(tracker);
  page.hide();
  const [batch] = await page.batches();
  assert.equal(batch.vid, undefined);
  assert.equal(batch.sid, undefined);
  assert.equal(page.win.localStorage.has('of_vid'), false);
  assert.equal(page.win.sessionStorage.has('of_sid'), false);
});

test('Режим full без согласия', async () => {
  const page = fakePage({ consent: false });
  const { tracker } = track(page, full());
  pickGrey(tracker);
  page.hide();
  const [batch] = await page.batches();
  assert.equal(batch.vid, undefined);
  assert.equal(batch.sid, undefined);
});

test('Режим full с согласием', async () => {
  const local = new MemoryStorage();
  const session = new MemoryStorage();
  const first = fakePage({ consent: true, local, session });
  const { tracker } = track(first, full());
  pickGrey(tracker);
  first.hide();
  const [batch] = await first.batches();
  assert.match(batch.vid, /^[0-9a-f-]{36}$/);
  assert.match(batch.sid, /^[0-9a-f-]{36}$/);

  const next = fakePage({ consent: true, local, session });
  const again = track(next, full()).tracker;
  pickGrey(again);
  next.hide();
  const [second] = await next.batches();
  assert.equal(second.vid, batch.vid);
  assert.notEqual(second.pv, batch.pv, 'a new page view');
});

test('Отзыв согласия', async () => {
  const local = new MemoryStorage();
  const session = new MemoryStorage();
  local.setItem('of_vid', JSON.stringify({ id: '0190d5a4-0000-4000-8000-000000000001', at: 1_799_000_000_000 }));
  session.setItem('of_sid', JSON.stringify({ id: '0190d5a4-0000-4000-8000-000000000002', last: 1_799_999_999_000 }));
  const page = fakePage({ consent: false, local, session });
  const { tracker } = track(page, full());
  tracker.listView({ total: 90, sel: '', sort: 'featured', mode: 'pages' });
  assert.equal(local.has('of_vid'), false);
  assert.equal(session.has('of_sid'), false);
  page.hide();
  for (const batch of await page.batches()) assert.equal(batch.vid, undefined);
});

test('Global Privacy Control', async () => {
  const page = fakePage({ consent: true, gpc: true });
  const { tracker } = track(page, full());
  pickGrey(tracker);
  page.hide();
  const [batch] = await page.batches();
  assert.equal(batch.vid, undefined);
  assert.equal(batch.sid, undefined);
});

test('Сессия истекает через 30 минут', async () => {
  const clock = fakeClock();
  const session = new MemoryStorage();
  const old = '0190d5a4-0000-4000-8000-0000000000aa';
  session.setItem('of_sid', JSON.stringify({ id: old, last: clock.now() - 31 * 60_000 }));
  const page = fakePage({ consent: true, session });
  const { tracker } = track(page, full(), { clock });
  pickGrey(tracker);
  page.hide();
  const [batch] = await page.batches();
  assert.match(batch.sid, /^[0-9a-f-]{36}$/);
  assert.notEqual(batch.sid, old);
});

test('Хранилище бросает исключение', async () => {
  const page = fakePage({ consent: true, local: new MemoryStorage(true), session: new MemoryStorage(true) });
  const { tracker } = track(page, full());
  assert.doesNotThrow(() => pickGrey(tracker));
  page.hide();
  const [batch] = await page.batches();
  assert.equal(batch.vid, undefined);
  assert.equal(batch.e[0].n, 'filter_apply');
});

// ---- events

test('Выбор и снятие фильтра', async () => {
  const page = fakePage();
  const { tracker, clock } = track(page, counts());
  pickGrey(tracker, 34);
  clock.advance(4000);
  tracker.filterRemove({ f: 'Color', val: 'Grey', via: 'chip', after: 90 });
  page.hide();
  const events = (await page.batches()).flatMap((b) => b.e);
  const apply = events.find((e) => e.n === 'filter_apply');
  assert.deepEqual({ f: apply.f, val: apply.val, via: apply.via, after: apply.after }, { f: 'Color', val: 'Grey', via: 'box', after: 34 });
  const remove = events.find((e) => e.n === 'filter_remove');
  assert.equal(remove.via, 'chip');
  assert.ok(Math.abs(remove.held_ms - 4000) < 100, `held_ms ${remove.held_ms}`);
});

test('Тупик', async () => {
  const page = fakePage();
  const { tracker } = track(page, counts());
  pickGrey(tracker, 3);
  tracker.results({ count: 3, sel: 'Color=Grey' });
  tracker.filterApply({ f: 'Material', val: 'Glass', via: 'box', before: 3, after: 0 });
  tracker.results({ count: 0, sel: 'Color=Grey|Material=Glass' });
  page.hide();
  const zero = (await page.batches()).flatMap((b) => b.e).filter((e) => e.n === 'zero_results');
  assert.equal(zero.length, 1);
  assert.equal(zero[0].sel, 'Color=Grey|Material=Glass');
  assert.equal(zero[0].last, 'filter_apply');
});

test('Переход в товар', async () => {
  const page = fakePage();
  const { tracker } = track(page, counts());
  pickGrey(tracker);
  tracker.productClick({ pid: 512, pos: 5, sel: 'Color=Grey', page: 1 });
  // sent at once: the browser is about to leave the page
  const batches = await page.batches();
  const click = batches.flatMap((b) => b.e).find((e) => e.n === 'product_click');
  assert.ok(click, 'sent before the page is hidden');
  assert.equal(click.pos, 5);
  assert.equal(click.sel, 'Color=Grey');
});

test('Маскировка поиска', async () => {
  assert.equal(maskTerm('john@example.com sofa 1234567'), '[email] sofa [number]');
  assert.equal(maskTerm('  sofa   12345 '), 'sofa 12345', 'five digits are a model number, not masked');
  assert.equal(maskTerm('x'.repeat(150)).length, 100);
  const page = fakePage();
  const { tracker } = track(page, counts());
  tracker.search({ term: 'john@example.com sofa 1234567', results: 4 });
  page.hide();
  const search = (await page.batches()).flatMap((b) => b.e).find((e) => e.n === 'search');
  assert.equal(search.term, '[email] sofa [number]');
});

test('Поиск внутри фасета без текста', async () => {
  const page = fakePage();
  const { tracker, clock } = track(page, counts());
  tracker.facetSearch({ f: 'Color', text: 'g' });
  tracker.facetSearch({ f: 'Color', text: 'gr' });
  tracker.facetSearch({ f: 'Color', text: 'gre' });
  clock.advance(1500);
  page.hide();
  const batches = await page.batches();
  const found = batches.flatMap((b) => b.e).filter((e) => e.n === 'facet_search');
  assert.equal(found.length, 1);
  assert.equal(found[0].f, 'Color');
  assert.equal(found[0].len, 3);
  assert.equal(JSON.stringify(batches).includes('gre'), false);
});

// ---- sending

test('Пачки по 20 событиям', async () => {
  const page = fakePage();
  const { tracker, clock } = track(page, counts());
  for (let i = 0; i < 21; i++) tracker.facetMore({ f: `F${i}` });
  assert.equal(page.sent.length, 1);
  assert.equal((await page.batches())[0].e.length, 20);
  clock.advance(4999);
  assert.equal(page.sent.length, 1);
  clock.advance(1);
  assert.equal(page.sent.length, 2);
  assert.equal((await page.batches())[1].e.length, 1);
});

test('Уход со страницы', async () => {
  const page = fakePage();
  const { tracker, clock } = track(page, counts());
  tracker.listView({ total: 90, sel: '', sort: 'featured', mode: 'pages' });
  pickGrey(tracker);
  clock.advance(2000);
  page.hide();
  assert.equal(page.sent.length, 1);
  const [batch] = await page.batches();
  assert.equal(batch.via, 'beacon');
  assert.equal(batch.type, 'text/plain');
  assert.deepEqual(batch.e.map((e) => e.n), ['list_view', 'filter_apply', 'list_leave']);
  const leave = batch.e[2];
  assert.equal(leave.ms, 2000);
  assert.equal(leave.clicked, false);
});

test('Разные пачки, уникальные номера', async () => {
  const page = fakePage();
  const { tracker, clock } = track(page, counts());
  pickGrey(tracker);
  clock.advance(5000);
  tracker.filterRemove({ f: 'Color', val: 'Grey', via: 'box', after: 90 });
  page.hide();
  const batches = await page.batches();
  assert.equal(batches.length, 2);
  assert.notEqual(batches[0].bid, batches[1].bid);
  assert.equal(batches[0].pv, batches[1].pv);
  const q = batches.flatMap((b) => b.e.map((e) => e.q));
  assert.equal(new Set(q).size, q.length);
});

test('Выборка раз на сессию', async () => {
  for (const r of [0.2, 0.7]) {
    let calls = 0;
    const page = fakePage();
    const { tracker, clock } = track(page, counts({ sample: 0.5 }), { random: () => { calls += 1; return r; } });
    for (let i = 0; i < 30; i++) { tracker.facetMore({ f: `F${i}` }); clock.advance(100); }
    page.hide();
    const sentEvents = (await page.batches()).flatMap((b) => b.e).filter((e) => e.n === 'facet_more').length;
    assert.ok(sentEvents === 30 || sentEvents === 0, `${sentEvents}`);
    assert.equal(sentEvents, r < 0.5 ? 30 : 0);
    assert.ok(calls <= 1, 'decided once');
  }
});

test('Приём недоступен', () => {
  const page = fakePage({ beaconThrows: true, fetchThrows: true });
  const reports = [];
  const { tracker, clock } = track(page, counts(), { report: (e) => reports.push(e) });
  assert.doesNotThrow(() => {
    for (let i = 0; i < 30; i++) {
      pickGrey(tracker);
      tracker.filterRemove({ f: 'Color', val: 'Grey', via: 'box', after: 90 });
    }
    clock.advance(10_000);
    page.hide();
  });
  assert.ok(reports.length <= 1, `${reports.length} reports`);
});

test('Только события из плана', async () => {
  const page = fakePage({ consent: true });
  const { tracker, clock } = track(page, full());
  tracker.listView({ total: 90, sel: '', sort: 'featured', mode: 'pages' });
  pickGrey(tracker);
  tracker.results({ count: 34, sel: 'Color=Grey' });
  tracker.filterRemove({ f: 'Color', val: 'Grey', via: 'chip', after: 90 });
  tracker.filtersClear({ count: 2, after: 90 });
  tracker.rangeApply({ r: 'price', min: 0, max: 2000, lo: 100, hi: 500, after: 12 });
  tracker.rangeRemove({ r: 'price', after: 90 });
  tracker.sortChange({ from: 'featured', to: 'priceasc' });
  tracker.keyword({ term: 'grey sofa', after: 3 });
  clock.advance(1500);
  tracker.results({ count: 0, sel: 'Color=Grey' });
  tracker.moreProducts({ page: 2, shown: 24 });
  tracker.pageChange({ page: 3, shown: 12 });
  tracker.facetMore({ f: 'Color' });
  tracker.facetSearch({ f: 'Color', text: 'gr' });
  clock.advance(1500);
  tracker.search({ term: 'sofa', results: 12, corrected: 'sofas' });
  tracker.suggestPick({ pid: 7, pos: 1 });
  tracker.suggestPick({ term: 'grey sofa', pos: 2 });
  tracker.productClick({ pid: 512, pos: 5, sel: 'Color=Grey', page: 1 });
  page.hide();
  const batches = await page.batches();
  const names = new Set();
  for (const batch of batches) {
    for (const k of Object.keys(batch)) if (k !== 'type' && k !== 'via') assert.ok(plan.batch[k], `batch field ${k}`);
    assert.equal(batch.sv, plan.sv);
    for (const e of batch.e) {
      assert.ok(plan.events[e.n], `event ${e.n}`);
      names.add(e.n);
      for (const k of Object.keys(e)) assert.ok(plan.common[k] || plan.events[e.n][k], `${e.n}.${k}`);
      for (const [k, def] of Object.entries(plan.common)) if (def.required) assert.notEqual(e[k], undefined, `${e.n}.${k} required`);
    }
  }
  assert.deepEqual([...names].sort(), Object.keys(plan.events).sort(), 'every planned event is reachable');
});

// ---- helpers

test('sel: выбор одной строкой, до 1000 символов', () => {
  const selection = new Map([['Color', new Set(['Grey', 'Blue'])], ['Material', new Set(['Glass'])]]);
  assert.equal(selString(selection, { price: { min: 100, max: 500 } }), 'Color=Grey|Color=Blue|Material=Glass|price=100-500');
  const long = new Map([['Color', new Set(Array.from({ length: 200 }, (_, i) => `Value number ${i}`))]]);
  const cut = selString(long, {});
  assert.equal(cut.length, 1000);
  assert.ok(cut.endsWith('…'));
});
