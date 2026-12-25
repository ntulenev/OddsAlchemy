// Move only after a drop. During a drag, every position is relative to the
// original list so live price updates cannot change the pending draft.
export function enableReorder(root, move) {
  const document = root.ownerDocument;
  const window = document.defaultView;
  let cancel;

  root.addEventListener('keydown', event => {
    const row = event.target.closest('[data-move]');
    if (!row || !event.altKey || !['ArrowUp', 'ArrowDown'].includes(event.key)) return;
    event.preventDefault();
    const from = [...row.parentElement.children].indexOf(row);
    move(row.dataset.move, from, from + (event.key === 'ArrowUp' ? -1 : 1));
  });

  root.addEventListener('pointerdown', event => {
    const row = event.target.closest('[data-move]');
    if (!row || !event.isPrimary || event.button !== 0 || cancel) return;
    const grip = event.target.closest('.grip');
    if (!grip && (event.pointerType === 'touch' || event.target.closest('input, [data-action]'))) return;

    const list = row.parentElement;
    const rows = [...list.querySelectorAll(':scope > [data-move]')];
    const from = rows.indexOf(row);
    const top = list.getBoundingClientRect().top;
    const slots = rows.map(item => {
      const box = item.getBoundingClientRect();
      return { top: box.top - top, mid: box.top - top + box.height / 2, height: box.height };
    });
    const origin = slots[from];
    const last = slots.at(-1);
    const bottom = last.top + last.height;
    const pointer = event.pointerId;
    const listeners = new AbortController();
    const options = { signal: listeners.signal };
    let active = false;
    let to = from;
    let scrollFrame;
    let y = event.clientY;

    function position() {
      const offset = y - event.clientY + top - list.getBoundingClientRect().top;
      const shift = Math.max(-origin.top, Math.min(bottom - origin.top - origin.height, offset));
      const center = origin.mid + shift;
      to = from;
      while (shift < 0 && to > 0 && center <= slots[to - 1].mid + origin.height / 2) to--;
      while (shift > 0 && to < slots.length - 1 && center >= slots[to + 1].mid - origin.height / 2) to++;
      rows.forEach((item, i) => {
        const delta = i === from ? shift : i >= to && i < from ? origin.height
          : i <= to && i > from ? -origin.height : 0;
        item.style.transform = 'translateY(' + delta + 'px)';
      });
    }

    function scroll() {
      if (!row.isConnected) return finish(false);
      const header = document.querySelector('.page-heading').getBoundingClientRect();
      const actions = document.querySelector('.builder-bar .row').getBoundingClientRect();
      const edge = actions.top > window.innerHeight / 2 ? actions.top : window.innerHeight;
      const speed = y < header.bottom + 28 ? -10 : y > edge - 28 ? 10 : 0;
      if (speed) {
        window.scrollBy(0, speed);
        position();
      }
      scrollFrame = window.requestAnimationFrame(scroll);
    }

    function finish(commit) {
      listeners.abort();
      cancel = undefined;
      if (!active) return;
      window.cancelAnimationFrame(scrollFrame);
      list.classList.remove('sorting');
      row.classList.remove('lifted');
      for (const item of rows) item.style.removeProperty('transform');
      // A synthesized click after release must not toggle the provider checkbox.
      const block = click => {
        click.preventDefault();
        click.stopImmediatePropagation();
      };
      root.addEventListener('click', block, { capture: true, once: true });
      window.setTimeout(() => root.removeEventListener('click', block, true), 0);
      if (commit && row.isConnected && from !== to) move(row.dataset.move, from, to);
    }

    cancel = () => finish(false);
    document.addEventListener('pointermove', e => {
      if (e.pointerId !== pointer) return;
      y = e.clientY;
      if (!active) {
        if (Math.abs(y - event.clientY) < 5) return;
        if (!row.isConnected) return finish(false);
        row.setPointerCapture(pointer);
        active = true;
        list.classList.add('sorting');
        row.classList.add('lifted');
        scrollFrame = window.requestAnimationFrame(scroll);
      }
      position();
    }, options);
    document.addEventListener('pointerup', e => {
      if (e.pointerId !== pointer) return;
      const bounds = list.getBoundingClientRect();
      finish(e.clientX >= bounds.left && e.clientX <= bounds.right &&
        e.clientY >= bounds.top - 12 && e.clientY <= bounds.bottom + 12);
    }, options);
    row.addEventListener('lostpointercapture', e => { if (e.target === row) finish(false); }, options);
    document.addEventListener('pointercancel', cancel, options);
    window.addEventListener('blur', cancel, options);
    document.addEventListener('keydown', e => {
      if (e.key === 'Escape') finish(false);
    }, options);
  });

  return () => cancel?.();
}
