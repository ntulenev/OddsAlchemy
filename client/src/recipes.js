export const condition = (live = true) => ({
  live, league: null, fromMinute: 0, toMinute: 90, minGoals: 0, score: 'Any'
});

// Presets can omit optional limits that the server returns as null.
// Object field order is irrelevant, but rule order and provider order matter.
export function recipeKey(recipe) {
  return JSON.stringify(recipe, (_, value) => {
    if (value === null) return undefined;
    if (typeof value !== 'object' || Array.isArray(value)) return value;
    return Object.fromEntries(Object.keys(value).sort().map(key => [key, value[key]]));
  });
}

export function preset(name, feeds) {
  const sources = feeds.map((feed, i) => ({ id: feed.id, weight: [60, 30][i] ?? 10 }));
  const base = { strategy: 'Priority', sources, minQuality: 0, maxAgeMs: 4000, preMatchMaxAgeMs: null,
    maxLatencyMs: 11000, minSources: 1, marginPercent: null, when: null, continueOnFailure: false };
  const make = options => structuredClone({ ...base, continueOnFailure: true, ...options });
  const strict = make({ when: condition(), minQuality: 90, maxAgeMs: 2000, strategy: 'Blend',
    minSources: Math.min(feeds.length, 2), marginPercent: 4 });
  const upcoming = make({ when: condition(false), strategy: 'Blend', marginPercent: 3 });
  const live = make({ when: condition(), maxAgeMs: 1500, maxLatencyMs: 600, strategy: 'Freshest' });
  if (name === 'phase') return [live, upcoming, base];
  if (name === 'late') return [
    { ...strict, when: { ...condition(), fromMinute: 70, score: 'Tied' } },
    { ...live, when: { ...condition(), fromMinute: 70 }, maxAgeMs: 900 },
    upcoming, base
  ];
  return [strict, { ...upcoming, minQuality: 90, minSources: strict.minSources }, base];
}

export function validation(rules) {
  for (const [i, rule] of rules.entries()) {
    const name = rule.when ? 'Rule ' + (i + 1) : 'Default rule';
    const count = rule.sources.filter(s => s.weight > 0).length;
    if (!count) return name + ' needs at least one positive weight.';
    if (count < rule.minSources) return name + ' requires more feeds than are enabled.';
    if (rule.when && rule.when.fromMinute >= rule.when.toMinute) return name + ' needs a valid minute range.';
  }
  return '';
}

export function title(rule) {
  const w = rule.when;
  if (!w) return 'Default rule';
  const details = [w.live ? 'Live' : 'Pre-match'];
  if (w.league) details.push(w.league);
  if (w.fromMinute || w.toMinute < 90) details.push(w.fromMinute + '–' + w.toMinute + '′');
  if (w.score !== 'Any') details.push({ Tied: 'Tied', HomeLeads: 'Home leads', AwayLeads: 'Away leads' }[w.score]);
  if (w.minGoals) details.push(w.minGoals + '+ goals');
  return details.join(' · ');
}
