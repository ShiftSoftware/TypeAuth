// Every page: light or dark, the menu on a phone, tabs, copy, the mark in "On this page", and search.
const $ = (selector, from = document) => from.querySelector(selector);
const $$ = (selector, from = document) => [...from.querySelectorAll(selector)];
const page = document.documentElement;
const root = new URL('../../', import.meta.url);

const remember = (key, value) => { try { localStorage.setItem(key, value); } catch { /* a private window */ } };
const recall = (key) => { try { return localStorage.getItem(key); } catch { return null; } };

$('[data-theme-switch]').addEventListener('click', () => {
  const dark = page.dataset.theme !== 'dark';
  if (dark) page.dataset.theme = 'dark'; else delete page.dataset.theme;
  remember('theme', dark ? 'dark' : 'light');
});

/* ---- The menu on a phone ---- */

{
  const menu = $('#menu'), button = $('[data-menu]');
  const open = (yes) => { page.classList.toggle('is-menu-open', yes); button.setAttribute('aria-expanded', yes); };
  button.addEventListener('click', () => open(!page.classList.contains('is-menu-open')));
  addEventListener('keydown', (event) => { if (event.key === 'Escape') open(false); });
  menu.addEventListener('click', (event) => { if (event.target.closest('a')) open(false); });
  const here = $('[aria-current]', menu);
  if (here && menu.scrollHeight > menu.clientHeight) menu.scrollTop = here.offsetTop - menu.clientHeight / 2;
}

/* ---- Tabs: one choice, such as "Blazor", for every page ---- */

{
  const choose = (name) => {
    for (const tabs of $$('[data-tabs]')) {
      const names = $$('[role="tab"]', tabs), chosen = names.findIndex((tab) => tab.textContent === name);
      if (chosen < 0) continue;
      names.forEach((tab, i) => { tab.setAttribute('aria-selected', i === chosen); tab.tabIndex = i === chosen ? 0 : -1; });
      $$(':scope > [role="tabpanel"]', tabs).forEach((panel, i) => { panel.hidden = i !== chosen; });
    }
  };
  for (const name of JSON.parse(recall('tabs') ?? '[]')) choose(name);
  const pick = (tab) => {
    const top = tab.getBoundingClientRect().top, names = $$('[role="tab"]', tab.parentElement).map((x) => x.textContent);
    choose(tab.textContent);
    scrollBy({ top: tab.getBoundingClientRect().top - top, behavior: 'instant' });
    // The last choice is at the end, so it wins.
    remember('tabs', JSON.stringify([...JSON.parse(recall('tabs') ?? '[]').filter((x) => !names.includes(x)), tab.textContent]));
  };
  document.addEventListener('click', (event) => { const tab = event.target.closest('[role="tab"]'); if (tab) pick(tab); });
  document.addEventListener('keydown', (event) => {
    const step = { ArrowRight: 1, ArrowLeft: -1 }[event.key], tab = event.target.closest?.('[role="tab"]');
    if (!step || !tab) return;
    const names = $$('[role="tab"]', tab.parentElement), next = names[(names.indexOf(tab) + step + names.length) % names.length];
    pick(next); next.focus();
  });
}

/* ---- Copy ---- */

document.addEventListener('click', async (event) => {
  const button = event.target.closest('[data-copy-code], [data-copy]');
  if (!button) return;
  try { await navigator.clipboard.writeText(button.dataset.copy ?? $('code', button.parentElement).textContent); button.textContent = 'Copied'; } catch { button.textContent = 'Not copied'; }
  setTimeout(() => { button.textContent = 'Copy'; }, 1500);
});

/* ---- On this page ---- */

{
  const links = new Map($$('.toc a').map((link) => [decodeURIComponent(link.hash.slice(1)), link]));
  const heads = $$('.text :is(h2, h3)[id]').filter((head) => links.has(head.id));
  const mark = () => {
    const end = innerHeight + scrollY >= document.body.scrollHeight - 2;
    const now = end ? heads.at(-1) : heads.findLast((head) => head.getBoundingClientRect().top < innerHeight * .25) ?? heads[0];
    for (const [id, link] of links) link.classList.toggle('is-on', id === now?.id);
  };
  if (heads.length) { addEventListener('scroll', mark, { passive: true }); mark(); }
}

/* ---- Search ---- */

