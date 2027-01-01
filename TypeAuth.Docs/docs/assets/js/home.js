// The landing page: the dots and the editor of the hero, and the two live demos, which ask the real TypeAuth JS.
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
const $ = (selector, from = document) => from.querySelector(selector);
const wait = (ms) => new Promise((done) => setTimeout(done, ms));
const visible = (element, change) => new IntersectionObserver(([entry]) => change(entry.isIntersecting)).observe(element);

/* ---- Copy ---- */

for (const button of document.querySelectorAll('.tl [data-copy]')) {
  button.addEventListener('click', async () => {
    try { await navigator.clipboard.writeText(button.dataset.copy); button.textContent = 'Copied'; } catch { button.textContent = 'Not copied'; }
    await wait(1500);
    button.textContent = 'Copy';
  });
}

/* ---- The dots behind the hero. Those near the pointer turn yellow. ---- */

{
  const hero = $('.tl-hero'), canvas = $('.tl-dots'), draw = canvas.getContext('2d');
  const gap = 26, reach = 170;
  let width, height, pointer = null, waiting = false;

  const paint = () => {
    waiting = false;
    const style = getComputedStyle(document.body), plain = style.getPropertyValue('--ta-dot'), yellow = style.getPropertyValue('--ta-yellow');
    draw.clearRect(0, 0, width, height);
    for (let x = gap / 2; x < width; x += gap) {
      for (let y = gap / 2; y < height; y += gap) {
        const near = pointer ? Math.max(0, 1 - Math.hypot(x - pointer.x, y - pointer.y) / reach) : 0;
        draw.fillStyle = near > 0 ? yellow : plain;
        draw.globalAlpha = near > 0 ? .35 + near * .65 : 1;
        draw.beginPath();
        draw.arc(x, y, 1.3 + near * 3.2, 0, 7);
        draw.fill();
      }
    }
  };
  const ask = () => { if (!waiting) { waiting = true; requestAnimationFrame(paint); } };

  new ResizeObserver(() => {
    const scale = Math.min(devicePixelRatio, 2);
    width = hero.clientWidth; height = hero.clientHeight;
    canvas.width = width * scale; canvas.height = height * scale;
    draw.setTransform(scale, 0, 0, scale, 0, 0);
    ask();
  }).observe(hero);
  new MutationObserver(ask).observe(document.body, { attributeFilter: ['data-md-color-scheme'] });
  if (!calm) {
    hero.addEventListener('pointermove', (event) => { const box = hero.getBoundingClientRect(); pointer = { x: event.clientX - box.left, y: event.clientY - box.top }; ask(); });
    hero.addEventListener('pointerleave', () => { pointer = null; ask(); });
  }
}

/* ---- The editor ---- */

{
  const editor = $('.tl-editor'), shop = $('.tl-mini'), call = $('[data-call]'), typed = $('[data-typed]'), build = $('.tl-build');
  const mistakes = [
    { call: 'CanDelete', wrong: 'Invocies', right: 'Invoices', error: "error CS0117: 'ShopActions' does not contain a definition for 'Invocies'" },
    { call: 'CanDelete', wrong: 'Reports', right: 'Invoices', error: "error CS1503: cannot convert from 'ReadAction' to 'ReadWriteDeleteAction'" },
  ];
  let seen = true;
  visible(editor, (value) => { seen = value; });

  const say = (state, title, text = '') => { editor.dataset.state = build.dataset.state = state; build.innerHTML = '<b></b><span></span>'; build.firstChild.textContent = title; build.lastChild.textContent = text; };
  const type = async (to) => {
    let same = 0;
    while (same < to.length && typed.textContent[same] === to[same]) same++;
    while (typed.textContent.length > same) { typed.textContent = typed.textContent.slice(0, -1); await wait(55); }
    while (typed.textContent.length < to.length) { typed.textContent = to.slice(0, typed.textContent.length + 1); await wait(95); }
  };

  const play = async () => {
    for (let i = 0; ; i = (i + 1) % mistakes.length) {
      while (!seen) await wait(400);
      const { wrong, right, error } = mistakes[i];
      call.textContent = mistakes[i].call;
      if (typed.textContent !== wrong) { say('typing', 'Building…'); shop.classList.remove('is-open'); await type(wrong); await wait(350); }
      say('bad', 'Build failed', error);
      await wait(3400);
      say('typing', 'Building…');
      await type(right);
      await wait(350);
      say('good', 'Build succeeded', '0 Warning(s), 0 Error(s)');
      await wait(450);
      shop.classList.add('is-open');
      await wait(3600);
    }
  };
  if (!calm) play();
}

/* ---- The live demos ---- */

