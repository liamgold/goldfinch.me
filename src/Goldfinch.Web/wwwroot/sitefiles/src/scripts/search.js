/*!
 * search.js
 * Live search for the blog archive toolbar. Debounced fetch to /api/search.
 * Progressive enhancement: the input lives inside a <form method="get"
 * action="/blog"> so submitting without JS performs a normal server-side
 * search (?q=…).
 *
 * With JS, the input becomes an ARIA combobox (the same pattern as the
 * command palette): focus stays in the input, ↑/↓ move a highlighted option
 * via aria-activedescendant, Enter opens it. Enter with nothing highlighted
 * submits the form as before.
 */
(() => {
  const input = document.querySelector('[data-live-search]');
  const panel = document.querySelector('[data-live-search-results]');
  if (!input || !panel) return;

  // When a tag filter is active the form carries it in a hidden input —
  // scope live results to the same tag so the dropdown matches the page.
  const activeTag = input.form?.querySelector('input[name="tag"]')?.value || '';

  // The panel is the visual dropdown. Inside it, a visible message line and the
  // listbox, which may only contain options.
  const LISTBOX_ID = 'live-search-listbox';
  panel.innerHTML = `
    <div class="live-search-empty mono" hidden></div>
    <div class="live-search-list" role="listbox" id="${LISTBOX_ID}" aria-label="Results"></div>
  `;
  const messageEl = panel.querySelector('.live-search-empty');
  const listEl = panel.querySelector('[role="listbox"]');

  // Announcements live outside the panel: a live region that's hidden and shown
  // with the panel isn't announced reliably.
  const statusEl = document.createElement('div');
  statusEl.className = 'visually-hidden';
  statusEl.setAttribute('role', 'status');
  panel.after(statusEl);

  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-controls', LISTBOX_ID);
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('aria-expanded', 'false');

  let timer = null;
  let abortCtl = null;
  let active = -1;

  const options = () => [...listEl.querySelectorAll('[role="option"]')];

  const setOpen = (open) => {
    panel.hidden = !open;
    input.setAttribute('aria-expanded', open ? 'true' : 'false');
    if (!open) setActive(-1);
  };

  const setMessage = (text) => {
    messageEl.textContent = text;
    messageEl.hidden = !text;
  };

  const setActive = (i) => {
    active = i;
    options().forEach((el, idx) => {
      const isActive = idx === i;
      el.classList.toggle('is-active', isActive);
      el.setAttribute('aria-selected', isActive ? 'true' : 'false');
      if (isActive) el.scrollIntoView({ block: 'nearest' });
    });
    if (i >= 0) {
      input.setAttribute('aria-activedescendant', `live-search-item-${i}`);
    } else {
      input.removeAttribute('aria-activedescendant');
    }
  };

  const clear = () => {
    listEl.innerHTML = '';
    setMessage('');
    statusEl.textContent = '';
    setOpen(false);
  };

  input.addEventListener('input', () => {
    const q = input.value.trim();
    clearTimeout(timer);
    abortCtl?.abort();
    if (!q) { clear(); return; }
    // Show a loading state immediately so a stale "no results" isn't shown while
    // the debounced request is in flight (mirrors the command palette).
    listEl.innerHTML = '';
    setActive(-1);
    setMessage('> searching…');
    setOpen(true);
    timer = setTimeout(() => run(q), 180);
  });

  input.addEventListener('keydown', (e) => {
    const items = options();
    switch (e.key) {
      case 'Escape':
        input.value = '';
        clear();
        break;
      case 'ArrowDown':
        if (!items.length) return;
        e.preventDefault();
        setOpen(true);
        setActive(Math.min(active + 1, items.length - 1));
        break;
      case 'ArrowUp':
        if (active < 0) return;
        e.preventDefault();
        // Up from the first option returns to the typed text.
        setActive(active - 1);
        break;
      case 'Enter':
        if (active >= 0 && items[active]) {
          e.preventDefault();
          window.location.href = items[active].href;
        }
        // Otherwise the form submits: the server-side search.
        break;
    }
  });

  // Click outside closes
  document.addEventListener('click', (e) => {
    if (!panel.contains(e.target) && e.target !== input) {
      setOpen(false);
    }
  });

  async function run(q) {
    abortCtl = new AbortController();
    try {
      const tagParam = activeTag ? `&tag=${encodeURIComponent(activeTag)}` : '';
      const res = await fetch(`/api/search?q=${encodeURIComponent(q)}${tagParam}&limit=6`, {
        signal: abortCtl.signal,
        headers: { Accept: 'application/json' },
      });
      const data = await res.json();
      const results = data.results || [];
      listEl.innerHTML = results.map((r, i) => {
        const meta = [
          (r.tags || []).map(t => `#${t}`).join(' '),
          r.date ? formatDate(r.date) : '',
          r.reading_minutes ? `${r.reading_minutes}m` : '',
        ].filter(Boolean).join(' · ');
        return `
        <a class="live-search-item" role="option" id="live-search-item-${i}" aria-selected="false"
           tabindex="-1" href="${escape(r.url)}">
          <span class="live-search-item__title">${r.highlights?.title ? safeHighlight(r.highlights.title) : escape(r.title || r.label)}</span>
          ${meta ? `<span class="live-search-item__meta mono">${escape(meta)}</span>` : ''}
        </a>
      `;
      }).join('');
      setActive(-1);
      setMessage(results.length ? '' : '> no results');
      statusEl.textContent = results.length
        ? `${results.length} result${results.length === 1 ? '' : 's'}`
        : 'No results';
      setOpen(true);
    } catch (err) {
      if (err.name !== 'AbortError') {
        listEl.innerHTML = '';
        setMessage('> search unavailable');
        statusEl.textContent = 'Search unavailable';
        setOpen(true);
      }
    }
  }

  function escape(s) {
    return String(s ?? '').replace(/[&<>"']/g, (c) =>
      ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  }
  function safeHighlight(s) {
    return escape(s).replace(/&lt;mark&gt;(.*?)&lt;\/mark&gt;/g, '<mark>$1</mark>');
  }
  function formatDate(iso) {
    const d = new Date(iso);
    return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' });
  }
})();
