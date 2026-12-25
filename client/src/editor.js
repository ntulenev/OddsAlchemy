import { badge, icon } from './ui.js';
import { strategy } from './history.js';

const maxAgeMs = 3600000;
const number = (label, key, value, min, max, extra = '') =>
  `<label>${label}<input type="number" data-key="${key}" value="${value ?? ''}" min="${min}" max="${max}" ${extra || 'required'}></label>`;
const option = (value, label, active) => `<option value="${value}" ${value === active ? 'selected' : ''}>${label}</option>`;
const action = (name, image, label, disabled = false) =>
  `<button type="button" class="icon" data-action="${name}" title="${label}" aria-label="${label}" ${disabled ? 'disabled' : ''}>${icon(image, 15)}</button>`;

function conditions(rule, leagues) {
  const when = rule.when;
  if (!when) return '';
  const labels = { Any: 'Any score', Tied: 'Tied', HomeLeads: 'Home leads', AwayLeads: 'Away leads' };
  const guidance = when.live
    ? 'All conditions must match. Filter by competition, score and minimum goals. From minute includes the start, Until minute excludes the end.'
    : 'This rule applies before kickoff in the selected competition. Choose Live to filter by minute, score or total goals.';
  return `<div class="scope" data-guide-text="${guidance}">
    <div class="criteria">
      <label>Match phase<select data-key="live">${option(true, 'Live', when.live)}${option(false, 'Pre-match', when.live)}</select></label>
      <label>Competition<select data-key="league"><option value="">All leagues</option>${leagues.map(l => option(l, l, when.league)).join('')}</select></label>
      <label data-guide-text="If too few feeds qualify, Suspend stops pricing here. Try next rule passes this match to the next matching rule.">On insufficient feeds<select data-key="continueOnFailure">
        ${option(false, 'Suspend', rule.continueOnFailure)}${option(true, 'Try next rule', rule.continueOnFailure)}</select></label>
    </div>
    ${when.live ? `<div class="criteria score-filters">
      <label>Score<select data-key="score">${Object.entries(labels).map(([v, l]) => option(v, l, when.score)).join('')}</select></label>
      ${number('From minute', 'fromMinute', when.fromMinute, 0, 89)}
      ${number('Until minute', 'toMinute', when.toMinute, 1, 90)}
      ${number('Minimum goals', 'minGoals', when.minGoals, 0, 6)}
    </div>` : ''}
  </div>`;
}

const methods = [
  ['Priority', 'ListOrdered', 'Drag to set priority. The first eligible provider wins.'],
  ['Freshest', 'Timer', 'Newest complete market wins. Drag to break ties.'],
  ['Blend', 'Blend', 'Shares assume all enabled providers qualify.']
];

function methodsBar(rule) {
  return `<fieldset aria-label="Selection method" class="strategies">
    ${methods.map(([key, image, text]) => `<label title="${text}">
      <input type="radio" name="strategy" data-key="strategy" value="${key}" ${rule.strategy === key ? 'checked' : ''}>
      ${icon(image, 16)}${strategy(key)}</label>`).join('')}
  </fieldset>`;
}

function sourceRow(source, index, feeds, blend) {
  const feed = feeds.find(f => f.id === source.id);
  const movable = !blend && feeds.length > 1;
  return `<div class="order-row" data-source="${index}" data-feed-id="${feed.id}" ${movable ? 'data-move="source"' : ''}>
    ${blend ? '' : `<span class="grip" aria-hidden="true" title="Drag to reorder or press Alt + ↑ or ↓ on the checkbox">${movable ? icon('GripVertical', 18) : ''}</span>`}
    <label><input type="checkbox" aria-label="Enable ${feed.name}" data-key="enabled"
        ${movable ? 'aria-keyshortcuts="Alt+ArrowUp Alt+ArrowDown"' : ''} ${source.weight ? 'checked' : ''}>
      <strong>${badge(feed)}</strong></label>
    <small data-quality="${feed.id}"></small>
    ${blend ? `<input type="range" class="mix-${feed.id}" min="0" max="100" data-key="slider" aria-label="${feed.name} contribution" value="${source.weight}">
      <input type="number" data-key="weight" aria-label="${feed.name} weight" value="${source.weight}" required min="0" max="100">
      <span class="share" title="Share of enabled weights"></span>`
    : `<span class="uses"></span><div class="row">
      ${index > 1 ? action('first', 'ArrowUpToLine', 'Move ' + feed.name + ' to top') : ''}
      ${action('earlier', 'ArrowUp', 'Move ' + feed.name + ' up', index === 0)}
      ${action('later', 'ArrowDown', 'Move ' + feed.name + ' down', index === feeds.length - 1)}
    </div>`}
  </div>`;
}

export function providers(rule, feeds) {
  const blend = rule.strategy === 'Blend';
  const hint = methods.find(([key]) => key === rule.strategy)[2];
  return `<div class="weight-tools">
    <h3>${blend ? 'Provider weights' : 'Provider order'}</h3>
    ${blend ? `<button type="button" data-action="equal">Equal</button>
      <button type="button" data-action="quality">By quality</button>` : ''}
  </div>
  <p>${!blend && feeds.length === 1 ? 'One provider available.' : hint}</p>
  ${blend ? `<div id="mix" aria-hidden="true">${rule.sources.map(s => `<span class="mix-${s.id}"></span>`).join('')}</div>` : ''}
  <div id="order" class="${blend ? 'blend' : 'ordered'}"
      ${blend ? 'data-guide-text="Drag a slider or type a weight. The bar shows shares before eligibility checks. Equal evens out enabled weights. By quality uses each provider’s quality score. Zero excludes a provider."' : ''}>
    ${rule.sources.map((s, j) => sourceRow(s, j, feeds, blend)).join('')}
  </div>`;
}

