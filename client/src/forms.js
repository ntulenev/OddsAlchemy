import { badge, toggle } from './ui.js';

export function profiles($, data, initialize) {
  const root = $('#profiles');
  if (initialize) {
    root.innerHTML = data.feeds.map(feed =>
      `<form class="profile" data-id="${feed.id}">
        <div class="profile-name"><strong>${badge(feed)}</strong><span></span></div>
        <label>Latency (ms)<input name="latency" type="number" min="0" max="10000" value="${feed.latencyMs}" required></label>
        <label>Interval (ms)<input name="interval" type="number" min="250" max="5000" value="${feed.intervalMs}" required></label>
        <label>Quality<input name="quality" type="number" min="0" max="100" value="${feed.quality}" required></label>
        <label>Updates<select name="partial">
          <option value="false">Full market</option><option value="true" ${feed.partial ? 'selected' : ''}>Single outcome</option>
        </select></label>
        <div class="row"><button type="submit" class="primary">Apply</button><span class="toggle"></span></div>
      </form>`).join('');
  }
  for (const form of root.children) {
    const feed = data.feeds.find(f => f.id === +form.dataset.id);
    if (form.dataset.paused === String(feed.paused)) continue;
    form.dataset.paused = feed.paused;
    form.querySelector('.profile-name > span').innerHTML = feed.paused ? '<span class="off">Paused</span>' : '<span class="provider">Online</span>';
    form.querySelector('.toggle').innerHTML = toggle(feed);
  }
}