{
  let parts, box;
  const escape = (text) => text.replace(/[&<>"]/g, (c) => `&#${c.charCodeAt(0)};`);

  const find = (text) => {
    const words = text.toLowerCase().split(/\s+/).filter(Boolean);
    if (!words.length) return [];
    return parts.map((part) => {
      let points = 0;
      for (const word of words) {
        const head = part.head.indexOf(word), name = part.name.indexOf(word), at = part.low.indexOf(word);
        if (head < 0 && name < 0 && at < 0) return null;
        points += (head === 0 ? 30 : head > 0 ? 20 : 0) + (name === 0 ? 14 : name > 0 ? 10 : 0) + (at >= 0 ? 4 - Math.min(3, at / 400) : 0);
      }
      return { part, points: points + (part.part ? 0 : 3) };
    }).filter(Boolean).sort((a, b) => b.points - a.points).slice(0, 12).map((x) => ({ ...x.part, words }));
  };

  const light = (text, words) => escape(text).replace(new RegExp(words.map((word) => escape(word).replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|'), 'gi'), '<mark>$&</mark>');
  const around = ({ text, low, words }) => {
    const at = Math.max(0, Math.min(...words.map((word) => low.indexOf(word)).filter((x) => x >= 0), text.length));
    const start = at < 50 || at === text.length ? 0 : text.indexOf(' ', at - 40) + 1;
    return (start ? '… ' : '') + text.slice(start, start + 130) + (text.length > start + 130 ? ' …' : '');
  };

  const make = () => {
    box = document.createElement('dialog');
    box.className = 'search';
    box.setAttribute('aria-label', 'Search the docs');
    box.innerHTML = '<input type="search" placeholder="Search: a method, a word, a problem" aria-label="Search" role="combobox" aria-expanded="true" aria-controls="found" autocomplete="off" spellcheck="false"><ul id="found" role="listbox"></ul><p></p>';
    document.body.append(box);
    const input = $('input', box), list = $('ul', box), note = $('p', box);
    const select = (item) => {
      for (const other of list.children) other.setAttribute('aria-selected', other === item);
      item?.scrollIntoView({ block: 'nearest' });
      input.setAttribute('aria-activedescendant', item?.id ?? '');
    };
    const show = () => {
      if (!parts) return;
      const found = find(input.value);
      list.innerHTML = found.map((x, i) => `<li role="option" id="found-${i}"><a href="${new URL(x.url.slice(1), root)}" tabindex="-1"><small>${escape(x.part ? x.page : 'Page')}</small><b>${light(x.part || x.page, x.words)}</b>${light(around(x), x.words)}</a></li>`).join('');
      note.textContent = found.length ? '' : input.value.trim() ? 'Nothing found. Try one word, such as "token".' : 'Try "WhereAccessible", "401" or "Blazor".';
      note.hidden = !note.textContent;
      select(list.firstElementChild);
    };
    input.addEventListener('input', show);
    input.addEventListener('keydown', (event) => {
      const now = $('[aria-selected="true"]', list);
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') { event.preventDefault(); select((event.key === 'ArrowDown' ? now?.nextElementSibling ?? list.firstElementChild : now?.previousElementSibling ?? list.lastElementChild)); }
      if (event.key === 'Enter' && now) { event.preventDefault(); $('a', now).click(); }
    });
    box.addEventListener('click', (event) => { if (event.target === box || event.target.closest('a')) box.close(); });
    return show;
  };

  let show;
  const open = async () => {
    if (!box) show = make();
    if (box.open) return;
    box.showModal();
    $('input', box).select();
    if (!parts) {
      try {
        parts = (await (await fetch(new URL('search.json', root))).json()).map((x) => ({ ...x, head: x.part.toLowerCase() || x.page.toLowerCase(), name: x.page.toLowerCase(), low: x.text.toLowerCase() }));
      } catch { $('p', box).textContent = 'The search could not load.'; return; }
    }
    show();
  };
  $('[data-search]').addEventListener('click', open);
  addEventListener('keydown', (event) => {
    const typing = event.target.closest?.('input, textarea, select');
    if ((event.key === 'k' && (event.ctrlKey || event.metaKey)) || (event.key === '/' && !typing)) { event.preventDefault(); open(); }
  });
}

if ($('[data-live]')) import('./live.js');
