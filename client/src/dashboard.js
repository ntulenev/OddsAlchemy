import { clock, duration, inputAge, outcomes, outputAge, price, strategy } from './history.js';
import { badge, cells, crest, fixtureName, icon, table, toggle } from './ui.js';
import { plot, sparkline } from './chart.js';

const feedOf = (data, id) => data.feeds.find(f => f.id === id);
const fixtureOf = (data, id) => data.fixtures.find(f => f.id === id);
const score = f => f.homeGoals + ' – ' + f.awayGoals;
const elapsed = (f, now) => {
  const seconds = Math.max(0, Math.floor((now - f.kickoff) / 1000));
  return String(Math.floor(seconds / 60)).padStart(2, '0') + ':' + String(seconds % 60).padStart(2, '0');
};
const matchStatus = (f, now) => f.kickoff <= now
  ? `<span class="in-play">Live · ${elapsed(f, now)}</span>`
  : `<span class="pre">Pre-match · ${clock(f.kickoff)} UTC</span>`;
const lineOf = (data, view) => data.markets.find(m => m.fixture === view.fixture && m.market === view.market);
const latency = input => {
  const last = input.quotes.toSorted((a, b) => b.arrival - a.arrival)[0];
  return last ? duration(last.arrival - last.source) : '—';
};

function status(line, input) {
  const active = line.selected.includes(input.id);
  const text = input.exclusion || (active ? 'Selected' : 'Standby');
  return `<span class="status ${active ? 'chosen' : input.exclusion ? 'off' : ''}">${text}</span>`;
}

export function output($, data, view, history) {
  const line = lineOf(data, view);
  const recipe = data.policies.find(p => p.market === view.market);
  const rule = recipe.rules[line.ruleIndex];
  const fixture = fixtureOf(data, view.fixture);
  const live = fixture.kickoff <= data.at;
  const middle = live ? `<span class="score">${score(fixture)}</span>` : '<span class="vs">vs</span>';
  $('#match-phase').innerHTML = matchStatus(fixture, data.at) + ' · ' + fixture.league;
  $('#fixture-label').innerHTML = crest(fixture.id, false) + fixture.home
    + middle + crest(fixture.id, true) + fixture.away + icon('ChevronDown', 16);
  $('#fixture').value = view.fixture;
  for (const button of $('#market').children) button.setAttribute('aria-pressed', button.dataset.market === view.market);
  for (const button of $('#period').children) button.setAttribute('aria-pressed', +button.dataset.range === view.seconds);
  plot($('#chart'), $('#prices'), history, line, data.at, view.seconds, data.feeds);

  $('#rule').innerHTML = (rule.when ? 'Rule ' + (line.ruleIndex + 1) + ' · ' : '') + strategy(rule.strategy) + icon('ChevronRight', 14);
  // Preserve focus and pointer capture on action buttons as latency updates arrive.
  const rank = $('#rank');
  const key = line.inputs.map(i => i.id + ':' + feedOf(data, i.id).paused).join(',');
  if (rank.dataset.key !== key) {
    rank.dataset.key = key;
    rank.innerHTML = line.inputs.map(input => {
      const feed = feedOf(data, input.id);
      return `<div class="feed-row"><strong>${badge(feed)}</strong><span></span><div></div>${toggle(feed)}</div>`;
    }).join('');
  }
  line.inputs.forEach((input, i) => {
    const row = rank.children[i];
    row.children[1].textContent = input.exclusion === 'Paused' ? '—' : latency(input);
    row.children[2].innerHTML = status(line, input);
  });

  const selected = line.selected.map(id => feedOf(data, id).name);
  const critical = line.inputs.filter(i => line.selected.includes(i.id)).map(input => ({
    age: inputAge(input, data.at),
    limit: input.maxAgeMs
  })).sort((a, b) => b.age / b.limit - a.age / a.limit)[0];
  $('#age').textContent = critical ? duration(critical.age) + ' / ' + duration(critical.limit) : '—';
  $('#fill').style.width = (critical ? 100 * critical.age / critical.limit : 0) + '%';
  $('#fill').classList.toggle('near-limit', Boolean(critical && critical.age > critical.limit * .8));
  const source = selected.length > 1 ? selected.length + ' feeds blended'
    : selected.length ? selected[0] + ' selected' : line.inputs[0].exclusion === 'Decided' ? 'Closed' : 'Suspended';
  $('#reason').classList.toggle('suspended', !selected.length);
  const participating = rule.sources.filter(s => line.selected.includes(s.id));
  const total = participating.reduce((sum, s) => sum + s.weight, 0);
  const reason = rule.strategy === 'Blend' && total > 0
    ? participating.map(s => feedOf(data, s.id).name + ' ' + Math.round(100 * s.weight / total) + '%').join(' · ')
    : line.reason;
  $('#reason').innerHTML = icon(selected.length ? 'CircleCheck' : 'CircleAlert', 18)
    + `<div><strong>${source}</strong><p>${reason}</p></div>`;

  const term = $('#search').value.toLowerCase().trim();
  const fixtures = data.fixtures.filter(f => [f.home, f.away, f.league].some(v => v.toLowerCase().includes(term)));
  $('#count').textContent = fixtures.length;
  const labels = outcomes(view.market);
  const rows = fixtures.map(f => {
    const market = lineOf(data, { ...view, fixture: f.id });
    const name = `<button data-match="${f.id}" class="match">${fixtureName(f)}</button><small>${f.league}</small>`;
    const feeds = market.selected.map(id => feedOf(data, id).name);
    const provider = feeds.length ? `<span class="provider" title="${feeds.join(', ')}">${feeds.length === 1 ? feeds[0] : 'Blend · ' + feeds.length}</span>`
      : market.inputs[0].exclusion === 'Decided' ? 'Closed' : '<span class="off">Suspended</span>';
    const phase = f.kickoff <= data.at ? matchStatus(f, data.at) + '<small>' + score(f) + '</small>'
      : '<span class="pre">Pre-match</span><small>' + clock(f.kickoff) + ' UTC</small>';
    return `<tr data-match="${f.id}" class="${f.id === view.fixture ? 'current' : ''}">` +
      cells([name, phase, ...labels.map((_, i) => `<b>${price(market.prices[i])}</b>`),
        sparkline(history, market, data.at), provider, outputAge(market, data.at), icon('ChevronRight', 16)]) + '</tr>';
  });
  const active = $('#overview').querySelector(':focus')?.dataset.match;
  $('#overview').innerHTML = table(['Fixture', 'Match status', ...labels, labels[0] + ' · 30s', 'Source', 'Age', ''], rows);
  const previous = data.previous;
  $('#schedule-info').innerHTML = `<span>${previous
    ? 'Full time · ' + previous.home + ' ' + score(previous) + ' ' + previous.away
    : '90 minutes per match · Continuous schedule'}</span>
    <span>Next schedule extension · ${clock(data.nextAppend)} UTC</span>`;
  if (active) $('#overview').querySelector('button[data-match="' + active + '"]')?.focus({ preventScroll: true });
}

