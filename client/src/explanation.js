import './explanation.css';
import { clock, outcomes, price, strategy, inputAge } from './history.js';
import { badge, fixtureName } from './ui.js';
import { title } from './recipes.js';
import { calculation, impliedTotal } from './calculation.js';

const signed = value => (value > 0 ? '+' : '') + value.toFixed(2) + '%';
const ms = value => value == null ? '—' : value + ' ms';

function supplier(input, line, rule, data, labels, selected) {
  const feed = data.feeds.find(f => f.id === input.id);
  const source = rule.sources.find(s => s.id === input.id);
  const used = line.selected.includes(input.id);
  const rotation = feed.partial ? labels.length : 1;
  const auto = source.maxAgeMs == null && data.at < data.fixture.kickoff && rule.preMatchMaxAgeMs == null;
  const ageRule = source.maxAgeMs != null ? 'Provider override' : auto
    ? 'Auto · ' + rotation + ' × ' + feed.preMatchIntervalSeconds + ' s + 2.5 s delivery'
    : data.at < data.fixture.kickoff ? 'Pre-match limit' : 'Live limit';
  const status = input.exclusion || (used ? 'Selected' : 'Standby');
  const age = inputAge(input, data.at);
  const delay = input.quotes.length ? Math.max(...input.quotes.map(q => q.arrival - q.source)) : null;
  const complete = input.quotes.length === labels.length;
  const overround = complete ? signed((impliedTotal(input.quotes) - 1) * 100) : 'Incomplete';
  const prices = labels.map((label, index) => {
    const quote = input.quotes.find(q => q.outcome === index);
    return `<span class="${index === selected ? 'chosen-price' : ''}"><small>${label}</small>${price(quote?.odds)}</span>`;
  }).join('');
  const clocks = input.quotes.map(q => `<span>${labels[q.outcome]} · ${ms(data.at - q.source)} old · ${ms(q.arrival - q.source)} delay</span>`).join('');
  return `<details class="supplier" data-provider="${input.id}">
    <summary class="supplier-row">
      <strong>${badge(feed)}</strong>${prices}
      <span class="age"><small>Oldest / limit</small>${ms(age)} / ${ms(input.maxAgeMs)}</span>
      <span class="weight"><small>Weight</small>${source.weight}</span>
      <span class="verdict ${used ? 'used' : input.exclusion ? 'rejected' : ''}">${status}</span>
    </summary>
    <div class="supplier-checks">
      <span>${input.maxAgeMs == null ? 'Market closed' : ageRule + ' · ' + ms(input.maxAgeMs)}</span>
      <span>Quality ${feed.quality} · minimum ${rule.minQuality}</span>
      <span>Slowest delivery ${ms(delay)} · limit ${ms(rule.maxLatencyMs)}</span>
      <span>Overround ${overround} · ${source.maxOverround == null ? 'no custom limit' : 'limit ' + source.maxOverround + '%'}</span>
      <span>Deviation ${input.deviation == null ? 'not evaluated' : input.deviation.toFixed(3) + ' pp'} · ${rule.maxDeviation == null ? 'off' : 'limit ' + rule.maxDeviation + ' pp'}</span>
      ${clocks}
    </div>
  </details>`;
}

function path(trace, line, feeds, at, fixture) {
  const live = at >= fixture.kickoff;
  const elapsed = Math.floor((at - fixture.kickoff) / 60000);
  const phase = live ? `Live · ${elapsed}′ · ${fixture.homeGoals}–${fixture.awayGoals}` : 'Pre-match';
  const steps = trace.steps.map(({ rule, matched, rejected, mismatch }, index) => {
    const final = index === line.ruleIndex;
    const inputs = final ? line.inputs : rejected;
    const count = inputs.filter(i => !i.exclusion).length;
    const decided = inputs[0]?.exclusion === 'Decided';
    const coverage = decided ? 'Market decided' : `${count} eligible · minimum ${rule.minSources}`;
    const result = !matched ? 'Conditions not met' : final
      ? (line.prices.length ? 'Applied' : 'Suspended') : 'Try next rule';
    const skipped = rejected.map(i => {
      const feed = feeds.find(f => f.id === i.id);
      const reason = i.exclusion === 'Low quality' ? `Quality ${feed.quality} below ${rule.minQuality}`
        : i.exclusion === 'Stale' ? `Age ${ms(inputAge(i, at))} exceeds ${ms(i.maxAgeMs)}`
          : i.exclusion ?? 'Eligible';
      return feed.name + ' · ' + reason;
    });
    return `<li class="${final ? 'final-step' : ''}"><span>${index + 1}</span><div>
      <strong>${title(rule)} <em>· ${strategy(rule.strategy)}</em></strong>
      ${matched ? `<p>${coverage}${skipped.length ? ' · ' + skipped.join(' / ') : ''}</p>` : `<p>${mismatch}</p>`}
      </div><b>${result}</b></li>`;
  }).join('');
  const rule = trace.steps.at(-1).rule;
  const order = rule.sources.map(s => feeds.find(f => f.id === s.id).name);
  const details = rule.strategy === 'Priority' ? 'First eligible in order · ' + order.join(' → ') + '.'
    : rule.strategy === 'Freshest' ? 'Most recent oldest quote wins. Ties follow provider order.'
      : 'Only eligible providers with positive weights contribute.';
  return `<p>${fixture.league} · ${phase}</p><ol class="rule-path">${steps}</ol>
    <p>${details} Minimum quality ${rule.minQuality} · maximum delay ${ms(rule.maxLatencyMs)}${rule.maxDeviation == null ? '' : ' · deviation limit ' + rule.maxDeviation + ' pp'}.</p>`;
}

