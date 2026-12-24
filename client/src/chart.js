import { clock, outcomes, price, visibleHistory } from './history.js';

const palette = ['#89e7dc', '#e9a1d2', '#f8df89'];
const color = (n, index) => palette[n === 2 ? index * 2 : index];

function trace(samples, index, x, y) {
  let path = '';
  let gap = true;
  for (const sample of samples) {
    const value = sample.prices[index];
    if (value == null) {
      gap = true;
      continue;
    }
    path += (gap ? 'M' : 'L') + x(sample.at).toFixed(1) + ',' + y(value).toFixed(1);
    gap = false;
  }
  return path;
}

export function sparkline(series, line, now) {
  const samples = visibleHistory(series, line, now, 30);
  const values = samples.flatMap(s => s.prices.slice(0, 1));
  if (!values.length) return '—';
  const low = Math.min(...values);
  const span = Math.max(.05, Math.max(...values) - low);
  const path = trace(samples, 0, t => 98 + (t - now) / 310, v => 24 - (v - low) / span * 21);
  return `<svg width="100" height="28" aria-hidden="true"><path d="${path}" fill="none" stroke="var(--accent)" stroke-linejoin="round" stroke-width="1.6"/></svg>`;
}

export function plot(container, legend, series, line, now, seconds, feeds) {
  const labels = outcomes(line.market);
  const samples = visibleHistory(series, line, now, seconds);
  const values = samples.flatMap(s => s.prices);
  const low = Math.min(...values);
  const high = Math.max(...values);
  const w = container.clientWidth;
  const h = container.clientHeight;
  const right = w - 12;
  const left = 43;
  const bottom = h - 29;
  const start = now - seconds * 1000;
  const x = t => left + (t - start) / (now - start) * (right - left);
  const tick = Math.max(.05, Math.ceil((high - low) / .2) * .05);
  const minimum = Math.floor((low - tick * .3) / tick) * tick;
  const steps = Math.max(3, Math.ceil((high - minimum) / tick + .2));
  const y = v => bottom - (v - minimum) / (steps * tick) * (bottom - 10);
  let svg = '';

  const tiles = sample => labels.map((label, i) => {
    const current = sample.prices[i];
    const previous = samples.findLast(s => s.at < sample.at && s.prices[i] !== current)?.prices[i];
    const move = current == null || previous == null ? '' : current > previous ? 'up' : 'down';
    return `<div class="quote" style="--series:${color(labels.length, i)}"><span>${label}</span>
      <strong>${price(current)}</strong><i class="${move}"></i></div>`;
  }).join('');
  legend.innerHTML = tiles(samples.at(-1));
  if (!values.length) {
    container.onpointermove = container.onpointerleave = null;
    container.innerHTML = '<div class="empty">No prices in this time window</div>';
    return;
  }
  for (let n = 0; n <= steps; n++) {
    const v = minimum + n * tick;
    svg += `<path d="M${left} ${y(v)}H${right}" class="grid"/><text x="0" y="${y(v) + 4}">${v.toFixed(2)}</text>`;
  }
  const timeTicks = w < 500 ? 3 : 6;
  for (let n = 0; n <= timeTicks; n++) {
    const t = start + (now - start) * n / timeTicks;
    const anchor = n === timeTicks ? 'end' : n === 0 ? 'start' : 'middle';
    svg += `<text x="${x(t)}" y="${h - 3}" text-anchor="${anchor}">${clock(t)}</text>`;
  }
  for (let n = 1; n < samples.length; n++) {
    const sample = samples[n];
    if (sample.selected.join() === samples[n - 1].selected.join()) continue;
    svg += `<path d="M${x(sample.at)} 10V${bottom}" stroke="var(--gold)" opacity=".55" stroke-dasharray="3 4"/>
      <path d="M${x(sample.at)} 6l4 4-4 4-4-4Z" fill="var(--gold)"/>`;
  }
  labels.forEach((_, i) => {
    const stroke = color(labels.length, i);
    const path = trace(samples, i, x, y);
    const last = line.prices[i];
    svg += `<path d="${path}" stroke="${stroke}" stroke-width="2.25" fill="none" stroke-linecap="round" stroke-linejoin="round"/>`;
    if (last != null) {
      svg += `<circle cx="${right}" cy="${y(last)}" r="7" fill="${stroke}" opacity=".16"/><circle cx="${right}" cy="${y(last)}" r="3.5" fill="${stroke}"/>`;
    }
  });

  container.innerHTML = `<svg width="100%" height="100%">${svg}</svg><div class="cursor" hidden></div><div class="tip" hidden></div>`;
  const tip = container.querySelector('.tip');
  const cursor = container.querySelector('.cursor');
  const inspect = () => {
    const px = container.hoverX;
    if (px == null) return;
    const sample = samples.findLast(s => x(s.at) <= px) ?? samples[0];
    cursor.hidden = tip.hidden = false;
    cursor.style.left = x(sample.at) + 'px';
    tip.style.left = Math.max(0, Math.min(w - 148, x(sample.at) + (px > w / 2 ? -146 : 12))) + 'px';
    const source = sample.selected.map(id => feeds.find(f => f.id === id).name).join(' + ');
    tip.innerHTML = clock(sample.at) + '<small>' + (source || 'Suspended') + '</small>' + labels.map((label, i) =>
      `<div style="color:${color(labels.length, i)}">${label}<b>${price(sample.prices[i])}</b></div>`).join('');
  };
  container.onpointermove = event => {
    container.hoverX = event.clientX - container.getBoundingClientRect().left;
    inspect();
  };
  container.onpointerleave = () => {
    container.hoverX = null;
    cursor.hidden = tip.hidden = true;
  };
  inspect();
}
