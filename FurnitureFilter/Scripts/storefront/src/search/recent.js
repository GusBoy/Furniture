// The shopper's recent searches (rules.json search.recentSearches), kept in this browser only: never sent anywhere.
// The store is localStorage, or null where the browser refuses it; a refused or broken store is no list, never an error.
export const RECENT_KEY = 'of-recent';
export const RECENT_MAX = 5;
const MAX_LENGTH = 80;

/** The recent phrases, newest first. */
export function recentSearches(store) {
  try {
    const list = JSON.parse(store?.getItem(RECENT_KEY) ?? '[]');
    return Array.isArray(list) ? list.filter((p) => typeof p === 'string' && p.trim()).slice(0, RECENT_MAX) : [];
  } catch {
    return [];
  }
}

/** Puts a phrase first; the same phrase in another case is replaced, not repeated. */
export function rememberSearch(store, phrase) {
  const text = String(phrase ?? '').trim().replace(/\s+/g, ' ').slice(0, MAX_LENGTH);
  if (!text || !store) return;
  const key = text.toLowerCase();
  const list = [text, ...recentSearches(store).filter((p) => p.toLowerCase() !== key)].slice(0, RECENT_MAX);
  try { store.setItem(RECENT_KEY, JSON.stringify(list)); } catch { /* storage full or refused: nothing kept */ }
}
