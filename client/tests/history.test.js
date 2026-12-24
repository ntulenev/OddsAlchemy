import assert from 'node:assert/strict';
import test from 'node:test';
import { mergeHistory, visibleHistory, outputAge } from '../src/history.js';

const line = { fixture: 1, market: 'Winner', prices: [2, 4, 4], selected: [1] };
const sample = at => ({ ...line, at });

test('overlapping frames keep same-tick changes in delivery order without duplicates', () => {
  const series = new Map();
  mergeHistory(series, { at: 4000, changes: [sample(1000), sample(4000)] });
  const suspended = { ...sample(4000), prices: [], selected: [] };
  const frame = { at: 5000, changes: [sample(4000), suspended, sample(5000)] };
  mergeHistory(series, frame);
  mergeHistory(series, frame);
  assert.deepEqual(series.get('1Winner'), [sample(1000), ...frame.changes]);
  const result = visibleHistory(series, line, 5500, 3);
  assert.equal(result[0].at, 2500);
  assert.deepEqual(result[2].prices, []);
  assert.equal(result.at(-1).at, 5500);
});

test('history retains one predecessor for a flat line across the window', () => {
  const series = new Map();
  mergeHistory(series, { at: 132000, changes: [sample(0), sample(3000), sample(6000)] });
  assert.deepEqual(series.get('1Winner'), [sample(6000)]);
  assert.deepEqual(visibleHistory(series, line, 132000, 120).map(s => s.at), [12000, 132000]);
});

test('age reflects the oldest selected outcome and excludes standby providers', () => {
  const inputs = [
    { id: 1, quotes: [{ source: 900 }, { source: 500 }] },
    { id: 2, quotes: [{ source: 50 }] }
  ];
  assert.equal(outputAge({ ...line, inputs }, 1100), '600 ms');
  assert.equal(outputAge({ ...line, inputs, selected: [] }, 1100), '—');
});
