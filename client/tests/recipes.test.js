import assert from 'node:assert/strict';
import test from 'node:test';
import { condition, preset, recipeKey, title, validation } from '../src/recipes.js';

const feeds = Array.from({ length: 8 }, (_, i) => ({ id: i + 1 }));

test('all presets keep one final default and the full roster at either size limit', () => {
  for (const size of [1, 8]) {
    const roster = feeds.slice(0, size);
    for (const name of ['phase', 'late', 'quality']) {
      const rules = preset(name, roster);
      assert.equal(validation(rules), '');
      assert.equal(rules.at(-1).when, null);
      assert.equal(rules.at(-1).continueOnFailure, false);
      for (const [i, rule] of rules.entries()) {
        assert.deepEqual(rule.sources.map(s => s.id), roster.map(f => f.id));
        if (i < rules.length - 1) assert.ok(rule.when);
        assert.ok(rule.minSources >= 1 && rule.minSources <= size);
      }
    }
  }
});

test('editing pre-match weights leaves live and default steps unchanged', () => {
  const [live, upcoming, fallback] = preset('phase', feeds.slice(0, 3));
  assert.equal(live.strategy, 'Freshest');
  assert.equal(upcoming.strategy, 'Blend');
  assert.equal(upcoming.marginPercent, 3);
  assert.deepEqual(upcoming.when, condition(false));
  upcoming.sources[0].weight = 0;
  assert.equal(live.sources[0].weight, 60);
  assert.equal(fallback.sources[0].weight, 60);
});

test('the builder identifies the failing step before submitting a draft', () => {
  const rules = preset('quality', feeds.slice(0, 2));
  rules[1].sources[0].weight = 0;
  assert.match(validation(rules), /^Rule 2 requires more feeds/);
  rules[1].minSources = 1;
  rules[0].when.fromMinute = rules[0].when.toMinute;
  assert.match(validation(rules), /^Rule 1 needs a valid minute range/);
  rules[0].when.fromMinute = 0;
  for (const source of rules.at(-1).sources) source.weight = 0;
  assert.match(validation(rules), /^Default rule needs at least one positive weight/);
});

test('late-game labels describe the actual conditions and preserve fallback order', () => {
  const rules = preset('late', feeds.slice(0, 3));
  assert.deepEqual(rules.map(title), [
    'Live · 70–90′ · Tied', 'Live · 70–90′', 'Pre-match', 'Default rule'
  ]);
  Object.assign(rules[0].when, { league: 'Serie A', score: 'AwayLeads', minGoals: 2 });
  assert.equal(title(rules[0]), 'Live · Serie A · 70–90′ · Away leads · 2+ goals');
});

test('draft comparison ignores optional nulls and property order but preserves priorities and zeros', () => {
  const draft = { market: 'Winner', rules: preset('phase', feeds.slice(0, 3)) };
  const key = recipeKey(draft);
  const published = { rules: structuredClone(draft.rules), market: 'Winner' };
  const sources = published.rules[0].sources;
  sources[0].maxOverround = null;
  published.rules[0].maxDeviation = null;
  assert.equal(recipeKey(published), key);
  sources[0].maxOverround = 0;
  assert.notEqual(recipeKey(published), key);
  sources[0].maxOverround = null;
  sources.reverse();
  assert.notEqual(recipeKey(published), key);
  sources.reverse();
  published.rules.reverse();
  assert.notEqual(recipeKey(published), key);
});
