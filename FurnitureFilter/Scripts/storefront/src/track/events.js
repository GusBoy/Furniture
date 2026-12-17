// Events and their fields: the same list as tracking-plan.json (tracking-plan.test.js keeps them equal). Only these fields leave
// the page; anything else a caller passes is dropped here.

export const EVENT_FIELDS = {
  list_view: ['total', 'sel', 'sort', 'mode'],
  filter_apply: ['f', 'val', 'via', 'before', 'after'],
  filter_remove: ['f', 'val', 'via', 'after', 'held_ms'],
  filters_clear: ['count', 'after'],
  range_apply: ['r', 'min', 'max', 'lo', 'hi', 'after'],
  range_remove: ['r', 'after'],
  sort_change: ['from', 'to'],
  keyword: ['term', 'after'],
  zero_results: ['sel', 'last'],
  more_products: ['page', 'shown'],
  page_change: ['page', 'shown'],
  facet_more: ['f'],
  facet_search: ['f', 'len'],
  product_click: ['pid', 'pos', 'sel', 'page'],
  search: ['term', 'results', 'corrected'],
  suggest_pick: ['pid', 'term', 'pos'],
  list_leave: ['ms', 'sel', 'clicked'],
};

/** Typed search text as sent: e-mail addresses and runs of 6+ digits replaced, spaces collapsed, at most 100 characters. */
export const maskTerm = (text) => String(text ?? '')
  .replace(/[^\s@]+@[^\s@]+\.[^\s@]+/g, '[email]')
  .replace(/\d[\d\s-]{4,}\d/g, (m) => (m.replace(/\D/g, '').length >= 6 ? '[number]' : m))
  .replace(/\s+/g, ' ')
  .trim()
  .slice(0, 100);

const SEL_MAX = 1000;

/** The whole selection as one line: `facet=value|facet=value|price=100-500`, cut to 1000 characters with a mark. */
export function selString(selection, ranges = {}) {
  const parts = [];
  for (const [facet, values] of selection || []) for (const value of values) parts.push(`${facet}=${value}`);
  for (const [name, r] of Object.entries(ranges || {})) if (r) parts.push(`${name}=${r.min}-${r.max}`);
  const line = parts.join('|');
  return line.length > SEL_MAX ? `${line.slice(0, SEL_MAX - 1)}…` : line;
}

/** Only the planned fields of `name`, without undefined ones. */
export function pickFields(name, props) {
  const out = {};
  for (const k of EVENT_FIELDS[name] || []) if (props[k] !== undefined && props[k] !== null) out[k] = props[k];
  return out;
}