function contents(data, version, selected) {
  const line = data[version];
  const trace = data[version + 'Trace'];
  const labels = outcomes(line.market);
  const rule = trace.steps.at(-1).rule;
  const choices = labels.map((label, index) => `<button type="button" data-outcome="${index}" aria-pressed="${selected === index}">
    ${label}<strong>${price(line.prices[index])}</strong></button>`).join('');
  return `<div class="explain-match">
    <div><p>${line.market === 'Winner' ? 'Match winner · 1X2' : 'Total goals · 2.5'}</p>
      <h3>${fixtureName(data.fixture)}</h3></div>
    <div class="outcome-choices" role="group" aria-label="Outcome to explain">${choices}</div>
    </div>
    <section><h3><span>01</span>Supplier odds</h3>
      <div class="suppliers ${line.market === 'Winner' ? 'three-way' : 'two-way'}">
        <div class="supplier-row headings"><span>Provider</span>${labels.map(l => '<span>' + l + '</span>').join('')}
          <span>Oldest / limit</span><span>Weight</span><span>Decision</span></div>
        ${line.inputs.map(i => supplier(i, line, rule, data, labels, selected)).join('')}
      </div><p>Expand a provider to check timing, quality and margin limits.</p>
    </section>
    <section><h3><span>02</span>Rule selection</h3>${path(trace, line, data.feeds, data.at, data.fixture)}</section>
    <section class="price-calculation"><h3><span>03</span>${labels[selected]} calculation</h3>
      ${calculation(line, trace, data.feeds, selected, labels[selected])}
    </section>`;
}

export function createExplanation($, fetch) {
  const dialog = $('#explanation');
  const body = $('#explanation-body');
  const stamp = $('#snapshot-time');
  const refresh = $('#explain-refresh');
  let data, version, outcome, payload, pending;

  function render() {
    const expanded = new Set([...body.querySelectorAll('details[open]')].map(d => d.dataset.provider));
    stamp.textContent = 'Snapshot · ' + clock(data.at) + ' UTC';
    dialog.querySelectorAll('[data-version]').forEach(button =>
      button.setAttribute('aria-pressed', button.dataset.version === version));
    body.innerHTML = contents(data, version, outcome);
    const line = data[version];
    const label = outcomes(line.market)[outcome];
    const result = line.prices[outcome];
    const priceText = version === 'draft' ? 'draft' : 'published';
    const trace = data[version + 'Trace'];
    const rule = trace.steps.at(-1).rule;
    const names = line.selected.map(id => data.feeds.find(f => f.id === id).name);
    const math = body.querySelector('.price-calculation');
    if (result == null) {
      math.dataset.guideText = 'There’s no calculation for a suspended market. Check the last rule to see whether it lacked eligible providers or the result was already decided.';
    } else if (rule.strategy === 'Blend') {
      math.dataset.guideText = `For ${label}, the engine removes each selected provider’s margin. Then it averages the probabilities by weight, inverts the result and applies a ${rule.marginPercent ?? 0}% margin.`;
    } else {
      const why = rule.strategy === 'Priority' ? 'first in the eligible order' : 'the freshest complete line';
      const adjustment = rule.marginPercent == null ? 'The original price carries through.'
        : `The calculation removes the provider’s margin and applies the ${rule.marginPercent}% target.`;
      math.dataset.guideText = `${names[0]} supplied the ${label} price. It was ${why}. ${adjustment}`;
    }
    body.querySelector('.explain-result').dataset.guideText = result == null
      ? `The ${priceText} market is suspended. ${line.reason} Check the highlighted rule and excluded suppliers above.`
      : `The ${priceText} ${label} price is ${price(result)}. `
        + (trace.fairPrices.length
          ? 'The engine applied the target margin and rounded to two decimals, with a minimum price of 1.01.'
          : 'The selected provider’s price passes through unchanged because no margin target was set.');
    body.querySelectorAll('details').forEach(d => { d.open = expanded.has(d.dataset.provider); });
  }

  dialog.onclick = event => {
    const button = event.target.closest('button');
    if (!button) return;
    if (button.dataset.version) {
      version = button.dataset.version;
      render();
    } else if (button.dataset.outcome != null) {
      outcome = +button.dataset.outcome;
      render();
      body.querySelector('[data-outcome="' + outcome + '"]').focus({ preventScroll: true });
    }
  };

  refresh.onclick = async () => {
    pending = new AbortController();
    const { signal } = pending;
    refresh.disabled = true;
    stamp.textContent = 'Refreshing…';
    try {
      const response = await fetch('/api/rules/preview', {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: payload, signal
      });
      if (!response.ok) throw new Error();
      const matches = await response.json();
      if (signal.aborted) return;
      const latest = matches.find(m => m.fixture.id === data.fixture.id);
      if (!latest) {
        stamp.textContent = 'Match ended · showing ' + clock(data.at) + ' UTC';
        return;
      }
      data = latest;
      render();
    } catch {
      if (!signal.aborted) stamp.textContent = 'Refresh failed · showing ' + clock(data.at) + ' UTC';
    } finally {
      if (!signal.aborted) refresh.disabled = false;
    }
  };

  $('#explain-close').onclick = () => dialog.close();
  dialog.onclose = () => {
    pending?.abort();
    body.replaceChildren();
    data = payload = undefined;
  };
  return {
    visible: () => dialog.open,
    close: () => dialog.close(),
    open(snapshot, request) {
      data = snapshot;
      payload = request;
      version = 'draft';
      outcome = 0;
      refresh.disabled = false;
      render();
      dialog.showModal();
      dialog.querySelector('.explain-scroll').scrollTop = 0;
    }
  };
}
