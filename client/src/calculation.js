import { price, strategy } from './history.js';

const number = value => Number(value.toFixed(6)).toString();
const percent = value => (value * 100).toFixed(4) + '%';

export function impliedTotal(quotes) {
  return quotes.reduce((sum, quote) => sum + 1 / quote.odds, 0);
}

function formula(label, text) {
  return `<div class="formula"><span>${label}</span><b>${text}</b></div>`;
}

function contributor(input, rule, feeds, outcome) {
  const name = feeds.find(f => f.id === input.id).name;
  const weight = rule.sources.find(s => s.id === input.id).weight;
  const total = impliedTotal(input.quotes);
  const odds = input.quotes.find(q => q.outcome === outcome).odds;
  const fair = 1 / (odds * total);
  const sum = input.quotes.map(q => '1 / ' + price(q.odds)).join(' + ');
  return {
    name, weight, fair, odds,
    html: `<div class="contribution"><strong>${name}</strong>
      <span>${sum} = ${number(total)}</span>
      <span>(1 / ${price(odds)}) / ${number(total)} = <b>${percent(fair)}</b></span></div>`
  };
}

export function calculation(line, trace, feeds, outcome, label) {
  const rule = trace.steps.at(-1).rule;
  if (!line.prices.length) {
    return `<div class="explain-result stopped"><strong>Suspended</strong><span>${line.reason}</span></div>`;
  }
  const sources = line.inputs.filter(i => line.selected.includes(i.id))
    .map(i => contributor(i, rule, feeds, outcome));
  const result = price(line.prices[outcome]);
  const blend = rule.strategy === 'Blend';
  let math;
  if (!trace.fairPrices.length) {
    math = formula('Source price', sources[0].name + ' · ' + label + ' = ' + price(sources[0].odds))
      + formula('Margin', 'No target set. Keep the provider’s original price.');
  } else {
    const fair = trace.fairPrices[outcome];
    const raw = trace.beforeRounding[outcome];
    const margin = rule.marginPercent ?? 0;
    const total = sources.reduce((sum, item) => sum + item.weight, 0);
    const weighted = sources.map(item => percent(item.fair) + ' × ' + item.weight).join(' + ');
    math = `<div class="contribution headings"><span>Source</span><span>Sum of implied probabilities</span>
      <span>${label} probability without margin</span></div>
      ${sources.map(item => item.html).join('')}`;
    if (blend) {
      math += formula('Weighted probability', `(${weighted}) / ${total} = ${percent(1 / fair)}`);
    }
    math += formula('Fair odds', `1 / ${number(1 / fair)} = ${number(fair)}`)
      + formula('Target margin · ' + margin + '%', `${number(fair)} / ${number(1 + margin / 100)} = ${number(raw)}`)
      + formula('Final rounding', `${number(raw)} → ${result} · two decimals, minimum 1.01`)
      + '<p>Intermediate values are shown rounded. The engine rounds only the final price, with ties to even.</p>';
  }
  return `<p>${line.reason}</p>${math}
    <div class="explain-result"><span>${strategy(rule.strategy)} · ${label}</span><strong>${result}</strong></div>`;
}