export function updateProviders($, rule, feeds) {
  const total = rule.sources.reduce((sum, source) => sum + source.weight, 0);
  for (const [i, source] of rule.sources.entries()) {
    const feed = feeds.find(f => f.id === source.id);
    const label = $('#order [data-quality="' + feed.id + '"]');
    const text = feed.paused ? 'Paused' : 'Quality ' + feed.quality;
    if (label.textContent !== text) label.textContent = text;
    label.classList.toggle('off', feed.paused || feed.quality < rule.minQuality);
    if (rule.strategy === 'Blend') {
      const share = total ? (100 * source.weight / total).toFixed(1) : '0';
      const cell = $('#order [data-source="' + i + '"] .share');
      const value = Number(share) + '%';
      if (cell.textContent !== value) cell.textContent = value;
      const portion = $('#mix').children[i];
      portion.style.flexGrow = Math.max(0, source.weight);
      portion.title = feed.name + ' · ' + value;
    }
  }
}

function limits(rule, feeds) {
  const live = rule.when?.live !== false;
  const upcoming = !rule.when?.live;
  return `<details id="timing">
    <summary>Timing limits<small></small></summary>
    <div class="criteria">
      ${live ? number('Live max age (ms)', 'maxAgeMs', rule.maxAgeMs, 250, 30000) : ''}
      ${upcoming ? number('Pre-match max age (ms)', 'preMatchMaxAgeMs', rule.preMatchMaxAgeMs, 250, maxAgeMs, 'placeholder="Auto"') : ''}
      ${number('Max latency (ms)', 'maxLatencyMs', rule.maxLatencyMs, 0, 11000)}
    </div>
    ${upcoming ? '<p>Auto allows a full pre-match update cycle plus 2.5 seconds for delivery.</p>' : ''}
  </details>
  <details id="limits">
    <summary>Source limits and outliers<small></small></summary>
    ${rule.sources.map((source, j) => `<div class="criteria" data-limit="${j}">
      <strong>${feeds.find(f => f.id === source.id).name}</strong>
      ${number('Age override (ms)', 'maxAgeMs', source.maxAgeMs, 250, maxAgeMs, 'placeholder="Inherit"')}
      ${number('Max overround (%)', 'maxOverround', source.maxOverround, 0, 30, 'step="0.1" placeholder="Auto"')}
    </div>`).join('')}
    <div class="criteria">
      ${number('Max deviation (pp)', 'maxDeviation', rule.maxDeviation, 0, 100, 'step="0.1" placeholder="Off"')}
      <p>With three or more eligible feeds, exclude prices outside this distance from the median fair probability.</p>
    </div>
  </details>`;
}

const time = ms => ms == null ? 'Auto' : ms < 1000 ? ms + ' ms' : ms / 1000 + ' s';

export function updateLimits($, rule) {
  const times = [];
  if (rule.when?.live !== false) times.push('Live ' + time(rule.maxAgeMs));
  if (!rule.when?.live) times.push('Pre-match ' + time(rule.preMatchMaxAgeMs));
  times.push('Latency ' + time(rule.maxLatencyMs));
  $('#timing summary small').textContent = times.join(' · ');
  const overrides = rule.sources.filter(s => s.maxAgeMs != null || s.maxOverround != null).length;
  const summary = [];
  if (overrides) summary.push(overrides + (overrides === 1 ? ' provider' : ' providers'));
  if (rule.maxDeviation != null) summary.push('Deviation ' + rule.maxDeviation + ' pp');
  $('#limits summary small').textContent = summary.join(' · ') || 'Default';
}

export function editor(rules, index, data, limit) {
  const rule = rules[index];
  return `<div class="panel-heading">
      <h2>${rule.when ? 'Rule ' + (index + 1) : 'Default rule'}</h2><span id="rule-coverage"></span>
      <div class="row">
        ${rule.when ? action('up', 'ArrowUp', 'Move rule up', !index)
          + action('down', 'ArrowDown', 'Move rule down', index >= rules.length - 2) : ''}
        ${action('copy', 'Copy', 'Duplicate rule', rules.length >= limit)}
        ${rule.when ? action('remove', 'Trash2', 'Delete rule') : ''}
      </div>
    </div>
    <div class="edit-body">
      ${conditions(rule, data.leagues)}
      ${methodsBar(rule)}
      <div id="providers-order">${providers(rule, data.feeds)}</div>
      <div class="criteria pricing">
        ${number('Minimum quality', 'minQuality', rule.minQuality, 0, 100)}
        ${number('Required feeds', 'minSources', rule.minSources, 1, data.feeds.length)}
        ${number('Target margin (%)', 'marginPercent', rule.marginPercent, 0, 20, 'step="0.1" placeholder="Auto"')}
      </div>
      ${limits(rule, data.feeds)}
    </div>`;
}
