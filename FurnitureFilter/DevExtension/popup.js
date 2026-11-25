// The popup: settings (saved as they are typed), the state of the active tab's client, and two buttons.
import { CFG_WARN_LENGTH, cfgParameter, normalizeAddress, normalizeHost, normalizeList, normalizeSettings, parseOverrides } from './rules.js';

const $ = (id) => document.getElementById(id);
const FIELDS = ['devServer', 'backend', 'prodHosts', 'stores', 'overrides'];
let current = normalizeSettings();
let saveTimer = null;

// ---------------------------------------------------------------- settings

function fill(settings) {
  $('enabled').checked = settings.enabled;
  $('devServer').value = settings.devServer;
  $('backend').value = settings.backend;
  $('prodHosts').value = settings.prodHosts.join(', ');
  $('stores').value = settings.stores.join(', ');
  $('feeds-store').checked = settings.feeds === 'store';
  $('feeds-local').checked = settings.feeds === 'local';
  $('overrides').value = settings.overrides;
  renderEnabled(settings.enabled);
  renderOverridesHint();
}

function renderEnabled(on) {
  $('enabled-label').textContent = on ? 'ON' : 'OFF';
  $('badge').toggleAttribute('data-off', !on);
  $('settings').toggleAttribute('data-off', !on);
}

function setError(field, message) {
  const box = $(`${field}-err`);
  if (box) { box.hidden = !message; box.textContent = message || ''; }
  $(field).setAttribute('aria-invalid', message ? 'true' : 'false');
}

function renderOverridesHint() {
  const hint = $('overrides-hint');
  const cfg = cfgParameter($('overrides').value);
  const long = cfg !== null && cfg.length > CFG_WARN_LENGTH;
  hint.hidden = !long;
  hint.textContent = long ? `Переопределения длинные (${cfg.length} знаков в адресе скрипта). Оставьте только нужные поля.` : '';
}

/** Reads the form; a field that is not usable keeps its saved value and shows what is wrong. */
function collect() {
  const next = { ...current };
  next.enabled = $('enabled').checked;
  next.feeds = $('feeds-local').checked ? 'local' : 'store';
  for (const field of ['devServer', 'backend']) {
    const address = normalizeAddress($(field).value);
    if (address) { next[field] = address; setError(field, ''); } else setError(field, 'Нужен адрес вида http://localhost:5173');
  }
  next.prodHosts = normalizeList($('prodHosts').value, normalizeHost);
  next.stores = normalizeList($('stores').value, normalizeHost);
  const overrides = parseOverrides($('overrides').value);
  if (overrides.ok) { next.overrides = $('overrides').value.trim(); setError('overrides', ''); }
  else setError('overrides', `JSON не разбирается: ${overrides.error}. Пока он неверный, действуют прежние переопределения.`);
  renderOverridesHint();
  return next;
}

async function save() {
  const next = collect();
  renderEnabled(next.enabled);
  if (JSON.stringify(next) === JSON.stringify(current)) return;
  current = next;
  await chrome.storage.local.set({ settings: current });
}

function saveSoon(delay = 300) {
  clearTimeout(saveTimer);
  saveTimer = setTimeout(save, delay);
}

// ---------------------------------------------------------------- the tab

async function targetTab() {
  const wanted = Number(new URLSearchParams(location.search).get('tabId'));
  if (wanted) return chrome.tabs.get(wanted);
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  return tab;
}

const isWebPage = (tab) => Boolean(tab && /^https?:\/\//i.test(tab.url || ''));

function readPage() {
  const result = window.OrangeFiltersResult;
  return {
    version: window.OrangeFiltersVersion ?? null,
    hasConfig: Boolean(window.OrangeFiltersConfig),
    result: result ? { kind: result.kind, reason: result.reason, build: result.build, products: result.products, fromCache: result.fromCache } : null,
  };
}

function showStatus(text, kind, details) {
  const line = $('status-line');
  line.textContent = text;
  if (kind) line.dataset.kind = kind; else delete line.dataset.kind;
  $('status-grid').hidden = !details;
  if (!details) return;
  $('st-version').textContent = details.version;
  $('st-kind').textContent = details.kind;
  $('st-build').textContent = details.build;
  $('st-products').textContent = details.products;
  $('st-cache').textContent = details.cache;
}

async function refreshStatus() {
  let tab;
  try { tab = await targetTab(); } catch { return showStatus('Вкладка не найдена.', 'warn'); }
  if (!isWebPage(tab)) return showStatus('Эту вкладку расширение не читает (не http/https).', 'warn');
  let page;
  try {
    [{ result: page }] = await chrome.scripting.executeScript({ target: { tabId: tab.id }, world: 'MAIN', func: readPage });
  } catch { return showStatus('Не удалось прочитать вкладку (страница ещё грузится или закрыта).', 'warn'); }
  if (!page.version) {
    return showStatus(page.hasConfig
      ? 'Конфиг фильтров на странице есть, а клиент не загрузился. Запущен ли dev-сервер?'
      : 'Клиент фильтров на вкладке не найден.', 'warn');
  }
  const r = page.result;
  showStatus('Клиент загружен.', null, {
    version: page.version,
    kind: r ? `${r.kind}${r.reason ? ` (${r.reason})` : ''}` : 'ещё грузит данные',
    build: r?.build ?? '—',
    products: r ? r.products : '—',
    cache: r ? (r.fromCache ? 'да' : 'нет') : '—',
  });
}

// ---------------------------------------------------------------- buttons

let toastTimer = null;
function toast(text, kind) {
  const box = $('toast');
  box.textContent = text;
  if (kind) box.dataset.kind = kind; else delete box.dataset.kind;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { box.textContent = ''; }, 4000);
}

async function clearCacheAndReload() {
  const tab = await targetTab().catch(() => null);
  if (!isWebPage(tab)) return toast('Откройте страницу магазина (http/https).', 'error');
  try {
    await chrome.browsingData.remove({ origins: [new URL(tab.url).origin] }, { indexedDB: true });
    await chrome.tabs.reload(tab.id, { bypassCache: true });
    toast('IndexedDB магазина удалена, вкладка перезагружена.');
  } catch (error) { toast(`Не получилось: ${error.message}`, 'error'); }
}

async function openWithoutFilters() {
  const tab = await targetTab().catch(() => null);
  if (!isWebPage(tab)) return toast('Откройте страницу магазина (http/https).', 'error');
  const url = new URL(tab.url);
  url.searchParams.set('ignore', 'true');
  await chrome.tabs.create({ url: url.toString(), index: tab.index + 1, active: true });
}

// ---------------------------------------------------------------- start

async function init() {
  const { settings } = await chrome.storage.local.get('settings');
  current = normalizeSettings(settings);
  fill(current);
  for (const field of FIELDS) $(field).addEventListener('input', () => saveSoon());
  $('enabled').addEventListener('change', () => saveSoon(0));
  for (const id of ['feeds-store', 'feeds-local']) $(id).addEventListener('change', () => saveSoon(0));
  $('btn-clear').addEventListener('click', clearCacheAndReload);
  $('btn-ignore').addEventListener('click', openWithoutFilters);
  await refreshStatus();
  setInterval(refreshStatus, 2000); // the client may still be loading when the popup opens
}

init();
