import { clock, duration, inputAge, outcomes, price, strategy } from './history.js';
import { fixtureName } from './ui.js';

export function createPreview($, fetch, getData) {
  let timer;
  let controller;
  const expanded = new Set();
  $('#preview').onclick = event => {
    const button = event.target.closest('[data-inspect]');
    if (!button) return;
    const id = +button.dataset.inspect;
    if (expanded.has(id)) expanded.delete(id);
    else expanded.add(id);
    button.setAttribute('aria-expanded', expanded.has(id));
    button.nextElementSibling.hidden = !expanded.has(id);
  };

  function stop() {
    clearTimeout(timer);
    controller?.abort();
  }

  function refresh(recipe, error) {
    stop();
    const area = $('#preview');
    area.classList.toggle('invalid', Boolean(error));
    if (error) {
      area.textContent = error;
      $('#preview-count').textContent = '';
      return;
    }
    controller = new AbortController();
    const { signal } = controller;

    async function run() {
      try {
        const response = await fetch('/api/rules/preview', {
          method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(recipe), signal
        });
        if (!response.ok) throw new Error();
        const lines = await response.json();
        if (signal.aborted) return;
        const data = getData();
        const suspended = lines.filter(m => !m.draft.prices.length).length;
        $('#preview-count').textContent = suspended ? suspended + ' suspended' : 'All active';
        $('#preview-count').classList.toggle('off', Boolean(suspended));
        const focused = area.querySelector(':focus')?.dataset.inspect;
        for (const id of expanded) {
          if (!data.fixtures.some(f => f.id === id)) expanded.delete(id);
        }
        area.innerHTML = lines.map(({ draft: line, published }) => {
          const fixture = data.fixtures.find(f => f.id === line.fixture);
          if (!fixture) return '';
          const rule = recipe.rules[line.ruleIndex];
          const origin = line.selected.map(i => data.feeds.find(f => f.id === i).name).join(' + ');
          const live = fixture.kickoff <= data.at;
          const state = live ? `Live · ${fixture.homeGoals} – ${fixture.awayGoals}` : 'Pre-match · ' + clock(fixture.kickoff) + ' UTC';
          const prices = outcomes(recipe.market).map((outcome, i) => {
            const diff = line.prices[i] - published[i];
            const delta = Number.isFinite(diff) && Math.abs(diff) >= .005 ? (diff > 0 ? '+' : '') + diff.toFixed(2) : '';
            return `<div>${outcome}<b>${price(line.prices[i])}</b><small class="${diff < 0 ? 'negative' : ''}">${delta}</small></div>`;
          }).join('');
          const inputs = line.inputs.map(input => {
            const feed = data.feeds.find(f => f.id === input.id);
            const age = inputAge(input, data.at);
            const used = line.selected.includes(input.id);
            const prices = outcomes(recipe.market).map((_, i) => price(input.quotes.find(q => q.outcome === i)?.odds));
            const status = input.exclusion || (used ? 'Selected' : 'Standby');
            return `<div><b>${feed.name}</b><span>${prices.join(' · ')}</span>
              <small class="${used ? 'in-play' : ''}">${status}${age == null ? '' : ' · ' + duration(Math.max(0, age))}</small></div>`;
          }).join('');
          return `<article><div class="row"><span class="${live ? 'in-play' : 'pre'}">${state}</span>
            <span class="rule-tag">${rule.when ? 'Rule ' + (line.ruleIndex + 1) : 'Default'}</span></div>
            <strong>${fixtureName(fixture)}</strong>
            <div class="predictions">${prices}</div>
            <small>${origin ? strategy(rule.strategy) + ' · ' + origin : line.reason}</small>
            <button type="button" data-inspect="${fixture.id}" aria-expanded="${expanded.has(fixture.id)}">Compare inputs</button>
            <div class="inspection" ${expanded.has(fixture.id) ? '' : 'hidden'}>
              <div><b>Published</b><span>${published.map(price).join(' · ') || 'Suspended'}</span></div>${inputs}
            </div></article>`;
        }).join('') + '<p>Changes are relative to published odds.</p>';
        if (focused) area.querySelector('[data-inspect="' + focused + '"]')?.focus({ preventScroll: true });
      } catch {
        if (!signal.aborted) {
          area.textContent = 'Preview unavailable. Check your rules or connection.';
          $('#preview-count').textContent = '';
        }
      }
      if (!signal.aborted) timer = setTimeout(run, 1100);
    }
    timer = setTimeout(run, 160);
  }
  return { refresh, stop };
}
