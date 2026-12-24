import { badge, icon } from './ui.js';
import { strategy } from './history.js';
import { condition, preset, recipeKey, title, validation } from './recipes.js';
import { createPreview } from './preview.js';

const limit = 12;
const maxAgeMs = 3600000;
const number = (label, key, value, min, max, extra = '') =>
  `<label>${label}<input type="number" data-key="${key}" value="${value ?? ''}" min="${min}" max="${max}" ${extra || 'required'}></label>`;
const option = (value, label, active) => `<option value="${value}" ${value === active ? 'selected' : ''}>${label}</option>`;
const action = (name, image, label, disabled = false) =>
  `<button type="button" class="icon" data-action="${name}" title="${label}" aria-label="${label}" ${disabled ? 'disabled' : ''}>${icon(image, 15)}</button>`;

function conditions(when, leagues) {
  if (!when) return '<p>Used when no earlier rule publishes a price. Suspends if coverage is insufficient.</p>';
  const labels = { Any: 'Any score', Tied: 'Tied', HomeLeads: 'Home leads', AwayLeads: 'Away leads' };
  return `<div class="criteria">
    <label>Match phase<select data-key="live">${option(true, 'Live', when.live)}${option(false, 'Pre-match', when.live)}</select></label>
    <label>Competition<select data-key="league"><option value="">All leagues</option>${leagues.map(l => option(l, l, when.league)).join('')}</select></label>
    ${when.live ? `<label>Score<select data-key="score">${Object.entries(labels).map(([v, l]) => option(v, l, when.score)).join('')}</select></label>
      ${number('From minute', 'fromMinute', when.fromMinute, 0, 89)}
      ${number('Until minute', 'toMinute', when.toMinute, 1, 90)}
      ${number('Minimum goals', 'minGoals', when.minGoals, 0, 6)}` : ''}
    </div>`;
}

function sourceRow(source, index, feeds) {
  const feed = feeds.find(f => f.id === source.id);
  return `<div class="order-row" data-source="${index}">
    <input type="checkbox" aria-label="Enable ${feed.name}" data-key="enabled" ${source.weight ? 'checked' : ''}>
    <strong>${badge(feed)}</strong><small data-quality="${feed.id}">Quality ${feed.quality}</small>
    <input type="range" min="0" max="100" data-key="slider" aria-label="${feed.name} contribution" value="${source.weight}">
    <input type="number" data-key="weight" aria-label="${feed.name} weight" value="${source.weight}" required min="0" max="100">
    ${action('earlier', 'ArrowUp', 'Move ' + feed.name + ' up', index === 0)}
    ${action('later', 'ArrowDown', 'Move ' + feed.name + ' down', index === feeds.length - 1)}
  </div>`;
}

