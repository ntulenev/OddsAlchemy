import { clock, duration, inputAge, outcomes, price } from './history.js';
import { fixtureName, icon } from './ui.js';
import { routeSummary, rulePath } from './flow.js';
import { createExplanation } from './explanation.js';

export function createPreview($, fetch, selectRule, updateFlow) {
  const explanation = createExplanation($, fetch);
  let snapshots = [];
  let body;
  let timer;
  let controller;
  const expanded = new Set();
  $('#preview').onclick = event => {
    const matched = event.target.closest('[data-rule]');
    if (matched) return selectRule(+matched.dataset.rule);
    const explain = event.target.closest('[data-explain]');
    if (explain) {
      const match = snapshots.find(item => item.fixture.id === +explain.dataset.explain);
      if (match) explanation.open(match, body);
      return;
    }
    const button = event.target.closest('[data-inspect]');
    if (!button) return;
    const id = +button.dataset.inspect;
    if (expanded.has(id)) expanded.delete(id);
    else expanded.add(id);
    button.setAttribute('aria-expanded', expanded.has(id));
    button.closest('article').querySelector('.inspection').hidden = !expanded.has(id);
  };

  function cancel() {
    clearTimeout(timer);
    controller?.abort();
  }

  function refresh(recipe, error) {
    cancel();
    updateFlow([]);
    const area = $('#preview');
    area.classList.toggle('invalid', Boolean(error));
    if (error) {
      area.textContent = error;
      $('#preview-count').textContent = '';
      return;
    }
    const payload = JSON.stringify(recipe);
    area.querySelectorAll('[data-explain], [data-rule]').forEach(button => { button.disabled = true; });
    controller = new AbortController();
    const { signal } = controller;

    async function run() {
      if (explanation.visible()) {
        timer = setTimeout(run, 1100);
        return;
      }
      try {
        const response = await fetch('/api/rules/preview', {
          method: 'POST', headers: { 'Content-Type': 'application/json' }, body: payload, signal
        });
        if (!response.ok) throw new Error();
        const lines = await response.json();
        if (signal.aborted) return;
        if (explanation.visible()) {
          timer = setTimeout(run, 1100);
          return;
        }
        snapshots = lines;
        body = payload;
        const suspended = lines.filter(m => !m.draft.prices.length).length;
        $('#preview-count').textContent = suspended ? suspended + ' suspended' : 'All active';
        $('#preview-count').classList.toggle('off', Boolean(suspended));
        const focused = area.querySelector(':focus')?.dataset;
        for (const id of expanded) {
          if (!lines.some(m => m.fixture.id === id)) expanded.delete(id);
        }
        area.innerHTML = lines.map(data => {
          const { draft: line, published, fixture, draftTrace } = data;
          const rule = draftTrace.steps.at(-1).rule;
          const live = fixture.kickoff <= data.at;
          const state = live ? `Live · ${fixture.homeGoals} – ${fixture.awayGoals}` : 'Pre-match · ' + clock(fixture.kickoff) + ' UTC';
          const prices = outcomes(recipe.market).map((outcome, i) => {
            const diff = line.prices[i] - published[i];
            const delta = Number.isFinite(diff) && Math.abs(diff) >= .005 ? (diff > 0 ? '+' : '') + diff.toFixed(2) : '';
            return `<div><span>${outcome}</span><b>${price(line.prices[i])}</b><small class="${diff < 0 ? 'negative' : ''}">${delta}</small></div>`;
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
            <div class="path">${rulePath(data)}<button type="button" class="rule-tag" data-match-id="${fixture.id}" data-rule="${line.ruleIndex}" title="Edit matching rule">
              ${rule.when ? 'Rule ' + (line.ruleIndex + 1) : 'Default'}${icon('ArrowUpRight', 13)}
            </button></div></div>
            <strong>${fixtureName(fixture)}</strong>
            <div class="predictions">${prices}</div>
            ${routeSummary(data)}
            <div class="preview-actions">
              <button type="button" data-explain="${fixture.id}" aria-haspopup="dialog">${icon('GitFork', 14)}Explain odds</button>
              <button type="button" data-inspect="${fixture.id}" aria-expanded="${expanded.has(fixture.id)}">Compare inputs</button>
            </div>
            <div class="inspection" ${expanded.has(fixture.id) ? '' : 'hidden'}>
              <div><b>Published</b><span>${published.map(price).join(' · ') || 'Suspended'}</span></div>${inputs}
            </div></article>`;
        }).join('');
        updateFlow(lines);
        if (focused) {
          const selector = focused.matchId ? '[data-match-id="' + focused.matchId + '"]'
            : focused.inspect ? '[data-inspect="' + focused.inspect + '"]' : '[data-explain="' + focused.explain + '"]';
          area.querySelector(selector)?.focus({ preventScroll: true });
        }
      } catch {
        if (!signal.aborted) {
          updateFlow([]);
          area.textContent = 'Preview unavailable. Check your rules or connection.';
          $('#preview-count').textContent = '';
        }
      }
      if (!signal.aborted) timer = setTimeout(run, 1100);
    }
    timer = setTimeout(run, 160);
  }
  return { refresh, stop() { cancel(); explanation.close(); } };
}
