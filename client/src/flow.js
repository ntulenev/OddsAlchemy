import { icon } from './ui.js';
import { strategy } from './history.js';

// Use the engine's final step and its selected feeds, including fallback and suspension.
export function routeSummary({ draft, active, draftTrace, feeds }) {
  const names = line => line.selected.map(id => feeds.find(feed => feed.id === id).name);
  const old = names(active);
  const current = names(draft);
  const changed = old.length !== current.length || old.some(name => !current.includes(name));
  const method = strategy(draftTrace.steps.at(-1).rule.strategy);
  const origin = current.length ? method + ' · ' + current.join(' + ') : draft.reason;
  const previous = old.join(' + ') || 'Suspended';
  const difference = changed
    ? `<span class="old-source" title="Published · ${previous}">${previous}</span>${icon('ArrowRight', 13)}` : '';
  return `<small class="source-route" title="${origin}">${difference}<span>${origin}</span></small>`;
}

export function rulePath({ draft, draftTrace }) {
  const prior = draftTrace.steps.slice(0, draft.ruleIndex);
  if (!prior.length) return '';
  const fallback = prior.some(step => step.matched);
  const details = prior.map((step, i) => 'Rule ' + (i + 1) + ' · ' +
    (step.matched ? 'Insufficient feeds' : step.mismatch)).join('&#10;');
  const label = fallback ? 'Fallback' : prior.length + ' skipped';
  return `<span class="prior-rules ${fallback ? 'off' : ''}" title="${details}">${label} ${icon('ArrowRight', 12)}</span>`;
}

const matches = count => count === 1 ? '1 match' : count + ' matches';

export function createFlow($) {
  const studio = $('.studio');
  const links = $('#connections');
  const window = studio.ownerDocument.defaultView;
  let frame;
  let results = [];
  let previousPaths = '';

  function draw() {
    frame = undefined;
    if (!results.length || !studio.offsetWidth) return;
    const origin = studio.getBoundingClientRect();
    const editor = $('#editor').getBoundingClientRect();
    const targets = $('.results').getBoundingClientRect();
    const nav = $('.rule-nav').getBoundingClientRect();
    const paths = [];
    function connect(x1, start, x2, end, color) {
      if (!start || !end || x2 <= x1) return;
      const a = start.getBoundingClientRect();
      const b = end.getBoundingClientRect();
      const left = x1 - origin.left;
      const right = x2 - origin.left;
      const y1 = a.top + a.height / 2 - origin.top;
      const y2 = b.top + b.height / 2 - origin.top;
      const bend = (right - left) * .75;
      paths.push(`<g class="${color}">
        <path d="M${left} ${y1} C${left + bend} ${y1},${right - bend} ${y2},${right} ${y2}"/>
        <circle cx="${left}" cy="${y1}" r="3.5"/><circle cx="${right}" cy="${y2}" r="3.5"/>
      </g>`);
    }

    connect(nav.right, $('#steps [aria-pressed=true]'), editor.left, $('#editor .panel-heading'), 'rule-wire');
    for (const article of $('#preview').querySelectorAll('article[data-route]')) {
      const feed = article.dataset.route;
      const start = feed === 'blend' ? $('#mix') : feed === 'suspended'
        ? $('.pricing') : $('#order [data-feed-id="' + feed + '"]');
      connect(editor.right, start, targets.left, article.querySelector('.predictions'),
        feed === 'suspended' ? 'stopped' : 'priced');
    }
    const markup = paths.join('');
    if (previousPaths !== markup) links.innerHTML = markup;
    previousPaths = markup;
  }

  function schedule() {
    if (!frame && results.length) frame = window.requestAnimationFrame(draw);
  }

  function update(lines = results) {
    results = lines;
    if (!$('#order')) return;
    const selected = $('#steps [aria-pressed=true]');
    const index = Number(selected?.dataset.index);
    const relevant = lines.filter(line => line.draft.ruleIndex === index);
    for (const step of $('#steps').children) {
      const count = lines.filter(line => line.draft.ruleIndex === +step.dataset.index).length;
      step.querySelector('.match-count').textContent = lines.length ? ' · ' + matches(count) : '';
    }
    for (const row of $('#order').children) {
      const count = relevant.filter(line => line.draft.selected.includes(+row.dataset.feedId)).length;
      row.classList.toggle('contributing', count > 0);
      const uses = row.querySelector('.uses');
      if (uses) uses.textContent = count ? matches(count) : '';
    }
    const summary = $('#rule-coverage');
    summary.textContent = lines.length ? matches(relevant.length) : '';
    if (!lines.length) {
      previousPaths = '';
      links.replaceChildren();
      for (const article of $('#preview').querySelectorAll('[data-route]')) delete article.dataset.route;
      return;
    }

    const articles = $('#preview').querySelectorAll('article');
    lines.forEach(({ draft, draftTrace }, i) => {
      const article = articles[i];
      if (draft.ruleIndex !== index) {
        delete article.dataset.route;
        return;
      }
      article.dataset.route = !draft.prices.length ? 'suspended'
        : draftTrace.steps.at(-1).rule.strategy === 'Blend' ? 'blend' : draft.selected[0];
    });
    schedule();
  }

  const resize = new window.ResizeObserver(schedule);
  for (const element of [studio, $('.rule-nav'), $('#editor'), $('.results')]) resize.observe(element);
  window.addEventListener('scroll', schedule, { passive: true });
  return { update };
}
