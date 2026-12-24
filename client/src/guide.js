import './guide.css';
import { topics } from './topics.js';

export function createGuide({ document, window, links }) {
  const $ = selector => document.querySelector(selector);
  const companion = $('#companion');
  const panel = $('#guide');
  const topic = $('#guide-topic');
  const back = $('#guide-back');
  const next = $('#guide-next');
  const steps = [];
  let page;
  let index;
  let highlighted;
  let expanded;

  for (const link of links) {
    const route = link.hash.slice(2);
    const group = document.createElement('optgroup');
    group.label = link.textContent;
    topics[route].forEach(([name, selector, text], position) => {
      const option = document.createElement('option');
      option.value = steps.length;
      option.textContent = name;
      group.append(option);
      steps.push({ route, selector, text, position });
    });
    topic.append(group);
  }

  function pointToControl() {
    if (panel.hidden || steps[index].route !== page) return;
    const target = $(steps[index].selector);
    highlighted?.classList.remove('guide-target');
    if (expanded && !expanded.contains(target)) {
      expanded.open = false;
      expanded = null;
    }
    const details = target?.closest('details');
    if (details && !details.open) {
      details.open = true;
      expanded = details;
    }
    highlighted = target;
    target?.classList.add('guide-target');
    document.documentElement.style.setProperty('--guide-space', panel.offsetHeight + 44 + 'px');
    target?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  }

  function show() {
    const step = steps[index];
    topic.value = index;
    $('#guide-page').textContent = $('#page-title').textContent;
    $('#guide-text').textContent = step.text;
    $('#guide-progress').textContent = (step.position + 1) + ' of ' + topics[page].length;
    back.disabled = index === 0;
    next.textContent = index === steps.length - 1 ? 'Finish'
      : steps[index + 1].route === page ? 'Next' : 'Next page';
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
    highlighted?.classList.remove('guide-target');
    if (expanded) expanded.open = false;
    expanded = null;
    panel.hidden = true;
    document.documentElement.style.removeProperty('--guide-space');
    companion.hidden = false;
    companion.setAttribute('aria-expanded', 'false');
    companion.classList.add('quiet');
    companion.focus({ preventScroll: true });
  }

  function move(to) {
    if (to === steps.length) {
      close();
      enter(page);
      return;
    }
    index = to;
    if (steps[index].route === page) show();
    else window.location.hash = '/' + steps[index].route;
  }

  companion.onclick = () => {
    companion.hidden = true;
    companion.setAttribute('aria-expanded', 'true');
    panel.hidden = false;
    show();
    topic.focus({ preventScroll: true });
  };
  companion.onblur = companion.onpointerenter = () => companion.classList.remove('quiet');
  topic.onchange = () => move(+topic.value);
  back.onclick = () => move(index - 1);
  next.onclick = () => move(index + 1);
  $('#guide-close').onclick = close;
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    if (!panel.hidden) close();
    else if (companion.matches(':hover, :focus-visible')) companion.classList.add('quiet');
  });
  window.addEventListener('resize', pointToControl);
  // Switching rules or restoring profiles replaces those controls in place.
  const redraw = new window.MutationObserver(() => {
    if (highlighted && !highlighted.isConnected) pointToControl();
  });
  redraw.observe($('#editor'), { childList: true });
  redraw.observe($('#profiles'), { childList: true });
  return { enter };
}
