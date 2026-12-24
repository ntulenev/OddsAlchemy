import assert from 'node:assert/strict';
import test from 'node:test';
import { clock, inputAge, mergeHistory, outputAge, price, visibleHistory } from '../src/history.js';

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

test('a kickoff drops retired lines and keeps existing upcoming odds during quiet ticks', () => {
  const series = new Map();
  const upcoming = { ...line, fixture: 2 };
  const handoff = Date.UTC(2026, 11, 25);
  const previous = { ...upcoming, at: handoff - 1000 };
  mergeHistory(series, { at: previous.at, changes: [sample(previous.at), previous] });
  mergeHistory(series, { at: handoff, fixtures: [{ id: 2 }, { id: 3 }, { id: 4 }], changes: [] });
  assert.equal(series.has('1Winner'), false);
  assert.deepEqual(series.get('2Winner'), [previous]);
  assert.equal(clock(previous.at), '23:59:59');
  assert.equal(clock(handoff), '00:00:00');
});

test('a new or suspended line cannot inherit prices or an age from another fixture', () => {
  const suspended = { ...line, fixture: 4, prices: [], selected: [] };
  const visible = visibleHistory(new Map(), suspended, 2000, 60);
  assert.deepEqual(visible, [{ at: 2000, prices: [], selected: [] }]);
  assert.equal(inputAge({ quotes: [] }, 2000), null);
  assert.equal(price(visible[0].prices[0]), '—');
  const inputs = [{ id: 1, quotes: [{ source: 500 }] }];
  assert.equal(outputAge({ ...line, inputs }, 2000), '1.5 s');
});
