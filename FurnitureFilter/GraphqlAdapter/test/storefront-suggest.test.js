// The "did you mean" dictionary (Scripts/storefront/src/search/suggest.js): spec storefront-search, "An empty search is retried with corrected words".
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { buildVocabulary, correctPhrase, distance } from '../../Scripts/storefront/src/search/suggest.js';

const product = (ID, Name, extra = {}, fields = {}) => ({
  ID, Name, Sku: `SKU-${ID}`, BrandName: 'Acme', Category: 'Living Room', CategoryUrl: '/living-room/',
  CustomField: Object.entries(fields).map(([n, Value]) => ({ Name: n, Value })), ...extra,
});

const catalog = [
  product(1, 'Oak Dresser', { Category: 'Dressers', CategoryUrl: '/bedroom/dressers/' }, { Color: 'Brown' }),
  product(2, 'Gray Nightstand', { Category: 'Nightstands', CategoryUrl: '/bedroom/nightstands/' }, { Color: 'Gray' }),
  product(3, 'Gray Recliner', {}, { Color: 'Gray', Material: 'Fabric' }),
  product(4, 'Leather Recliner', {}, { Color: 'Black' }),
  product(5, 'Modular Sectional', { Sku: 'B742-31' }, { Color: 'Gray' }),
];
const vocabulary = buildVocabulary(catalog);

test('the vocabulary holds the words of name, brand, category and facets with the number of products that have them', () => {
  assert.equal(vocabulary.get('recliner'), 2);
  assert.equal(vocabulary.get('gray'), 3); // name or color, a product counts once
  assert.ok(vocabulary.has('acme'));
  assert.ok(vocabulary.has('fabric'));
  assert.ok(vocabulary.has('nightstands'));
  assert.ok(!vocabulary.has('b742-31'), 'the SKU is not a word');
});

test('the vocabulary skips what is not a product', () => {
  assert.equal(buildVocabulary(null).size, 0);
  assert.ok(buildVocabulary([null, 5, product(1, 'Chair')]).has('chair'));
});

test('distance counts a swap of neighbours as one edit', () => {
  assert.equal(distance('dresser', 'dresser'), 0);
  assert.equal(distance('dersser', 'dresser'), 1);
  assert.equal(distance('drser', 'dresser'), 2);
  assert.equal(distance('abcdef', 'uvwxyz', 2), 3, 'above the limit the answer is limit + 1');
});

test('two typos in a short word', () => assert.equal(correctPhrase('drser', vocabulary), 'dresser'));
test('three edits in a long word', () => assert.equal(correctPhrase('nitestand', vocabulary), 'nightstand'));
test('only the misspelt word of a phrase changes', () => assert.equal(correctPhrase('gray reclnr', vocabulary), 'gray recliner'));

test('nothing close: the phrase stays as it was', () => assert.equal(correctPhrase('zzqx', vocabulary), 'zzqx'));

test('a word the catalog has does not change, and the phrase comes back untouched', () => {
  assert.equal(correctPhrase('Gray  Recliner', vocabulary), 'Gray  Recliner');
});

test('short words, stop words, SKUs and the beginning of the last word are left alone', () => {
  assert.equal(correctPhrase('tv', vocabulary), 'tv');
  assert.equal(correctPhrase('the', vocabulary), 'the');
  assert.equal(correctPhrase('b742', vocabulary), 'b742');
  assert.equal(correctPhrase('b742-31', vocabulary), 'b742-31');
  assert.equal(correctPhrase('gray recl', vocabulary), 'gray recl', 'an unfinished last word');
});

test('the earlier words are typed out: an unfinished word that is not last is corrected', () => {
  assert.equal(correctPhrase('drser gray', vocabulary), 'dresser gray');
});

test('of two candidates at the same distance the more frequent wins', () => {
  const rare = buildVocabulary([product(1, 'Bead Lamp'), product(2, 'Bear Rug'), product(3, 'Bear Mat'), product(4, 'Bear Pad')]);
  assert.equal(correctPhrase('beaf', rare), 'bear');
  const swapped = buildVocabulary([product(1, 'Bead Lamp'), product(2, 'Bead Rug'), product(3, 'Bead Mat'), product(4, 'Bear Pad')]);
  assert.equal(correctPhrase('beaf', swapped), 'bead');
});

test('a nearer word beats a more frequent one', () => {
  const v = buildVocabulary([product(1, 'Bench'), product(2, 'Bed'), product(3, 'Bed Set'), product(4, 'Bed Frame')]);
  assert.equal(correctPhrase('bend', v), 'bed', 'one edit (bed) is nearer than one edit (bench needs two)');
});

test('an empty vocabulary or phrase changes nothing', () => {
  assert.equal(correctPhrase('drser', new Map()), 'drser');
  assert.equal(correctPhrase('', vocabulary), '');
  assert.equal(correctPhrase(undefined, vocabulary), '');
});
