import { icon } from './ui.js';
import { strategy } from './history.js';
import { condition, preset, recipeKey, title, validation } from './recipes.js';
import { editor, providers, updateLimits, updateProviders } from './editor.js';
import { createFlow } from './flow.js';
import { enableReorder } from './reorder.js';
import './flow.css';
import { createPreview } from './preview.js';

const limit = 12;

export function createBuilder($, fetch, notify, getData, save, applied) {
  const flow = createFlow($);
  const preview = createPreview($, fetch, selectRule, flow.update);
  const cancelDrag = enableReorder($('#rules'), move);
  const positions = new Map();
  const previousWeights = new WeakMap();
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
    for (const button of $('#rule-market').children) {
      button.setAttribute('aria-pressed', button.dataset.market === market);
    }
    edit(!discard && draft === recipe ? positions.get(market) : 0);
  }

  function sync(fixturesChanged) {
    const current = recipeKey(activePolicy(recipe.market));
    const rulesChanged = current !== published;
    if (rulesChanged && !drafts.has(recipe.market) && saving !== recipe) return open(recipe.market);
    published = current;
    if (rulesChanged || fixturesChanged) refresh();
    else updateProviders($, recipe.rules[index], getData().feeds);
  }

  function showRule(i, preserveLimits) {
    cancelDrag();
    const expanded = preserveLimits ? [...$('#editor').querySelectorAll('details[open]')] : [];
    index = i;
    positions.set(recipe.market, i);
    $('#editor').innerHTML = editor(recipe.rules, index, getData(), limit);
    for (const item of expanded) $('#' + item.id).open = true;
  }

  function edit(i, preserveLimits = false) {
    showRule(i, preserveLimits);
    refresh();
  }

  function jumpTo(selector) {
    const target = $(selector);
    target.focus({ preventScroll: true });
    const top = target.getBoundingClientRect().top;
    const toolbar = $('.page-heading').getBoundingClientRect();
    if (top < toolbar.height || top > toolbar.bottom + 24) {
      target.scrollIntoView({ block: 'start' });
    }
  }

  function selectRule(i) {
    if (!$('#rules').reportValidity()) return;
    if (i !== index) {
      // Selecting a step leaves the draft unchanged and its live preview usable.
      showRule(i);
      updateFields();
      for (const step of $('#steps').children) step.setAttribute('aria-pressed', +step.dataset.index === i);
      flow.update();
    }
    jumpTo('#editor');
  }

  function move(kind, from, to) {
    const rule = kind === 'rule';
    const items = rule ? recipe.rules : recipe.rules[index].sources;
    const count = items.length - (rule ? 1 : 0);
    if (from === to || from < 0 || from >= count || to < 0 || to >= count || !$('#rules').reportValidity()) return;
    const [item] = items.splice(from, 1);
    items.splice(to, 0, item);
    edit(rule ? to : index, !rule || from === index);
    const target = rule ? $('#steps').children[to] : $('#order').children[to].querySelector('input');
    target.focus({ preventScroll: true });
    target.scrollIntoView({ block: 'nearest' });
    const name = rule ? title(item) : getData().feeds.find(feed => feed.id === item.id).name;
    $('#move-status').textContent = name + ' moved to position ' + (to + 1) + ' of ' + count;
  }

  function updateFields() {
    updateProviders($, recipe.rules[index], getData().feeds);
    updateLimits($, recipe.rules[index]);
  }

  function refresh() {
    const changed = published !== recipeKey(recipe);
    if (changed) drafts.set(recipe.market, recipe);
    else drafts.delete(recipe.market);
    updateFields();
    $('#discard').disabled = !changed;
    $('#apply').disabled = !changed || Boolean(saving);
    $('#draft-status').textContent = changed ? 'Unpublished draft' : 'Published rules';
    $('#draft-status').classList.toggle('dirty', changed);
    $('#add').disabled = recipe.rules.length >= limit;
    const sortable = recipe.rules.length > 2;
    $('#steps').innerHTML = recipe.rules.map((rule, i) => {
      const movable = sortable && rule.when;
      const grip = movable ? 'GripVertical' : 'LockKeyhole';
      const hint = movable ? 'Drag to reorder or press Alt + ↑ or ↓' : rule.when ? 'First rule' : 'Default rule always runs last';
      return `<button type="button" data-index="${i}" aria-pressed="${index === i}"
          ${movable ? 'data-move="rule" aria-keyshortcuts="Alt+ArrowUp Alt+ArrowDown"' : ''} title="${hint}">
        <span class="step-index">${rule.when ? i + 1 : icon('Layers', 15)}</span>
        <span>${title(rule)}<small>${rule.strategy === 'Blend' ? 'Blend' : strategy(rule.strategy)}<span class="match-count"></span></small></span>
        <span class="grip" aria-hidden="true">${!rule.when || movable ? icon(grip, movable ? 18 : 13) : ''}</span>
      </button>`;
    }).join('');
    preview.refresh(recipe, validation(recipe.rules) || (!$('#rules').checkValidity() ? 'Check the highlighted limits.' : ''));
  }

  $('#show-preview').onclick = () => jumpTo('.results');
  $('#back-to-rule').onclick = () => jumpTo('#editor');
  $('#rules').onkeydown = event => {
    if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
      event.preventDefault();
      if (!$('#apply').disabled) $('#rules').requestSubmit($('#apply'));
    }
  };
  $('#discard').onclick = () => open(recipe.market, true);
  $('#steps').onclick = event => {
    const step = event.target.closest('[data-index]');
    if (step) selectRule(+step.dataset.index);
  };
  $('#add').onclick = () => {
    if (!$('#rules').reportValidity()) return;
    const rules = recipe.rules;
    const next = structuredClone(rules.at(-1));
    next.when = condition();
    next.continueOnFailure = true;
    rules.splice(rules.length - 1, 0, next);
    edit(rules.length - 2);
    jumpTo('#editor');
  };
  $('.templates').onclick = event => {
    const name = event.target.closest('[data-preset]')?.dataset.preset;
    if (!name) return;
    recipe.rules = preset(name, getData().feeds);
    edit(0);
    jumpTo('#editor');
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
      return edit(index, true);
    } else if (operation === 'remove') {
      rules.splice(index, 1);
    } else if (operation === 'copy') {
      const copy = structuredClone(rule);
      copy.when ??= condition();
      index += rule.when ? 1 : 0;
      rules.splice(index, 0, copy);
    } else if (operation === 'up' || operation === 'down') {
      return move('rule', index, index + (operation === 'up' ? -1 : 1));
    } else {
      const from = +button.closest('[data-source]').dataset.source;
      const to = operation === 'first' ? 0 : from + (operation === 'earlier' ? -1 : 1);
      return move('source', from, to);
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
      if (source.weight > 0) previousWeights.set(source, source.weight);
      source.weight = key === 'enabled' ? (field.checked ? previousWeights.get(source) ?? 10 : 0) : +field.value;
      row.querySelector('[data-key="enabled"]').checked = source.weight > 0;
      if (rule.strategy === 'Blend') {
        row.querySelector('[data-key="slider"]').value = source.weight;
        if (key !== 'weight') row.querySelector('[data-key="weight"]').value = source.weight;
      }
    } else if (key === 'strategy') {
      rule.strategy = field.value;
      $('#providers-order').innerHTML = providers(rule, getData().feeds);
    } else if (key === 'live') {
      rule.when = { ...condition(field.value === 'true'), league: rule.when.league };
      return edit(index, true);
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
    const apply = $('#apply');
    saving = submitted;
    apply.disabled = true;
    try {
      await save('rules', submitted, () => {
        if (recipeKey(activePolicy(market)) !== sent) return notify('Newer rules are already published.');
        notify('Market rules applied.');
        if (recipeKey(submitted) !== sent) return;
        if (drafts.get(market) === submitted) drafts.delete(market);
        if (recipe === submitted && !$('#builder').hidden) applied();
      });
    } finally {
      saving = undefined;
      apply.disabled = !drafts.has(recipe.market);
    }
  };
  return { open, sync, stop() { cancelDrag(); preview.stop(); flow.update([]); } };
}
