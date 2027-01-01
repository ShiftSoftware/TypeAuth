// The live examples in the pages. A block in Markdown has access trees as JSON, and the calls to ask:
//
//   ```live
//   # Cashier
//   { "ShopActions": { "Invoices": ["r"] } }
//   ? CanWrite(ShopActions.Invoices)
//   ```
//
// The reader clicks the letters and changes the values. The real TypeAuth JS answers.
const escape = (text) => String(text).replace(/[&<>"]/g, (c) => `&#${c.charCodeAt(0)};`);

const hosts = [...document.querySelectorAll('[data-live]')];
const [{ createTypeAuth }, actionTrees] = await Promise.all([import('./typeauth.js'), fetch(new URL('../demo/action-trees.json', import.meta.url)).then((x) => x.json())]);
const nodes = createTypeAuth(null, actionTrees);
for (const host of hosts) start(host);

function start(host) {
  const roles = [], calls = [];
  for (const line of host.textContent.trim().split('\n')) {
    if (line.startsWith('# ')) roles.push({ name: line.slice(2), on: true, text: '' });
    else if (line.startsWith('? ')) calls.push(call(line.slice(2)));
    else { if (!roles.length) roles.push({ name: '', on: true, text: '' }); roles.at(-1).text += line; }
  }
  for (const role of roles) role.tree = JSON.parse(role.text);

  host.innerHTML = `
    <div class="live__head">Try it <span>Click the letters and change the values.</span></div>
    <div class="live__in"><div class="live__trees"></div><ul aria-live="polite"></ul></div>`;
  const trees = host.querySelector('.live__trees'), list = host.querySelector('ul');
  trees.innerHTML = roles.map((role, i) => `<div class="live__tree" data-role="${i}">${role.name ? `<button type="button" class="live__role" role="switch" aria-checked="true"><i></i>${escape(role.name)}</button>` : ''}<pre>${draw(role.tree, [], '')}</pre></div>`).join('');
  list.innerHTML = calls.map((x) => `<li><code>${escape(x.text)}</code><b></b></li>`).join('');

  let first = true;
  const ask = () => {
    const typeAuth = createTypeAuth(roles.filter((role) => role.on).map((role) => JSON.stringify(clean(role.tree))), actionTrees);
    for (const [i, { method, args }] of calls.entries()) {
      const line = list.children[i], answer = line.lastChild, value = say(typeAuth[method](...args));
      if (answer.textContent === value) continue;
      answer.textContent = value;
      answer.className = { true: 'is-yes', false: 'is-no' }[value] ?? '';
      if (first) continue;
      line.classList.remove('is-new'); void line.offsetWidth; line.classList.add('is-new');
    }
    first = false;
  };

  const place = (element) => {
    const path = JSON.parse(element.dataset.path), last = path.pop();
    const role = roles[element.closest('[data-role]').dataset.role];
    if (last === undefined) return [role, 'tree'];
    return [path.reduce((tree, key) => tree[key], role.tree), last];
  };
  trees.addEventListener('click', (event) => {
    const button = event.target.closest('button');
    if (!button) return;
    if (button.role === 'switch') {
      const box = button.closest('[data-role]'), role = roles[box.dataset.role];
      role.on = !role.on;
      button.setAttribute('aria-checked', role.on);
      box.classList.toggle('is-off', !role.on);
    } else {
      const [tree, key] = place(button), letter = button.textContent.slice(1, -1);
      tree[key] = [...'rwdm'].filter((x) => tree[key].includes(x) !== (x === letter));
      button.setAttribute('aria-pressed', tree[key].includes(letter));
    }
    ask();
  });
  trees.addEventListener('input', (event) => {
    const [tree, key] = place(event.target);
    tree[key] = event.target.type === 'number' ? Number(event.target.value) : event.target.value;
    ask();
  });
  ask();
}

// 'CanWrite(ShopData.Warehouses, "3")' is the method canWrite, with the action and "3".
function call(text) {
  const [, name, path, rest] = /^(\w+)\(([\w.]+)(?:, (.*))?\)$/.exec(text);
  const action = nodes.findActionTreeNode(path);
  if (!action) throw new Error(`There is no action ${path}`);
  return { text, method: name[0].toLowerCase() + name.slice(1), args: [action, ...(rest ? JSON.parse(`[${rest}]`) : [])] };
}

function say(value) {
  if (typeof value !== 'object' || value === null) return value === null || value === '' ? 'nothing' : String(value);
  return value.wildCard ? 'every row' : value.accessibleIds.length ? `rows ${value.accessibleIds.join(', ')}` : 'no row';
}

// The letters that an action can have. A group can have all four.
function letters(path) {
  const node = path.length ? nodes.findActionTreeNode(path.join('.')) ?? nodes.findActionTreeNode(path.slice(0, -1).join('.')) : null;
  return { read: 'r', readWrite: 'rw', readWriteDelete: 'rwd', boolean: 'm', text: 'm' }[node?.type] ?? 'rwdm';
}

function draw(value, path, indent) {
  const at = `data-path="${escape(JSON.stringify(path))}"`, name = escape(path.join('.') || 'Everything');
  if (Array.isArray(value)) return `[${[...letters(path)].map((letter) => `<button type="button" class="live__letter" ${at} aria-label="${name}: ${letter}" aria-pressed="${value.includes(letter)}">"${letter}"</button>`).join('')}]`;
  if (typeof value === 'number') return `<input type="number" ${at} aria-label="${name}" min="0" max="100" step="5" value="${value}" style="width:4.2em">`;
  if (typeof value === 'string') return `"<input type="text" ${at} aria-label="${name}" value="${escape(value)}" style="width:${value.length + 3}ch">"`;
  const keys = Object.keys(value);
  return `{\n${keys.map((key, i) => `${indent}  <span class="live__key">"${escape(key)}"</span>: ${draw(value[key], [...path, key], indent + '  ')}${i < keys.length - 1 ? ',' : ''}\n`).join('')}${indent}}`;
}

// A group without letters is not a valid access tree, so it is left out.
function clean(tree) {
  if (Array.isArray(tree)) return tree.length ? tree : {};
  return Object.fromEntries(Object.entries(tree).filter(([, value]) => !Array.isArray(value) || value.length).map(([key, value]) => [key, typeof value === 'object' ? clean(value) : value]));
}
