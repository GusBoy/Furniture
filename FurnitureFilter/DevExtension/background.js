// Service worker: keeps the declarativeNetRequest rules equal to buildRules(settings) and marks store tabs with a DEV badge.
// Settings live in chrome.storage.local under "settings" (written by popup.js); rules.js decides what they mean.
import { buildRules, isStoreUrl, normalizeSettings } from './rules.js';

const BADGE_COLOR = '#e2620e';

async function loadSettings() {
  const { settings } = await chrome.storage.local.get('settings');
  return normalizeSettings(settings);
}

/** Dynamic rules := buildRules(settings); every rule present now is removed first, so nothing stale stays. */
export async function applyRules() {
  const settings = await loadSettings();
  const existing = await chrome.declarativeNetRequest.getDynamicRules();
  await chrome.declarativeNetRequest.updateDynamicRules({
    removeRuleIds: existing.map((rule) => rule.id),
    addRules: buildRules(settings),
  });
  return settings;
}

/** DEV on tabs of the stores while the substitutions are on, nothing elsewhere. */
export async function updateBadge(tab, settings) {
  if (!tab || tab.id === undefined || tab.id < 0) return;
  const active = settings.enabled && isStoreUrl(tab.url, settings.stores);
  try {
    await chrome.action.setBadgeText({ tabId: tab.id, text: active ? 'DEV' : '' });
    if (active) await chrome.action.setBadgeBackgroundColor({ tabId: tab.id, color: BADGE_COLOR });
  } catch { /* the tab was closed meanwhile */ }
}

export async function refreshAll() {
  const settings = await applyRules();
  const tabs = await chrome.tabs.query({});
  await Promise.all(tabs.map((tab) => updateBadge(tab, settings)));
}

chrome.runtime.onInstalled.addListener(() => { refreshAll(); });
chrome.runtime.onStartup.addListener(() => { refreshAll(); });
chrome.storage.onChanged.addListener((changes, area) => { if (area === 'local' && changes.settings) refreshAll(); });
chrome.tabs.onUpdated.addListener((tabId, changeInfo, tab) => {
  if (changeInfo.url || changeInfo.status === 'loading' || changeInfo.status === 'complete') loadSettings().then((settings) => updateBadge(tab, settings));
});
chrome.tabs.onActivated.addListener(({ tabId }) => {
  chrome.tabs.get(tabId).then((tab) => loadSettings().then((settings) => updateBadge(tab, settings))).catch(() => {});
});

// the worker may wake up for any of the events above; make sure the rules are right whatever woke it
refreshAll();
