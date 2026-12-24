export const outcomes = market => market === 'Winner' ? ['Home', 'Draw', 'Away'] : ['Over', 'Under'];
export const duration = ms => ms < 1000 ? Math.round(ms) + ' ms' : (ms / 1000).toFixed(1) + ' s';
export const clock = ms => new Date(ms).toISOString().slice(11, 19);
export const price = value => value == null ? '—' : value.toFixed(2);
export const strategy = key => ({ Priority: 'Priority', Freshest: 'Freshest', Blend: 'Weighted blend' })[key];

export function mergeHistory(series, data) {
  if (data.fixtures) {
    const visible = new Set(data.fixtures.map(f => f.id));
    for (const [key, samples] of series) {
      if (!visible.has(samples[0]?.fixture)) series.delete(key);
    }
  }
  // SignalR frames overlap to cover a missed delivery. Replace the overlapping tail
  // as a unit so consecutive configuration changes at the same tick stay ordered.
  const from = data.changes[0]?.at;
  if (from != null) {
    for (const samples of series.values()) {
      while (samples.length && samples.at(-1).at >= from) samples.pop();
    }
  }
  for (const change of data.changes) {
    const key = change.fixture + change.market;
    if (!series.has(key)) series.set(key, []);
    series.get(key).push(change);
  }
  for (const samples of series.values()) {
    while (samples.length > 1 && samples[1].at < data.at - 125000) samples.shift();
  }
}

export function visibleHistory(series, line, now, seconds) {
  const start = now - seconds * 1000;
  const samples = series.get(line.fixture + line.market) ?? [];
  const visible = samples.filter(s => s.at > start && s.at <= now);
  const previous = samples.findLast(s => s.at <= start);
  if (previous) visible.unshift({ ...previous, at: start });
  visible.push({ at: now, prices: line.prices, selected: line.selected });
  return visible;
}

export function inputAge(input, now) {
  if (!input.quotes.length) return null;
  return now - Math.min(...input.quotes.map(quote => quote.source));
}

export function outputAge(line, now) {
  const inputs = line.inputs.filter(i => line.selected.includes(i.id));
  return inputs.length ? duration(Math.max(...inputs.map(i => inputAge(i, now)))) : '—';
}
