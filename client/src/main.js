import '@fontsource-variable/inter/wght.css';
import './site.css';
import './studio.css';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { clock, mergeHistory } from './history.js';
import { inputs, output } from './dashboard.js';
import { profiles } from './forms.js';
import { icon } from './ui.js';
import { createBuilder } from './builder.js';
import { claimFirstVisit, createGuide } from './guide.js';

function createWorkspace({ document, window, fetch }) {
  const $ = query => document.querySelector(query);
  const links = [...document.querySelectorAll('nav a')];
  const view = { fixture: 1, market: 'Winner', seconds: 60 };
  const series = new Map();
  const builder = createBuilder($, fetch, notify, () => current, save, () => {
    window.location.hash = '/output';
  });
  let current;
  let frozen;
  let page;
  let messageTimer;
  let ready = false;
  const hub = new HubConnectionBuilder().withUrl('/live').configureLogging(LogLevel.Warning)
    .withAutomaticReconnect().build();

  for (const element of document.querySelectorAll('[data-icon]')) {
    element.outerHTML = icon(element.dataset.icon);
  }
  const guide = createGuide({ document, window, links, builder });

  function notify(message, error = false) {
    clearTimeout(messageTimer);
    $('#message').textContent = message;
    $('#message').classList.toggle('error', error);
    $('#message').hidden = false;
    messageTimer = setTimeout(() => { $('#message').hidden = true; }, 3500);
  }

  function render(initialize = false) {
    if (!current) return;
    const data = frozen?.data ?? current;
    const [active] = data.fixtures;
    if (!data.fixtures.some(f => f.id === view.fixture)) view.fixture = active.id;
    const fixturesChanged = $('#fixture').dataset.live !== String(active.id);
    if (fixturesChanged) {
      $('#fixture').dataset.live = active.id;
      const options = data.fixtures.map(f => {
        const status = f.id === active.id ? 'Live' : 'Pre-match · ' + clock(f.kickoff) + ' UTC';
        return `<option value="${f.id}">${f.home} vs ${f.away} · ${status}</option>`;
      }).join('');
      $('#fixture').innerHTML = $('#compare-fixture').innerHTML = options;
    }
    $('#clock').textContent = clock(data.at) + ' UTC';
    $('#live').textContent = !ready ? 'Connecting' : frozen ? 'Paused' : 'Live';
    $('#live').classList.toggle('online', ready && !frozen);
    $('#freeze').innerHTML = frozen ? icon('Play', 15) + 'Resume view' : icon('Pause', 15) + 'Pause view';
    if (page === 'output') output($, data, view, frozen?.series ?? series);
    if (page === 'inputs') inputs($, data, view);
    if (page === 'builder') {
      if (initialize) builder.open(view.market);
      else builder.sync(fixturesChanged);
    }
    if (page === 'providers') profiles($, data, !$('#profiles').childElementCount);
  }

  function navigate() {
    builder.stop();
    page = window.location.hash.slice(2);
    if (page === 'simulator') page = 'providers';
    if (!links.some(link => link.hash === '#/' + page)) page = 'builder';
    frozen = null;
    for (const link of links) {
      const area = link.hash.slice(2);
      const active = area === page;
      link.setAttribute('aria-current', active ? 'page' : 'false');
      $('#' + area).hidden = !active || !current;
      if (active) {
        $('#page-title').textContent = link.textContent;
        document.title = link.textContent + ' · OddsAlchemy';
      }
    }
    $('#freeze').hidden = !current || !['inputs', 'output'].includes(page);
    $('#edit').hidden = !current || page !== 'output';
    window.scrollTo(0, 0);
    render(true);
    if (current) guide.enter(page);
  }

  function update(data) {
    if (current && data.revision < current.revision) return;
    mergeHistory(series, data);
    current = data;
    if (!frozen) render();
  }

  async function synchronize() {
    const response = await fetch('/api/board', { cache: 'no-store' });
    if (!response.ok) throw new Error('Unable to load prices.');
    const data = await response.json();
    $('#version').textContent = data.version ? 'v' + data.version : '';
    const welcome = !current && claimFirstVisit(window);
    if (welcome && !window.location.hash) {
      window.history.replaceState(window.history.state, '', links[0].hash);
    }
    series.clear();
    current = undefined;
    frozen = null;
    ready = true;
    delete $('#fixture').dataset.live;
    $('#profiles').replaceChildren();
    $('#feed-filter').innerHTML = '<option value="0">All feeds</option>' +
      data.feeds.map(f => `<option value="${f.id}">${f.name}</option>`).join('');
    $('#loading').hidden = true;
    page = undefined;
    update(data);
    navigate();
    if (welcome) guide.open();
  }

  async function save(path, payload, success) {
    if (!ready) return notify('Reconnect before making changes.', true);
    try {
      const response = await fetch('/api/' + path, {
        method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload)
      });
      if (!response.ok) {
        const problem = await response.json().catch(() => null);
        throw new Error(problem?.detail || 'Check the settings and try again.');
      }
      frozen = null;
      update(await response.json());
      success();
    } catch (error) {
      notify(error.message, true);
    }
  }

  $('#freeze').onclick = () => {
    frozen = frozen ? null : { data: current, series: structuredClone(series) };
    render();
  };
  $('#rule-market').onclick = event => {
    const market = event.target.closest('[data-market]')?.dataset.market;
    if (market && market !== view.market) {
      view.market = market;
      builder.open(market);
    }
  };
  $('#market').onclick = event => {
    if (event.target.dataset.market) view.market = event.target.dataset.market;
    render();
  };
  $('#period').onclick = event => {
    if (event.target.dataset.range) view.seconds = +event.target.dataset.range;
    render();
  };
  $('#fixture').onchange = $('#compare-fixture').onchange = event => {
    view.fixture = +event.target.value;
    render();
  };
  $('#compare-market').onchange = event => {
    view.market = event.target.value;
    render();
  };
  $('#overview').onclick = event => {
    const row = event.target.closest('[data-match]');
    if (!row) return;
    view.fixture = +row.dataset.match;
    render();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };
  $('#feed-filter').onchange = $('#search').oninput = () => render();

  $('#profiles').onsubmit = event => {
    event.preventDefault();
    const form = event.target;
    const feed = current.feeds.find(f => f.id === +form.dataset.id);
    const fields = form.elements;
    save('feeds', { ...feed, latencyMs: +fields.latencyMs.value, intervalMs: +fields.intervalMs.value,
      preMatchIntervalSeconds: +fields.preMatchIntervalSeconds.value,
      quality: +fields.quality.value, partial: fields.partial.value === 'true' },
    () => notify(feed.name + ' profile updated.'));
  };
  $('#reset').onclick = () => save('profiles/reset', {}, () => {
    profiles($, current, true);
    notify('Default profiles restored.');
  });
  document.addEventListener('click', event => {
    const button = event.target.closest('[data-feed]');
    if (!button) return;
    event.preventDefault();
    const feed = current.feeds.find(f => f.id === +button.dataset.feed);
    save('feeds', { ...feed, paused: !feed.paused }, () =>
      notify(feed.name + (feed.paused ? ' resumed.' : ' paused.')));
  });

  window.addEventListener('hashchange', navigate);
  window.addEventListener('resize', () => render());
  function offline() {
    ready = false;
    $('#live').classList.remove('online');
    $('#live').textContent = 'Reconnecting';
    if (!current) $('#loading').textContent = 'Waiting for data providers. Retrying…';
  }
  async function connect() {
    try {
      if (hub.state === 'Disconnected') await hub.start();
      await synchronize();
    } catch {
      offline();
      setTimeout(connect, 2000);
    }
  }
  hub.on('Board', data => { if (ready) update(data); });
  hub.onreconnecting(offline);
  hub.onreconnected(connect);
  hub.onclose(() => { offline(); setTimeout(connect, 2000); });
  navigate();
  connect();
}

createWorkspace({ document, window, fetch: window.fetch.bind(window) });
