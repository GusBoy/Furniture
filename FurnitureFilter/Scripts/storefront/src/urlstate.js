// The filter state lives in the page URL, so a filtered category can be shared and reloaded.
//   <facet>=<value> (repeated)   <range>=<min>-<max>   arg=<sort>   pageCount=<page>   q=<keyword of the category box>
import { RANGES } from './config.js';
import { formatRange, parseRange } from './engine/ranges.js';

/** Raw state from a query string; names and values are checked against the data by the caller. */
export function readUrlState(search = window.location.search) {
  const params = new URLSearchParams(search);
  const ranges = {};
  for (const def of RANGES) {
    const range = params.has(def.name) ? parseRange(params.get(def.name)) : null;
    if (range) ranges[def.name] = range;
  }
  const facetParams = new Map();
  for (const [name, value] of params) {
    if (RANGES.some((d) => d.name === name) || ['arg', 'pageCount', 'page', 'q', 'search_query', 'search_query_adv'].includes(name)) continue;
    if (!facetParams.has(name)) facetParams.set(name, new Set());
    facetParams.get(name).add(value);
  }
  return { facetParams, ranges, sort: params.get('arg'), page: Number(params.get('pageCount')) || 1, keyword: (params.get('q') ?? '').trim() };
}

/**
 * Rewrites the filter part of the address bar without a page load. `facetNames` are all facets of the page; `urlValue(facet, value)` turns a
 * selected value into what the address carries (the Category tree writes node names, not node ids).
 */
export function writeUrlState({ selection, ranges, sort, page, keyword = '' }, { facetNames, defaultSort, urlValue = (_facet, value) => value }) {
  const url = new URL(window.location.href);
  url.searchParams.delete('page');
  for (const name of facetNames) {
    url.searchParams.delete(name);
    for (const value of selection.get(name) || []) url.searchParams.append(name, urlValue(name, value));
  }
  for (const def of RANGES) {
    url.searchParams.delete(def.name);
    const range = ranges[def.name];
    if (range) url.searchParams.append(def.name, formatRange(range));
  }
  if (sort && sort !== defaultSort) url.searchParams.set('arg', sort); else url.searchParams.delete('arg');
  if (page > 1) url.searchParams.set('pageCount', page); else url.searchParams.delete('pageCount');
  if (keyword) url.searchParams.set('q', keyword); else url.searchParams.delete('q');
  window.history.replaceState(null, '', url);
}
