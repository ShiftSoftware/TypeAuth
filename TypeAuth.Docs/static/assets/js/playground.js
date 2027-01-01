// The playground: access trees as text on the left, every answer of TypeAuth JS on the right.
const host = document.getElementById('ta-playground');

const SELF = '_shift_software_type_auth_core_self_reference';
const UNASSIGNED = '_shift_software_type_auth_core_empty_or_null';

const roles = {
  'Cashier': { ShopActions: { Invoices: ['r'], Orders: ['r', 'w'], MaxDiscount: 10, WorkingHours: '08:00-12:00' }, ShopData: { Warehouses: { 1: ['r'] } } },
  'Shift manager': { ShopActions: { Invoices: ['r', 'w'], Reports: ['r'], MaxDiscount: 25, WorkingHours: '13:00-16:00', Stock: ['r', 'w'] }, ShopData: { Warehouses: { 1: ['r', 'w'], 3: ['r'] } } },
  'Full access': ['r', 'w', 'd', 'm'],
  'Read everything': ['r'],
  'Own warehouse only': { ShopData: { Warehouses: { [SELF]: ['r', 'w'], [UNASSIGNED]: ['r'] }, DiscountByWarehouse: { [SELF]: 15 } } },
  'Nothing': {},
};

const escape = (text) => String(text).replace(/[&<>"]/g, (c) => `&#${c.charCodeAt(0)};`);
const format = (tree) => JSON.stringify(tree, null, 2).replace(/\[\s+([^\][{}]*?)\s+\]/g, (_, items) => `[${items.replace(/\s+/g, ' ')}]`);
const pill = (yes, text) => `<span class="ta-pill${yes ? ' ta-pill--yes' : ''}">${text}: ${yes ? 'yes' : 'no'}</span>`;

try {
  const [{ createTypeAuth }, shop] = await Promise.all([import('./typeauth.js'), fetch(new URL('../demo/action-trees.json', import.meta.url)).then((x) => x.json())]);
  start(createTypeAuth, shop);
} catch (error) {
  host.innerHTML = '<p>The playground could not load. It needs <code>cdn.jsdelivr.net</code>.</p>';
  console.error(error);
}

function start(createTypeAuth, shop) {
  let actionTrees = shop;
  const options = Object.keys(roles).map((name) => `<option>${name}</option>`).join('');
  const role = (number, name) => `
    <section class="ta-card">
      <div class="ta-card__head"><label for="ta-role-${number}">Access tree ${number}</label>
        <select aria-label="Example for access tree ${number}" data-role="${number}">${options}</select></div>
      <textarea id="ta-role-${number}" spellcheck="false">${escape(format(roles[name]))}</textarea>
      <div class="ta-play__error" role="alert" hidden></div>
    </section>`;

  host.innerHTML = `
    <div class="ta-play__col">
      <h2>What the user has</h2>
      ${role(1, 'Cashier')}${role(2, 'Shift manager')}
      <section class="ta-card"><div class="ta-card__head">Action trees</div>
        <div class="ta-play__rows"><label>Your own file: <input type="file" accept=".json,application/json"></label></div>
        <div class="ta-play__error" role="alert" hidden></div></section>
    </div>
    <div class="ta-play__col">
      <h2>What TypeAuth answers</h2>
      <section class="ta-card">
        <div class="ta-play__rows">
          <label>Row id <input type="text" data-row value="3"></label>
          <label>The user's own row <input type="text" data-self value="5"></label>
          <label><input type="checkbox" data-null> A record without a row</label>
        </div>
        <div style="overflow-x:auto"><table class="ta-play__answers"><thead><tr><th>Action</th><th>Answer</th></tr></thead><tbody></tbody></table></div>
      </section>
    </div>`;

  const texts = [...host.querySelectorAll('textarea')];
  const row = host.querySelector('[data-row]'), self = host.querySelector('[data-self]'), none = host.querySelector('[data-null]');
  host.querySelector('[data-role="2"]').value = 'Shift manager';

  const show = () => {
    row.disabled = none.checked;
    const trees = [];
    for (const text of texts) {
      const message = text.nextElementSibling;
      try {
        if (text.value.trim()) JSON.parse(text.value);
        createTypeAuth(text.value, actionTrees);
        trees.push(text.value);
        message.hidden = true;
      } catch (error) {
        message.textContent = `This access tree cannot be read, so it is not used. ${error.message}`;
        message.hidden = false;
      }
    }
    const typeAuth = createTypeAuth(trees, actionTrees);
    const id = none.checked ? null : row.value, own = self.value ? [self.value] : [];

    const answer = (action) => {
      const args = action.dynamic ? [id, ...own] : [];
      if (action.type === 'boolean') return pill(typeAuth.canAccess(action, ...args), 'access');
      if (action.type === 'text') {
        let value;
        try { value = typeAuth.accessValue(action, ...args); } catch (error) { return escape(error.message); }
        return `<span class="ta-pill ta-pill--value">${value === null ? 'nothing' : escape(value)}</span>`;
      }
      return pill(typeAuth.canRead(action, ...args), 'read')
        + (action.type !== 'read' ? pill(typeAuth.canWrite(action, ...args), 'write') : '')
        + (action.type === 'readWriteDelete' ? pill(typeAuth.canDelete(action, ...args), 'delete') : '');
    };

    const names = { [UNASSIGNED]: 'unassigned' };
    const reach = (action) => {
      const items = typeAuth.getAccessibleItems(action, () => true, ...own);
      return items.wildCard ? 'every row' : items.accessibleIds.length ? `rows ${items.accessibleIds.map((x) => escape(names[x] ?? x)).join(', ')}` : 'no row';
    };

    const rows = (items, level) => items.map((item) => item.kind === 'tree'
      ? `<tr class="ta-group"><td colspan="2" style="padding-left:${.5 + level * .8}rem">${escape(item.name ?? item.id)}</td></tr>${rows(item.items, level + 1)}`
      : `<tr><td style="padding-left:${.5 + level * .8}rem">${escape(item.name ?? item.id)}<small>${escape(item.path)}${item.dynamic ? ` · the user has ${reach(item)}` : ''}</small></td><td>${answer(item)}</td></tr>`).join('');

    host.querySelector('tbody').innerHTML = rows(actionTrees.trees, 0);
  };

  host.addEventListener('input', show);
  host.addEventListener('change', async (event) => {
    const { role: number } = event.target.dataset;
    if (number) texts[number - 1].value = format(roles[event.target.value]);
    if (event.target.type === 'file' && event.target.files[0]) {
      const message = event.target.closest('section').querySelector('.ta-play__error');
      try {
        const own = JSON.parse(await event.target.files[0].text());
        createTypeAuth('{}', own);
        actionTrees = own;
        message.hidden = true;
      } catch (error) {
        message.textContent = `This file cannot be used. ${error.message}`;
        message.hidden = false;
      }
    }
    show();
  });
  show();
}
