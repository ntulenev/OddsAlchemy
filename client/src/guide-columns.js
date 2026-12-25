// The comparison table replaces its cells on every tick. Keep the outline
// outside the table and find its edges by name for both two- and three-way markets.
export function highlightColumns(table, [start, end]) {
  const scroller = table.parentElement;
  const previous = scroller.scrollLeft;
  const marker = table.ownerDocument.createElement('span');
  marker.className = 'guide-columns';
  marker.setAttribute('aria-hidden', 'true');
  scroller.append(marker);

  function align() {
    const headers = [...table.tHead.rows[0].cells];
    const first = headers.find(cell => cell.textContent === start);
    const last = headers.find(cell => cell.textContent === end);
    // Keep the provider name and these columns together on narrow screens.
    for (const row of table.rows) {
      for (const cell of row.cells) {
        if (cell.cellIndex >= first.cellIndex && cell.cellIndex <= last.cellIndex) {
          cell.classList.add('guide-column');
        }
      }
    }
    const left = first.offsetLeft;
    const right = last.offsetLeft + last.offsetWidth;
    marker.style.left = left + 'px';
    marker.style.width = right - left + 'px';
    marker.style.height = table.offsetHeight + 'px';
    return right;
  }

  scroller.scrollLeft = Math.max(0, align() - scroller.clientWidth);
  const observer = new MutationObserver(align);
  observer.observe(table, { childList: true });
  return {
    marker,
    clear() {
      observer.disconnect();
      marker.remove();
      table.querySelectorAll('.guide-column').forEach(cell => cell.classList.remove('guide-column'));
      scroller.scrollLeft = previous;
    }
  };
}
