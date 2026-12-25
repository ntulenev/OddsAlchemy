import './guide.css';
import './luna.css';
import { highlightColumns } from './guide-columns.js';
import { topics } from './topics.js';

const seenKey = 'oddsAlchemy.luna.seen';

// Claim the first visit only after the board has loaded successfully.
export function claimFirstVisit(window) {
  try {
    if (window.localStorage.getItem(seenKey) !== null) return false;
    window.localStorage.setItem(seenKey, '1');
    return true;
  } catch {
    // When browser storage is blocked, the guide remains available on demand.
    return false;
  }
}

export function createGuide({ document, window, links, builder }) {
  const $ = selector => document.querySelector(selector);
  const companion = $('#companion');
  const panel = $('#guide');
  const luna = panel.querySelector('.luna');

  // Keep the original portrait until the full sheet is ready, including on slow connections.
  const reactions = new window.Image();
  reactions.src = '/luna-reactions.png';
  reactions.decode().then(() => {
    document.body.style.setProperty('--luna-art', 'url("' + reactions.src + '")');
    document.body.classList.add('luna-ready');
  }).catch(() => { /* Leave the original portrait visible if the sheet fails to load. */ });

  const topic = $('#guide-topic');
  const use = $('#guide-use');
  const back = $('#guide-back');
  const next = $('#guide-next');
  const dialog = $('#explanation');
  const help = $('#explain-help');
  const firstMatch = '#preview [data-explain]';
  const steps = [];
  let page;
  let index;
  let highlighted;
  let expanded;
  let columns;
  let standalone = false;

  for (const link of links) {
    const route = link.hash.slice(2);
    const group = document.createElement('optgroup');
    group.label = link.textContent;
    topics[route].forEach(([name, selector, pose, text, options], position) => {
      const option = document.createElement('option');
      option.value = steps.length;
      option.textContent = name;
      group.append(option);
      steps.push({ route, selector, pose, text, position, ...options, inside: selector.startsWith('#explanation ') });
    });
    topic.append(group);
  }
  const intro = steps.findIndex(step => step.selector === firstMatch);
  const firstDetail = steps.findIndex(step => step.inside);
  const lastDetail = steps.findLastIndex(step => step.inside);
  const afterMethods = steps.findLastIndex(step => step.method) + 1;

  // A modal makes its siblings inert. Move the same guide into the dialog for this part.
  function dock(inDialog) {
    if (inDialog === dialog.contains(panel)) return;
    if (inDialog) dialog.append(panel);
    else companion.after(panel);
    help.setAttribute('aria-expanded', String(inDialog));
    document.documentElement.style.removeProperty('--guide-space');
  }

  function clearHighlight() {
    highlighted?.classList.remove('guide-target');
    highlighted = null;
    columns?.clear();
    columns = null;
  }

  function pointToControl() {
    if (panel.hidden || steps[index].route !== page) return;
    const step = steps[index];
    if (expanded && !expanded.contains($(step.selector))) {
      expanded.open = false;
      expanded = null;
    }
    if (page === 'builder') builder.showMethod(step.method);
    use.hidden = !step.method;
    const trigger = $(firstMatch);
    if (step.inside && !dialog.open && trigger && !trigger.disabled) trigger.click();
    const waiting = step.inside && !dialog.open;
    const inDialog = step.inside && dialog.open;
    dock(inDialog);
    clearHighlight();
    let target = waiting ? null : $(step.selector);
    if (!target && step.fallback) target = $(step.fallback);
    const needsPreview = !target && (waiting || step.selector.startsWith('#preview '));
    if (needsPreview) target = $('#preview');
    if (step.columns) {
      columns = highlightColumns(target, step.columns);
      target = columns.marker;
    }
    const method = step.method || target?.matches('.strategies')
      ? $('.strategies label:has(:checked)').textContent.trim() : null;
    const context = inDialog ? 'Odds explained' : $('#page-title').textContent;
    $('#guide-page').textContent = step.method ? 'Preview · ' + method : context + (method ? ' · Using ' + method : '');
    luna.dataset.pose = needsPreview || target?.matches('.explain-result.stopped') ? 'think' : step.pose;
    const text = needsPreview
      ? 'I need a valid preview for this step. Check the draft settings or wait for prices to arrive.'
      : target?.dataset.guideText ?? step.text;
    if ($('#guide-text').textContent !== text) $('#guide-text').textContent = text;
    const details = target?.closest('details');
    if (details && !details.open) {
      details.open = true;
      expanded = details;
    }
    highlighted = target;
    target?.classList.add('guide-target');
    if (!inDialog) document.documentElement.style.setProperty('--guide-space', panel.offsetHeight + 44 + 'px');
    const room = inDialog ? $('.explain-scroll').clientHeight : panel.getBoundingClientRect().top;
    const tall = target?.offsetHeight > room - 24;
    if (tall) $('#guide-page').textContent += ' · Scroll for more ↓';
    const controls = step.method && target?.closest('#providers-order');
    const region = controls && controls.offsetHeight < room - 50 ? controls : target;
    region?.scrollIntoView({ block: tall ? 'start' : 'nearest', inline: 'nearest' });
  }

  function show() {
    const step = steps[index];
    if (!step.inside) {
      standalone = false;
      dock(false);
      if (dialog.open) dialog.close();
    }
    topic.value = index;
    $('#guide-progress').textContent = standalone
      ? (index - firstDetail + 1) + ' of ' + (lastDetail - firstDetail + 1)
      : (step.position + 1) + ' of ' + topics[page].length;
    back.disabled = index === 0 || (standalone && index === firstDetail);
    next.textContent = index === steps.length - 1 || (standalone && index === lastDetail)
      ? 'Finish' : steps[index + 1].route === page ? 'Next' : 'Next page';
    panel.scrollTop = 0;
    pointToControl();
  }

  function enter(route) {
    page = route;
    if (steps[index]?.route !== page || panel.hidden) {
      index = steps.findIndex(step => step.route === page);
    }
    if (panel.hidden) companion.hidden = false;
    else show();
  }

  function close() {
    clearHighlight();
    if (expanded) expanded.open = false;
    expanded = null;
    panel.hidden = true;
    if (page === 'builder') builder.showMethod();
    dock(false);
    standalone = false;
    document.documentElement.style.removeProperty('--guide-space');
    companion.hidden = false;
    companion.setAttribute('aria-expanded', 'false');
    companion.classList.add('quiet');
    if (steps[index].inside) index = intro;
    (dialog.open ? help : companion).focus({ preventScroll: true });
  }

  function move(to) {
    if (to === steps.length) {
      close();
      enter(page);
      return;
    }
    index = to;
    if (steps[index].route === page) {
      show();
      if (!panel.contains(document.activeElement)) topic.focus({ preventScroll: true });
    } else window.location.hash = '/' + steps[index].route;
  }

  function open() {
    companion.hidden = true;
    companion.setAttribute('aria-expanded', 'true');
    panel.hidden = false;
    show();
    topic.focus({ preventScroll: true });
  }

  // Intercept tab choices before the normal editor writes them to the draft.
  $('#editor').addEventListener('input', event => {
    if (panel.hidden || event.target.name !== 'strategy') return;
    if (!steps[index].method && !highlighted?.matches('.strategies')) return;
    const chosen = steps.findIndex(step => step.method === event.target.value);
    if (chosen >= 0) {
      event.stopPropagation();
      index = chosen;
      show();
      $('.strategies input:checked').focus({ preventScroll: true });
    }
  }, { capture: true });

  use.onclick = () => {
    if (builder.keepMethod()) move(afterMethods);
  };
  companion.onclick = open;
  help.onclick = () => {
    if (!panel.hidden) {
      close();
      return;
    }
    standalone = true;
    index = firstDetail;
    open();
  };
  dialog.addEventListener('toggle', () => {
    if (panel.hidden || page !== 'builder') return;
    if (dialog.open && !steps[index].inside) move(firstDetail);
    else if (!dialog.open && steps[index].inside) {
      if (standalone) close();
      else move(intro);
    }
  });
  companion.onblur = companion.onpointerenter = () => companion.classList.remove('quiet');
  topic.onchange = () => move(+topic.value);
  back.onclick = () => move(index - 1);
  next.onclick = () => standalone && index === lastDetail ? close() : move(index + 1);
  $('#guide-close').onclick = close;
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    if (!panel.hidden) {
      if (dialog.open) event.preventDefault();
      close();
    } else if (companion.matches(':hover, :focus-visible')) companion.classList.add('quiet');
  });
  window.addEventListener('resize', pointToControl);

  // A preview tick or a change to the selected outcome replaces the highlighted control.
  const redraw = new window.MutationObserver(() => {
    if (panel.hidden || (dialog.contains(panel) && !dialog.open)) return;
    const step = steps[index];
    const resolved = step.fallback && highlighted?.matches(step.fallback) && $(step.selector);
    if (resolved || (highlighted && !highlighted.isConnected) || (highlighted === $('#preview') && $(firstMatch))) {
      pointToControl();
    }
  });
  for (const selector of ['#editor', '#profiles', '#preview', '#explanation-body']) {
    redraw.observe($(selector), { childList: true, subtree: selector === '#editor' });
  }
  return { enter, open };
}