const demo = $('.tl-demo');
try {
  const [{ createTypeAuth }, actionTrees] = await Promise.all([import('./typeauth.js'), fetch(demo.dataset.trees).then((answer) => answer.json())]);
  roles(createTypeAuth, actionTrees);
  rows(createTypeAuth, actionTrees);
} catch (error) {
  demo.innerHTML = '<p>The demo could not load. It needs <code>cdn.jsdelivr.net</code>.</p>';
  console.error(error);
}

function roles(createTypeAuth, actionTrees) {
  const letters = { r: 'Read', w: 'Write', d: 'Delete', m: 'Yes' };
  const fields = [['Invoices', 'Invoices', 'rwd'], ['Orders', 'Orders', 'rw'], ['Reports', 'Reports', 'r'], ['SeeCostPrice', 'See cost price', 'm']];
  const team = [
    { name: 'Cashier', on: true, has: { Invoices: 'r', Orders: 'rw', Reports: '', SeeCostPrice: '' }, discount: 10 },
    { name: 'Shift manager', on: false, has: { Invoices: 'rw', Orders: 'r', Reports: 'r', SeeCostPrice: '' }, discount: 25 },
    { name: 'Accountant', on: false, has: { Invoices: 'rd', Orders: '', Reports: 'r', SeeCostPrice: 'm' }, discount: 0 },
  ];

  const list = $('[data-roles]');
  list.innerHTML = team.map((role, i) => `
    <div class="tl-role" data-role="${i}">
      <button type="button" class="tl-role__switch" role="switch">${role.name}<i></i></button>
      <div class="tl-role__list">
        ${fields.map(([id, name, can]) => `<div><span>${name}</span><span>${[...can].map((letter) => `<button type="button" class="tl-chip" data-id="${id}" data-letter="${letter}" aria-label="${name}: ${letters[letter]}">${letters[letter]}</button>`).join('')}</span></div>`).join('')}
        <div><label for="tl-discount-${i}">Maximum discount</label><span><input id="tl-discount-${i}" type="range" min="0" max="50" step="5" value="${role.discount}"> <output></output></span></div>
      </div>
    </div>`).join('');

  const treeOf = (role) => {
    const actions = {};
    for (const [id] of fields) if (role.has[id]) actions[id] = [...role.has[id]];
    if (role.discount) actions.MaxDiscount = role.discount;
    return { ShopActions: actions };
  };
  const lines = (role) => {
    const actions = Object.entries(treeOf(role).ShopActions);
    return [['name', role.name], ['', '{'], ['', '  "ShopActions": {'], ...actions.map(([id, value], i) => ['', `    "${id}": ${JSON.stringify(value).replaceAll(',', ', ')}${i < actions.length - 1 ? ',' : ''}`]), ['', '  }'], ['', '}']];
  };

  let before = null;
  const flash = (element) => { element.classList.remove('is-new'); void element.offsetWidth; element.classList.add('is-new'); };

  const show = () => {
    for (const [i, role] of team.entries()) {
      const box = list.children[i];
      box.classList.toggle('is-on', role.on);
      $('[role="switch"]', box).setAttribute('aria-checked', role.on);
      for (const chip of box.querySelectorAll('.tl-chip')) chip.setAttribute('aria-pressed', role.has[chip.dataset.id].includes(chip.dataset.letter));
      $('output', box).textContent = `${role.discount}%`;
    }

    const active = team.filter((role) => role.on);
    const typeAuth = createTypeAuth(active.map((role) => JSON.stringify(treeOf(role))), actionTrees);
    const action = (id) => typeAuth.findActionTreeNode(`ShopActions.${id}`);
    const now = {
      seeInvoices: typeAuth.canRead(action('Invoices')), seeOrders: typeAuth.canRead(action('Orders')), seeReports: typeAuth.canRead(action('Reports')),
      save: typeAuth.canWrite(action('Invoices')), remove: typeAuth.canDelete(action('Invoices')), cost: typeAuth.canAccess(action('SeeCostPrice')), discount: typeAuth.accessValue(action('MaxDiscount')),
    };
    const json = active.flatMap(lines);

    const text = $('[data-json]');
    const old = new Set(before?.json.map(([, line]) => line));
    text.replaceChildren(...(json.length ? json : [['name', 'No role, so no access tree. Every answer is a no.']]).map(([kind, line]) => {
      const part = document.createElement('span');
      part.textContent = line;
      if (kind) part.className = 'is-name';
      if (before && !old.has(line)) part.classList.add('is-new');
      return part;
    }));

    $('[data-menu]').innerHTML = [['Invoices', now.seeInvoices], ['Orders', now.seeOrders], ['Reports', now.seeReports]].map(([name, yes]) => `<span class="${yes ? '' : 'is-off'}">${name}</span>`).join('');
    const shop = $('.tl-shop');
    shop.classList.toggle('is-closed', !now.seeInvoices);
    for (const cell of shop.querySelectorAll('[data-cost]')) { cell.classList.toggle('is-off', !now.cost); cell.ariaLabel = now.cost ? null : 'hidden'; }
    $('[data-discount]').textContent = `${now.discount}%`;
    $('[data-save]').disabled = !now.save;
    $('[data-delete]').hidden = !now.remove;

    const calls = [['canRead(ShopActions.Invoices)', now.seeInvoices, 'seeInvoices'], ['canWrite(ShopActions.Invoices)', now.save, 'save'], ['canDelete(ShopActions.Invoices)', now.remove, 'remove'], ['canAccess(ShopActions.SeeCostPrice)', now.cost, 'cost'], ['accessValue(ShopActions.MaxDiscount)', now.discount, 'discount']];
    $('[data-calls]').replaceChildren(...calls.map(([call, answer, key]) => {
      const line = document.createElement('li');
      line.innerHTML = `<span>${call}</span><b class="${answer === true ? 'is-yes' : answer === false ? '' : 'is-value'}">${answer}</b>`;
      if (before && before.now[key] !== answer) line.classList.add('is-new');
      return line;
    }));
    if (before) {
      if (before.now.discount !== now.discount) flash($('[data-discount]'));
      if (!before.now.remove && now.remove) flash($('[data-delete]'));
      if (!before.now.save && now.save) flash($('[data-save]'));
    }
    before = { json, now };
  };

  list.addEventListener('click', (event) => {
    const button = event.target.closest('button');
    if (!button) return;
    const role = team[button.closest('[data-role]').dataset.role];
    const { id, letter } = button.dataset;
    if (!letter) role.on = !role.on;
    else role.has[id] = role.has[id].includes(letter) ? role.has[id].replace(letter, '') : [...'rwdm'].filter((x) => x === letter || role.has[id].includes(x)).join('');
    show();
  });
  list.addEventListener('input', (event) => { team[event.target.closest('[data-role]').dataset.role].discount = Number(event.target.value); show(); });
  show();
}

