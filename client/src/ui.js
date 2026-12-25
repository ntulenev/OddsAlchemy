import {
  createElement, ChartSpline, Radio, Workflow, SlidersHorizontal, GitFork, ArrowUpRight,
  Search, Check, ChevronDown, ChevronRight, Pause, Play, Activity, FlaskConical, ArrowUp, X,
  ArrowDown, CircleCheck, CircleAlert, Plus, Timer, RotateCcw, ArrowUpToLine, ListOrdered, Blend,
  GripVertical, LockKeyhole, ArrowRight, Split, ShieldCheck, Copy, Trash2, ChevronUp, Layers
} from 'lucide';

const icons = { ChartSpline, Radio, Workflow, SlidersHorizontal, GitFork, ArrowUpRight,
  Search, Check, ChevronDown, ChevronRight, Pause, Play, Activity, FlaskConical, ArrowUp, X,
  ArrowDown, CircleCheck, CircleAlert, Plus, Timer, RotateCcw, ArrowUpToLine, ListOrdered, Blend,
  GripVertical, LockKeyhole, ArrowRight, Split, ShieldCheck, Copy, Trash2, ChevronUp, Layers };

export const icon = (name, size = 17) => createElement(icons[name], {
  width: size, height: size, 'stroke-width': 1.8, 'aria-hidden': 'true'
}).outerHTML;

export function badge(feed) {
  return `<span class="feed-id color-${feed.id % 3}">${feed.name.slice(0, 1)}</span>${feed.name}`;
}

export function toggle(feed) {
  const title = (feed.paused ? 'Resume ' : 'Pause ') + feed.name;
  return `<button type="button" class="icon" data-feed="${feed.id}" aria-label="${title}" title="${title}">${icon(feed.paused ? 'Play' : 'Pause', 15)}</button>`;
}

export function fixtureName(fixture) {
  return `<span class="club">${fixture.home}</span> <span class="vs">vs</span> <span class="club">${fixture.away}</span>`;
}

export function crest(id, away) {
  const colors = ['#697ffd', '#f25863', '#efbe53', '#51b7f2', '#55c396', '#ab6cf0', '#ed7e4f', '#b94778', '#4babe8', '#5167d1'];
  const fill = colors[((id - 1) * 2 + Number(away)) % colors.length];
  const shield = 'M13 1 24 5V14C24 21 18 26 13 29 8 26 2 21 2 14V5Z';
  return `<svg viewBox="0 0 26 30" class="crest" aria-hidden="true">
    <path d="${shield}" fill="${fill}" stroke="${fill}" stroke-width="1.5"/>
    <path d="M13 3 22 6V14Q22 21 13 26Q4 21 4 14V6Z" fill="none" stroke="#fff" opacity=".85"/>
    ${away
      ? '<path fill="#fff" d="M6 10l4 2 3-5 3 5 4-2-2 7H8zm2 8h10v1H8Z"/>'
      : '<path fill="#fff" d="M6 7h3v13l-3-4zm5-1h4v17h-4zm6 1h3v9l-3 4Z"/>'}
  </svg>`;
}

export function table(head, rows) {
  return `<thead><tr>${head.map(h => '<th>' + h + '</th>').join('')}</tr></thead>
    <tbody>${rows.join('') || `<tr><td class="empty" colspan="${head.length}">No matching records</td></tr>`}</tbody>`;
}

export function cells(values) {
  return values.map(item => '<td>' + item + '</td>').join('');
}
