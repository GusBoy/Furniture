// What the filter panel reports to the tracker after each change of its state (track/panel.js). The panel itself is DOM code;
// this is the part that decides which events a change makes, tested without a page.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { reportChange, snapshot, cardPosition } from '../../Scripts/storefront/src/track/panel.js';

function recorder() {
  const calls = [];
  const rec = (name) => (p) => calls.push([name, p]);
  const tracker = {
    filterApply: rec('filterApply'), filterRemove: rec('filterRemove'), filtersClear: rec('filtersClear'),
    rangeApply: rec('rangeApply'), rangeRemove: rec('rangeRemove'), sortChange: rec('sortChange'), keyword: rec('keyword'),
    results: rec('results'),
  };
  return { tracker, calls };
}

const state = ({ selection = {}, ranges = {}, sort = 'featured', keyword = '' } = {}) => ({
  selection: new Map(Object.entries(selection).map(([f, v]) => [f, new Set(v)])), ranges, sort, keyword,
});

test('panel: snapshot is a copy, later changes of the state do not reach it', () => {
  const s = state({ selection: { Color: ['Grey'] }, ranges: { price: { min: '10', max: '' } } });
  const snap = snapshot(s);
  s.selection.get('Color').add('Red');
  s.ranges.width = { min: '1', max: '2' };
  assert.deepEqual([...snap.selection.get('Color')], ['Grey']);
  assert.deepEqual(Object.keys(snap.ranges), ['price']);
});

test('panel: a ticked box is filter_apply with the counts before and after, then the results', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state(), state({ selection: { Color: ['Grey'] } }), { via: 'box', beforeCount: 120, count: 34 });
  assert.deepEqual(calls, [
    ['filterApply', { f: 'Color', val: 'Grey', via: 'box', before: 120, after: 34 }],
    ['results', { count: 34, sel: 'Color=Grey' }],
  ]);
});

test('panel: a removed chip is filter_remove via chip', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state({ selection: { Color: ['Grey', 'Red'] } }), state({ selection: { Color: ['Red'] } }), { via: 'chip', beforeCount: 10, count: 20 });
  assert.deepEqual(calls[0], ['filterRemove', { f: 'Color', val: 'Grey', via: 'chip', after: 20 }]);
});

test('panel: a tree click that picks a parent removes its children and adds the parent, all via tree', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state({ selection: { Category: ['12', '13'] } }), state({ selection: { Category: ['10'] } }), { via: 'tree', beforeCount: 5, count: 40 });
  assert.deepEqual(calls.slice(0, 3).map(([n, p]) => [n, p.val, p.via]), [
    ['filterApply', '10', 'tree'], ['filterRemove', '12', 'tree'], ['filterRemove', '13', 'tree'],
  ]);
});

test('panel: an unticked box after a modal pick is reported as via box, the only remove via the panel has', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state({ selection: { Color: ['Grey'] } }), state(), { via: 'modal', beforeCount: 3, count: 9 });
  assert.equal(calls[0][1].via, 'box');
});

test('panel: Clear all is one filters_clear with how many values and ranges went, not one event per value', () => {
  const { tracker, calls } = recorder();
  const before = state({ selection: { Color: ['Grey', 'Red'], Material: ['Glass'] }, ranges: { price: { min: '10', max: '50' } }, keyword: 'sofa' });
  reportChange(tracker, before, state(), { via: 'clear', beforeCount: 0, count: 200 });
  assert.deepEqual(calls, [['filtersClear', { count: 5, after: 200 }], ['results', { count: 200, sel: '' }]]);
});

test('panel: a range set or changed is range_apply with the chosen ends and the bounds; a range dropped is range_remove', () => {
  const { tracker, calls } = recorder();
  const bounds = { price: { min: 5, max: 900 } };
  reportChange(tracker, state(), state({ ranges: { price: { min: '100', max: '' } } }), { beforeCount: 50, count: 30, bounds });
  assert.deepEqual(calls[0], ['rangeApply', { r: 'price', min: 100, max: undefined, lo: 5, hi: 900, after: 30 }]);
  const second = recorder();
  reportChange(second.tracker, state({ ranges: { price: { min: '100', max: '' } } }), state(), { via: 'chip', beforeCount: 30, count: 50, bounds });
  assert.deepEqual(second.calls[0], ['rangeRemove', { r: 'price', after: 50 }]);
});

test('panel: sort is sort_change from and to, and keeps the results line', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state({ sort: 'featured' }), state({ sort: 'priceasc' }), { beforeCount: 8, count: 8 });
  assert.deepEqual(calls, [['sortChange', { from: 'featured', to: 'priceasc' }], ['results', { count: 8, sel: '' }]]);
});

test('panel: the category keyword goes to the tracker as typed (it masks and waits itself); an emptied keyword is not an event', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state(), state({ keyword: 'grey sofa' }), { beforeCount: 80, count: 4 });
  assert.deepEqual(calls[0], ['keyword', { term: 'grey sofa', after: 4 }]);
  const second = recorder();
  reportChange(second.tracker, state({ keyword: 'grey sofa' }), state(), { via: 'chip', beforeCount: 4, count: 80 });
  assert.deepEqual(second.calls.map(([n]) => n), ['results']);
});

test('panel: a change that changes nothing reports only the results', () => {
  const { tracker, calls } = recorder();
  reportChange(tracker, state({ selection: { Color: ['Grey'] } }), state({ selection: { Color: ['Grey'] } }), { beforeCount: 3, count: 3 });
  assert.deepEqual(calls, [['results', { count: 3, sel: 'Color=Grey' }]]);
});

test('panel: a tracker that throws never stops the panel', () => {
  const tracker = new Proxy({}, { get: () => () => { throw new Error('tracker down'); } });
  assert.doesNotThrow(() => reportChange(tracker, state(), state({ selection: { Color: ['Grey'] } }), { beforeCount: 1, count: 1 }));
});

test('panel: a card position counts from 1 in the whole sorted list, whatever page shows it; unknown cards have none', () => {
  const sorted = [{ ID: 7 }, { ID: 8 }, { ID: 9 }];
  assert.equal(cardPosition(sorted, '9'), 3);
  assert.equal(cardPosition(sorted, 7), 1);
  assert.equal(cardPosition(sorted, 42), undefined);
});
