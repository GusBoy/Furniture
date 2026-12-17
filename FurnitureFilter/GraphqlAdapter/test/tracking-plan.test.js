// tracking-plan.json is the contract of the storefront tracker and the ingest service (openspec/changes/filter-analytics, decision 4).
// Checks its shape, and that every scenario of features/storefront-tracker.feature has a test of the same name.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { EVENT_FIELDS } from '../../Scripts/storefront/src/track/events.js';

const read = (rel) => readFileSync(new URL(rel, import.meta.url), 'utf8');
const plan = JSON.parse(read('../../Scripts/storefront/tracking-plan.json'));
const TYPES = new Set(['int', 'number', 'string', 'uuid', 'enum', 'bool', 'array']);

test('tracking-plan.json: форма плана', () => {
  assert.equal(plan.sv, 1);
  for (const group of [plan.batch, plan.common, ...Object.values(plan.events)]) {
    for (const [name, def] of Object.entries(group)) {
      assert.ok(TYPES.has(def.type), `${name}: type ${def.type}`);
      if (def.type === 'string') assert.ok(Number.isInteger(def.max) && def.max > 0, `${name}: max`);
      if (def.type === 'enum') assert.ok(Array.isArray(def.values) && def.values.length > 0, `${name}: values`);
    }
  }
  for (const [name, fields] of Object.entries(plan.events)) {
    assert.match(name, /^[a-z_]+$/);
    for (const k of Object.keys(fields)) assert.equal(plan.common[k], undefined, `${name}.${k} repeats a common field`);
  }
});

test('клиент знает те же события и поля, что и план', () => {
  assert.deepEqual(Object.keys(EVENT_FIELDS).sort(), Object.keys(plan.events).sort());
  for (const [name, fields] of Object.entries(EVENT_FIELDS)) assert.deepEqual([...fields].sort(), Object.keys(plan.events[name]).sort(), name);
});

test('у каждого сценария трекера есть тест с тем же именем', () => {
  const featurePath = new URL('../../../openspec/changes/filter-analytics/features/storefront-tracker.feature', import.meta.url);
  if (!existsSync(featurePath)) return; // the change was archived: its feature files moved with it
  const scenarios = [...readFileSync(featurePath, 'utf8').matchAll(/^\s*Scenario(?: Outline)?:\s*(.+?)\s*$/gm)].map((m) => m[1]);
  const tests = new Set([...read('./storefront-track.test.js').matchAll(/^test\('(.+?)'/gm)].map((m) => m[1]));
  assert.ok(scenarios.length >= 20);
  for (const s of scenarios) assert.ok(tests.has(s), `no test for scenario "${s}"`);
});
