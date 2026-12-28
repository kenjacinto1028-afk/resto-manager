// Runs in the page: what CSS alone cannot do (tinted icons, scrollers and scroll position), then measures and lints.
(() => {
  const all = [...document.querySelectorAll('[data-ve]')];
  for (const e of document.querySelectorAll('[data-bg]')) {
    const cs = getComputedStyle(e), url = `url("${e.dataset.bg}")`;
    const size = cs.getPropertyValue('--bgsize').trim() || '100% 100%';
    const tint = cs.getPropertyValue('--tint').trim();
    if (tint) Object.assign(e.style, { backgroundColor: tint, maskImage: url, maskSize: size, maskRepeat: 'no-repeat', maskPosition: 'center' });
    else Object.assign(e.style, { backgroundImage: url, backgroundSize: size, backgroundRepeat: 'no-repeat', backgroundPosition: 'center' });
  }
  // scroll views: show a scroller when the content does not fit, then scroll
  for (const v of document.querySelectorAll('[data-scroll]')) {
    const c = v.firstElementChild, row = v.parentElement, view = row.parentElement;
    const tall = v.dataset.scroll !== 'Horizontal' && c.offsetHeight > v.clientHeight + 1;
    const wide = v.dataset.scroll !== 'Vertical' && c.offsetWidth > v.clientWidth + 1;
    const vs = row.querySelector(':scope > .unity-scroller'), hs = view.querySelector(':scope > .unity-scroller');
    if (tall) vs.style.display = 'flex';
    if (wide) hs.style.display = 'flex';
    v.scrollLeft = +v.dataset.x; v.scrollTop = +v.dataset.y;
    const thumb = (bar, size, total, off, a, b) => {
      const t = bar.firstElementChild; t.style[a] = (100 * off / total) + '%'; t.style[b] = (100 * size / total) + '%';
    };
    if (tall) thumb(vs, v.clientHeight, c.offsetHeight, v.scrollTop, 'top', 'height');
    if (wide) thumb(hs, v.clientWidth, c.offsetWidth, v.scrollLeft, 'left', 'width');
  }

  const root = document.body.firstElementChild;
  window.measure = () => {
    const base = root.getBoundingClientRect();
    return all.map(e => {
      const r = e.getBoundingClientRect(), p = e.parentElement.getBoundingClientRect();
      return [r.left - p.left, r.top - p.top, r.width, r.height, r.left - base.left, r.top - base.top];
    });
  };

  const shown = e => e.checkVisibility({ opacityProperty: true, visibilityProperty: true });
  const textOf = e => e.textContent.replace(/\s+/g, ' ').trim().slice(0, 60);
  window.lint = () => {
    const out = [], W = innerWidth, H = innerHeight;
    const hud = e => e.closest('.hud') ? 'HUD ' : '';   // the same on every screen: printed once
    for (const run of document.querySelectorAll('ve-run')) {
      if (!shown(run) || !textOf(run)) continue;
      const label = run.parentElement.parentElement;
      const range = document.createRange(); range.selectNodeContents(run);
      const t = range.getBoundingClientRect();
      if (!t.width) continue;
      if (getComputedStyle(run).overflowX !== 'visible' && run.scrollWidth > run.clientWidth + 1) {
        out.push(hud(label) + `"${textOf(run)}" clipped by ${run.scrollWidth - run.clientWidth} px`); continue;
      }
      // sticks out of a clipping ancestor, the window or the screen (content that scrolls is fine)
      let worst = 0, checkX = true, checkY = true;
      const past = (b) => Math.max(checkX ? Math.max(b.left - t.left, t.right - b.right) : 0, checkY ? Math.max(b.top - t.top, t.bottom - b.bottom) - 3 : 0);
      for (let a = label; a && a !== document.body; a = a.parentElement) {
        if (a.dataset.scroll) {
          const r = a.getBoundingClientRect();
          if (t.top >= r.bottom || t.bottom <= r.top || t.left >= r.right || t.right <= r.left) { worst = 0; checkX = checkY = false; break; }   // scrolled out of sight
          worst = Math.max(worst, a.dataset.scroll === 'Vertical' ? Math.max(r.left - t.left, t.right - r.right) : 0);
          if (a.dataset.scroll !== 'Vertical') checkX = false;
          if (a.dataset.scroll !== 'Horizontal') checkY = false;
          continue;
        }
        if (getComputedStyle(a).overflow === 'hidden' || a.classList.contains('window')) worst = Math.max(worst, past(a.getBoundingClientRect()));
      }
      worst = Math.max(worst, past({ left: 0, top: 0, right: W, bottom: H }));
      if (worst > 1) { out.push(hud(label) + `"${textOf(run)}" clipped by ${Math.round(worst)} px`); continue; }
      const own = label.getBoundingClientRect();
      const spill = Math.max(t.right - own.right, t.bottom - own.bottom - 3);
      if (spill > 2) out.push(hud(label) + `"${textOf(run)}" spills out of its box by ${Math.round(spill)} px`);
    }
    for (const parent of all) {
      const buttons = [...parent.children].filter(c => c.tagName === 'VE-BUTTON' && shown(c));
      for (let i = 0; i < buttons.length; i++)
        for (let j = i + 1; j < buttons.length; j++) {
          const a = buttons[i].getBoundingClientRect(), b = buttons[j].getBoundingClientRect();
          const x = Math.min(a.right, b.right) - Math.max(a.left, b.left), y = Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top);
          if (x > 1 && y > 1) out.push(hud(parent) + `buttons "${textOf(buttons[i])}" and "${textOf(buttons[j])}" overlap by ${Math.round(Math.min(x, y))} px`);
        }
    }
    return out;
  };
})();
