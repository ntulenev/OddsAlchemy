import assert from 'node:assert/strict';
import test from 'node:test';
import { calculation, impliedTotal } from '../src/calculation.js';

const feeds = [{ id: 1, name: 'Atlas' }, { id: 2, name: 'Beacon' }, { id: 3, name: 'Cascade' }];
const sources = [{ id: 3, weight: 90 }, { id: 1, weight: 3 }, { id: 2, weight: 1 }];
const quotes = (...odds) => odds.map((value, outcome) => ({ outcome, odds: value }));

test('blend normalizes each book, matches outcomes by ID and excludes rejected weights', () => {
  const inputs = [
    { id: 1, quotes: quotes(2, 4, 4).reverse() },
    { id: 2, quotes: quotes(3.2, 1.6, 3.2) },
    { id: 3, quotes: [], exclusion: 'Awaiting refresh' }
  ];
  const line = { inputs, selected: [1, 2], prices: [2.20, 3.08, 3.85], reason: 'Two eligible feeds' };
  const rule = { strategy: 'Blend', marginPercent: 4, sources };
  const fairPrices = [16 / 7, 3.2, 4];
  const trace = { steps: [{ rule }], fairPrices, beforeRounding: fairPrices.map(p => p / 1.04) };

  assert.equal(impliedTotal(inputs[1].quotes), 1.25);
  const html = calculation(line, trace, feeds, 0, 'Home');

  assert.ok(html.includes('(50.0000% × 3 + 25.0000% × 1) / 4 = 43.7500%'));
  assert.ok(html.includes('2.285714 / 1.04 = 2.197802'));
  assert.ok(html.includes('2.197802 → 2.20'));
  assert.doesNotMatch(html, /Cascade|NaN|Infinity/);
});

test('a fallback without a margin keeps the selected quote even for a two-way market', () => {
  const inputs = [{ id: 1, quotes: [] }, { id: 2, quotes: quotes(1.75, 2.10) }];
  const line = { inputs, selected: [2], prices: [1.75, 2.10], reason: 'Backup' };
  const trace = {
    steps: [{ rule: { strategy: 'Blend' } }, { rule: { strategy: 'Priority', sources } }],
    fairPrices: [], beforeRounding: []
  };
  const html = calculation(line, trace, feeds, 1, 'Under');
  assert.match(html, /Beacon · Under = 2\.10/);
  assert.match(html, /No target set/);
  assert.doesNotMatch(html, /Weighted probability|Final rounding/);
});

test('the explanation uses the server result for midpoint rounding and the price floor', () => {
  for (const [odds, marginPercent, raw, price, expected] of [
    [[2.14, 1.60], 10, 2.125, 2.12, '2.125 → 2.12'],
    [[1.01, 10.00], 20, 0.9175, 1.01, '0.9175 → 1.01']
  ]) {
    const inputs = [{ id: 1, quotes: quotes(...odds) }];
    const rule = { strategy: 'Priority', marginPercent, sources };
    const fairPrices = odds.map(p => p * impliedTotal(inputs[0].quotes));
    const trace = { steps: [{ rule }], fairPrices, beforeRounding: [raw] };
    const line = { inputs, selected: [1], prices: [price], reason: 'Target margin' };
    const html = calculation(line, trace, feeds, 0, 'Over');
    assert.ok(html.includes(expected));
  }
});

test('a closed market displays the engine reason without computing probabilities', () => {
  const line = { prices: [], selected: [], inputs: [], reason: 'Match finished.' };
  const html = calculation(line, { steps: [{ rule: {} }] }, [], 0, 'Home');
  assert.match(html, /Suspended/);
  assert.match(html, /Match finished\./);
  assert.doesNotMatch(html, /NaN|Infinity|Final rounding/);
});

test('an unset margin on a blend displays fair odds with zero added margin', () => {
  const inputs = [{ id: 1, quotes: quotes(1.8, 1.8) }];
  const line = { inputs, selected: [1], prices: [2, 2], reason: 'One eligible feed' };
  const rule = { strategy: 'Blend', marginPercent: null, sources };
  const trace = { steps: [{ rule }], fairPrices: [2, 2], beforeRounding: [2, 2] };
  const html = calculation(line, trace, feeds, 0, 'Over');
  assert.match(html, /Target margin · 0%/);
  assert.match(html, /2 → 2\.00/);
  assert.doesNotMatch(html, /Keep the provider/);
});
