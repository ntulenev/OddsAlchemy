import { badge, toggle } from './ui.js';

export function profiles($, data, initialize) {
  const root = $('#profiles');
  if (initialize) {
    root.innerHTML = data.feeds.map(feed =>
      `<form class="profile" data-id="${feed.id}" aria-label="${feed.name} settings">
        <div class="profile-name"><strong>${badge(feed)}</strong><span></span></div>
        <label><span class="in-play">Live interval (ms)</span><input name="intervalMs" type="number" min="250" max="5000" value="${feed.intervalMs}" required></label>
        <label><span class="pre">Pre-match interval (s)</span><input name="preMatchIntervalSeconds" type="number" min="1" max="600" value="${feed.preMatchIntervalSeconds}" required></label>
        <label>Latency (ms)<input name="latencyMs" type="number" min="0" max="10000" value="${feed.latencyMs}" required></label>
        <label>Quality (0–100)<input name="quality" type="number" min="0" max="100" value="${feed.quality}" required></label>
        <label>Update mode<select name="partial">
          <option value="false">Full market</option><option value="true" ${feed.partial ? 'selected' : ''}>Single outcome</option>
        </select></label>
        <div class="row"><button type="submit" class="primary">Apply</button><span class="toggle"></span></div>
      </form>`).join('');
  }
  for (const form of root.children) {
    const feed = data.feeds.find(f => f.id === +form.dataset.id);
    // Keep other viewers in sync without replacing an unfinished edit.
    for (const field of form.querySelectorAll('input, select')) {
      const value = String(feed[field.name]);
      if (field.dataset.saved === value) continue;
      if (field.value === field.dataset.saved) field.value = value;
      field.dataset.saved = value;
    }
    if (form.dataset.paused === String(feed.paused)) continue;
    form.dataset.paused = feed.paused;
    form.querySelector('.profile-name > span').innerHTML = feed.paused ? '<span class="off">Paused</span>' : '<span class="provider">Online</span>';
    form.querySelector('.toggle').innerHTML = toggle(feed);
  }
}