export function createBuilder($, fetch, notify, getData, save, applied) {
  const preview = createPreview($, fetch);
  const drafts = new Map();
  const activePolicy = market => getData().policies.find(p => p.market === market);
  let recipe;
  let index;
  let published;
  let saving;

  function open(market, discard = false) {
    if (discard) drafts.delete(market);
    const active = activePolicy(market);
    published = recipeKey(active);
    const draft = drafts.get(market);
    recipe = draft && draft.rules[0].sources.length === getData().feeds.length
      ? draft : structuredClone(active);
    $('#rule-market').value = market;
    edit(0);
  }

  function sync(fixturesChanged) {
    const current = recipeKey(activePolicy(recipe.market));
    const rulesChanged = current !== published;
    if (rulesChanged && !drafts.has(recipe.market) && saving !== recipe) return open(recipe.market);
    published = current;
    if (rulesChanged || fixturesChanged) refresh();

    // Keep the focused input and its unfinished value intact on provider updates.
    for (const feed of getData().feeds) {
      const label = $('#order [data-quality="' + feed.id + '"]');
      const text = 'Quality ' + feed.quality;
      if (label.textContent !== text) label.textContent = text;
    }
  }

  function edit(i) {
    index = i;
    const rule = recipe.rules[i];
    const conditional = Boolean(rule.when);
    const data = getData();
    const methods = [['Priority', 'First eligible feed'], ['Freshest', 'Newest full market'], ['Blend', 'Fair probabilities']];
    $('#editor').innerHTML = `
      <div class="panel-heading"><h2>${icon('Workflow')}${conditional ? 'Rule ' + (i + 1) : 'Default rule'}</h2>
        <div class="row">${conditional ? action('up', 'ArrowUp', 'Move rule up', !i)
          + action('down', 'ArrowDown', 'Move rule down', i >= recipe.rules.length - 2) : ''}
          ${action('copy', 'Copy', 'Duplicate rule', recipe.rules.length >= limit)}
          ${conditional ? action('remove', 'Trash2', 'Delete rule') : ''}</div>
      </div>
      <div class="edit-body">
        ${conditions(rule.when, data.leagues)}
        <fieldset><legend>Selection method</legend><div class="strategies">
        ${methods.map(([key, text]) => `<label><input type="radio" name="strategy" data-key="strategy" value="${key}" ${rule.strategy === key ? 'checked' : ''}><strong>${strategy(key)}</strong><small>${text}</small></label>`).join('')}
        </div></fieldset>
        <div class="weight-tools"><h3>Feed order and weights</h3>
          <button type="button" data-action="equal">Equal</button>
          <button type="button" data-action="quality">By quality</button>
        </div>
        <p>Order sets priority. Weights control the blend. Zero excludes a feed.</p>
        <div id="order">${rule.sources.map((s, j) => sourceRow(s, j, data.feeds)).join('')}</div>
        <details id="limits" ${rule.maxDeviation != null || rule.sources.some(s => s.maxAgeMs != null || s.maxOverround != null) ? 'open' : ''}>
          <summary>Source limits and outliers</summary>
          <p>Blank limits inherit the rule age and use the standard overround check.</p>
          ${rule.sources.map((source, j) => `<div class="criteria" data-limit="${j}">
            <strong>${data.feeds.find(f => f.id === source.id).name}</strong>
            ${number('Age override (ms)', 'maxAgeMs', source.maxAgeMs, 250, maxAgeMs, 'placeholder="Inherit"')}
            ${number('Max overround (%)', 'maxOverround', source.maxOverround, 0, 30, 'step="0.1" placeholder="Auto"')}
          </div>`).join('')}
          <div class="criteria">
            ${number('Max deviation (pp)', 'maxDeviation', rule.maxDeviation, 0, 100, 'step="0.1" placeholder="Off"')}
            <p>With three or more eligible feeds, exclude prices outside this distance from the median fair probability.</p>
          </div>
        </details>
        <h3>Eligibility and pricing</h3>
        <div class="criteria">
          ${rule.when?.live === false ? '' : number('Live max age (ms)', 'maxAgeMs', rule.maxAgeMs, 250, 30000)}
          ${rule.when?.live ? '' : number('Pre-match max age (ms)', 'preMatchMaxAgeMs', rule.preMatchMaxAgeMs, 250, maxAgeMs, 'placeholder="Auto"')}
          ${number('Max latency (ms)', 'maxLatencyMs', rule.maxLatencyMs, 0, 11000)}
          ${number('Minimum quality', 'minQuality', rule.minQuality, 0, 100)}
          ${number('Required feeds', 'minSources', rule.minSources, 1, data.feeds.length)}
          ${number('Target margin (%)', 'marginPercent', rule.marginPercent, 0, 20, 'step="0.1" placeholder="Auto"')}
          <label>On insufficient feeds<select data-key="continueOnFailure" ${conditional ? '' : 'disabled'}>
            ${option(false, 'Suspend', rule.continueOnFailure)}${option(true, 'Try next rule', rule.continueOnFailure)}</select></label>
        </div>
        ${rule.when?.live ? '' : '<p class="age-hint">Auto allows one full pre-match update cycle plus 2.5 seconds for delivery.</p>'}
      </div>`;
    refresh();
  }

  function refresh() {
    const changed = published !== recipeKey(recipe);
    if (changed) drafts.set(recipe.market, recipe);
    else drafts.delete(recipe.market);
    $('#draft-status').textContent = changed ? 'Unpublished draft' : 'Published rules';
    $('#draft-status').classList.toggle('dirty', changed);
    $('#add').disabled = recipe.rules.length >= limit;
    $('#steps').innerHTML = recipe.rules.map((rule, i) =>
      `<button type="button" data-index="${i}" aria-pressed="${index === i}">
        <span class="step-index">${rule.when ? i + 1 : icon('Layers', 15)}</span>
        <span>${title(rule)}<small>${strategy(rule.strategy)} · ${rule.minSources}+ feeds</small></span>
        ${icon('ChevronRight', 15)}</button>`).join('');
    preview.refresh(recipe, validation(recipe.rules) || (!$('#rules').checkValidity() ? 'Check the highlighted limits.' : ''));
  }

  $('#rule-market').onchange = event => open(event.target.value);
  $('#discard').onclick = () => open(recipe.market, true);
  $('#steps').onclick = event => {
    const step = event.target.closest('[data-index]');
    if (step && $('#rules').reportValidity()) edit(+step.dataset.index);
  };
  $('#add').onclick = () => {
    if (!$('#rules').reportValidity()) return;
    const rules = recipe.rules;
    const next = structuredClone(rules.at(-1));
    next.when = condition();
    next.continueOnFailure = true;
    rules.splice(rules.length - 1, 0, next);
    edit(rules.length - 2);
  };
  $('.templates').onclick = event => {
    const name = event.target.closest('[data-preset]')?.dataset.preset;
    if (!name) return;
    recipe.rules = preset(name, getData().feeds);
    edit(0);
  };

  $('#editor').onclick = event => {
    const button = event.target.closest('[data-action]');
    if (!button || !$('#rules').reportValidity()) return;
    const rules = recipe.rules;
    const rule = rules[index];
    const operation = button.dataset.action;
    if (operation === 'equal' || operation === 'quality') {
      for (const source of rule.sources) {
        if (source.weight) source.weight = operation === 'equal' ? 1 :
          Math.max(1, getData().feeds.find(f => f.id === source.id).quality);
      }
      rule.strategy = 'Blend';
    } else if (operation === 'remove') {
      rules.splice(index, 1);
    } else if (operation === 'copy') {
      const copy = structuredClone(rule);
      copy.when ??= condition();
      index += rule.when ? 1 : 0;
      rules.splice(index, 0, copy);
    } else if (operation === 'up' || operation === 'down') {
      rules.splice(index, 1);
      index += operation === 'up' ? -1 : 1;
      rules.splice(index, 0, rule);
    } else {
      const from = +button.closest('[data-source]').dataset.source;
      const to = from + (operation === 'earlier' ? -1 : 1);
      rule.sources.splice(to, 0, rule.sources.splice(from, 1)[0]);
    }
    edit(index);
  };

  $('#editor').oninput = event => {
    const field = event.target;
    const key = field.dataset.key;
    if (!key) return;
    const rule = recipe.rules[index];
    const row = field.closest('[data-source]');
    const limitRow = field.closest('[data-limit]');
    if (limitRow) {
      rule.sources[+limitRow.dataset.limit][key] = field.value === '' ? null : +field.value;
    } else if (row) {
      const source = rule.sources[+row.dataset.source];
      source.weight = key === 'enabled' ? (field.checked ? 10 : 0) : +field.value;
      row.querySelector('[data-key="enabled"]').checked = source.weight > 0;
      row.querySelector('[data-key="slider"]').value = source.weight;
      if (key !== 'weight') row.querySelector('[data-key="weight"]').value = source.weight;
    } else if (key === 'live') {
      rule.when = { ...condition(field.value === 'true'), league: rule.when.league };
      return edit(index);
    } else {
      const target = rule.when && key in rule.when ? rule.when : rule;
      target[key] = key === 'continueOnFailure' ? field.value === 'true'
        : field.value === '' ? null : field.type === 'number' ? +field.value : field.value;
    }
    refresh();
  };

  $('#rules').onsubmit = async event => {
    event.preventDefault();
    if (saving) return;
    const error = validation(recipe.rules);
    if (error) return notify(error, true);
    const submitted = recipe;
    const { market } = submitted;
    const sent = recipeKey(submitted);
    const apply = $('#rules [type="submit"]');
    saving = submitted;
    apply.disabled = true;
    try {
      await save('rules', submitted, () => {
        if (recipeKey(activePolicy(market)) !== sent) return notify('Newer rules are already published.');
        notify('Market rules applied.');
        if (recipeKey(submitted) !== sent) return;
        if (drafts.get(market) === submitted) drafts.delete(market);
        if (recipe === submitted && !$('#builder').hidden) applied(market);
      });
    } finally {
      saving = undefined;
      apply.disabled = false;
    }
  };
  return { open, sync, stop: preview.stop };
}
