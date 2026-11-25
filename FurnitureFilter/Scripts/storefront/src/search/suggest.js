// "Did you mean": the words of the catalog and the nearest of them to a word nobody has (spec storefront-search, "An empty search
// is retried with corrected words"). Used only when a search found nothing: a tolerance of 2-3 typos over the whole index would
// turn ordinary queries into noise, so the correction works on its own dictionary and only on words the catalog does not contain.
import MiniSearch from '../../../../GraphqlAdapter/src/minisearch.js';
import { STOP_WORDS } from '../config.js';
import { fieldOf } from './index.js';

/** A word shorter than this is never corrected (`tv`, `xl`): too many words are two edits away from it. */
export const CORRECT_MIN_LENGTH = 3;
/** Edits forgiven in a word of up to SHORT_WORD letters, and in a longer one. */
export const SHORT_WORD = 7;
export const EDITS_SHORT = 2;
export const EDITS_LONG = 3;

const split = MiniSearch.getDefault('tokenize');
// the fields whose words a shopper types: not the SKU (one opaque token)
const VOCABULARY_FIELDS = ['name', 'brand', 'category', 'facets'];

/**
 * @param {object[]} products   the file's products
 * @returns {Map<string, number>} word (lower case) -> number of products that have it
 */
export function buildVocabulary(products) {
  const vocabulary = new Map();
  for (const product of Array.isArray(products) ? products : []) {
    if (!product || typeof product !== 'object') continue;
    const own = new Set();
    for (const field of VOCABULARY_FIELDS) {
      for (const word of split(fieldOf(product, field), field)) {
        const w = String(word).toLowerCase();
        if (w) own.add(w);
      }
    }
    for (const w of own) vocabulary.set(w, (vocabulary.get(w) || 0) + 1);
  }
  return vocabulary;
}

/** Damerau-Levenshtein distance (adjacent swap counts as one edit); stops early and answers `limit + 1` once it is above `limit`. */
export function distance(a, b, limit = Infinity) {
  if (a === b) return 0;
  if (Math.abs(a.length - b.length) > limit) return limit + 1;
  let beforePrevious = null;
  let previousSmallest = 0; // a swap looks two rows back, so the cut waits for two rows above the limit
  let previous = Array.from({ length: b.length + 1 }, (_, j) => j);
  for (let i = 1; i <= a.length; i++) {
    const row = [i];
    let smallest = i;
    for (let j = 1; j <= b.length; j++) {
      const cost = a[i - 1] === b[j - 1] ? 0 : 1;
      let value = Math.min(previous[j] + 1, row[j - 1] + 1, previous[j - 1] + cost);
      if (i > 1 && j > 1 && a[i - 1] === b[j - 2] && a[i - 2] === b[j - 1]) value = Math.min(value, beforePrevious[j - 2] + 1);
      row.push(value);
      if (value < smallest) smallest = value;
    }
    if (smallest > limit && previousSmallest > limit) return limit + 1;
    previousSmallest = smallest;
    beforePrevious = previous;
    previous = row;
  }
  return previous[b.length];
}

const editsFor = (word) => (word.length <= SHORT_WORD ? EDITS_SHORT : EDITS_LONG);

/** The nearest word of the vocabulary within the allowed edits; the more frequent wins a tie in distance, then the earlier in the alphabet. */
function nearest(word, vocabulary) {
  const limit = editsFor(word);
  let best = null;
  for (const [candidate, count] of vocabulary) {
    const d = distance(word, candidate, limit);
    if (d > limit) continue;
    if (!best || d < best.d || (d === best.d && (count > best.count || (count === best.count && candidate < best.word)))) best = { word: candidate, d, count };
  }
  return best ? best.word : null;
}

/**
 * Replaces every word of the phrase that the catalog does not have by its nearest word. Left alone: stop words, words shorter than
 * CORRECT_MIN_LENGTH, words with a digit or other than letters (SKUs, `b742-31`), words the catalog has, the last word when it begins
 * a word of the catalog (it may be unfinished), and words with nothing near.
 * @param {string} phrase
 * @param {Map<string, number>} vocabulary   from buildVocabulary
 * @returns {string} the corrected phrase (words in lower case, single spaces), or `phrase` itself when no word changed
 */
export function correctPhrase(phrase, vocabulary) {
  const original = String(phrase ?? '');
  const tokens = original.split(/[\s,]+/).filter(Boolean);
  let changed = false;
  const corrected = tokens.map((token, i) => {
    const word = token.toLowerCase();
    if (word.length < CORRECT_MIN_LENGTH || STOP_WORDS.has(word) || !/^\p{L}+$/u.test(word) || vocabulary.has(word)) return word;
    if (i === tokens.length - 1) {
      for (const candidate of vocabulary.keys()) if (candidate.startsWith(word)) return word;
    }
    const fixed = nearest(word, vocabulary);
    if (fixed === null) return word;
    changed = true;
    return fixed;
  });
  return changed ? corrected.join(' ') : original;
}
