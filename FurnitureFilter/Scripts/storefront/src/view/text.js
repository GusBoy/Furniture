// The shopper-facing texts (rules.json `texts`, design AD-25): the key is the English text as the client writes it by default, so a key can never
// drift from its text. The merchant's text replaces it; an unknown key is ignored; without texts everything stays in English.
let texts = new Map();

/** Sets the merchant's texts (a Map from parseRules); anything else clears them. */
export function setTexts(map) { texts = map instanceof Map ? map : new Map(); }

/** The merchant's text for this English text, or the English text itself. */
export const t = (english) => (texts.has(english) ? texts.get(english) : english);

/** A text with {name} places (`Showing {shown} of {total}`): the merchant's wording, then each place filled. Values are put in as given. */
export const tf = (english, values) => t(english).replace(/\{(\w+)\}/g, (all, name) => (name in values ? String(values[name]) : all));

const TEXT_ESCAPES = { '&': '&amp;', '<': '&lt;', '>': '&gt;' };
const textEsc = (text) => String(text).replace(/[&<>]/g, (c) => TEXT_ESCAPES[c]);

/**
 * `tf` for HTML text content: the merchant's wording loses its tags (& < > escaped, quotes kept as written), and each
 * value goes in through `escValue` (dom.js esc), so the default English markup stays exactly as it was.
 */
export const th = (english, values, escValue) => textEsc(t(english)).replace(/\{(\w+)\}/g, (all, name) => (name in values ? escValue(values[name]) : all));