export function inputs($, data, view) {
  const line = lineOf(data, view);
  $('#compare-fixture').value = view.fixture;
  $('#compare-market').value = view.market;
  const live = fixtureOf(data, view.fixture).kickoff <= data.at;
  const labels = outcomes(line.market);
  const rows = line.inputs.map(input => {
    const feed = feedOf(data, input.id);
    const age = inputAge(input, data.at);
    return '<tr>' + cells([
      `<strong>${badge(feed)}</strong>`,
      ...labels.map((_, i) => price(input.quotes.find(q => q.outcome === i)?.odds)),
      live ? feed.intervalMs + ' ms' : feed.preMatchIntervalSeconds + ' s',
      latency(input), age == null ? '—' : duration(age),
      feed.quality, input.quotes.length + ' / ' + labels.length, status(line, input)
    ]) + '</tr>';
  });
  rows.push('<tr class="current">' + cells(['Synthetic Odds', ...labels.map((_, i) => price(line.prices[i])),
    '—', '—', outputAge(line, data.at), '—', line.prices.length + ' / ' + labels.length,
    line.prices.length ? 'Active' : line.inputs[0].exclusion === 'Decided' ? 'Closed' : 'Suspended']) + '</tr>');
  $('#comparison').innerHTML = table(['Feed', ...labels, 'Interval', 'Latency', 'Age', 'Quality', 'Coverage', 'Status'], rows);

  const feed = +$('#feed-filter').value;
  const events = data.recent.filter(e => !feed || e.feed === feed).slice(0, 15);
  const precise = ms => clock(ms) + '.' + String(ms % 1000).padStart(3, '0');
  $('#events').innerHTML = table(['Received · UTC', 'Feed', 'Fixture', 'Market', 'Outcome', 'Odds', 'Source · UTC', 'Seq'],
    events.map(e => '<tr>' + cells([precise(e.arrival), feedOf(data, e.feed).name, fixtureName(fixtureOf(data, e.fixture)),
      e.market === 'Winner' ? '1X2' : 'Total 2.5', outcomes(e.market)[e.outcome], price(e.odds),
      precise(e.source), e.sequence]) + '</tr>'));
}