function rows(createTypeAuth, actionTrees) {
  const warehouses = { 1: 'Main', 2: 'South', 3: 'North' };
  const orders = [[2041, 1, '240.00'], [2042, 2, '95.50'], [2043, 3, '1,310.00'], [2044, 2, '60.00'], [2045, 1, '18.25'], [2046, 3, '402.00']];
  const has = new Set(['1', '3']);
  const chips = $('[data-warehouses]');
  chips.innerHTML = [...Object.entries(warehouses), ['all', 'Every warehouse']].map(([id, name]) => `<button type="button" class="tl-chip" data-id="${id}">${name}</button>`).join('');
  $('[data-orders]').innerHTML = orders.map(([id, warehouse, total]) => `<tr><td>${id}</td><td>${warehouses[warehouse]}</td><td>${total}</td></tr>`).join('');

  const show = () => {
    const access = has.has('all') ? ['r'] : Object.fromEntries([...has].map((id) => [id, ['r']]));
    const typeAuth = createTypeAuth(JSON.stringify({ ShopData: { Warehouses: access } }), actionTrees);
    const readable = typeAuth.getReadableItems(typeAuth.findActionTreeNode('ShopData.Warehouses'));
    const ids = readable.convertIds(Number)?.sort();

    for (const chip of chips.children) chip.setAttribute('aria-pressed', has.has(chip.dataset.id));
    const filter = ids === null || ids === undefined ? '' : `\n<span class="k">WHERE</span> <mark>${ids.length === 0 ? '0 = 1' : ids.length === 1 ? `WarehouseId = ${ids[0]}` : `WarehouseId IN (${ids.join(', ')})`}</mark>`;
    $('[data-sql]').innerHTML = `db.Orders.<span class="f">WhereAccessible</span>(readable, <span class="k">long</span>.Parse, x => x.WarehouseId)\n\n<span class="k">SELECT</span> * <span class="k">FROM</span> Orders${filter}`;
    let count = 0;
    for (const [i, line] of [...$('[data-orders]').children].entries()) {
      const yes = readable.hasAccessTo(String(orders[i][1]));
      line.classList.toggle('is-off', !yes);
      count += yes;
    }
    $('[data-orders-note]').textContent = `The database gives ${count} of ${orders.length} orders.`;
  };

  chips.addEventListener('click', (event) => {
    const id = event.target.closest('button')?.dataset.id;
    if (!id) return;
    if (id === 'all') { const all = has.has('all'); has.clear(); if (!all) has.add('all'); }
    else { has.delete('all'); if (!has.delete(id)) has.add(id); }
    show();
  });
  show();
}
