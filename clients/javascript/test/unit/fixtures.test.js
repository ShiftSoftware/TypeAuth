import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createTypeAuth as create } from '../../src/index.ts';

const createTypeAuth = (accessTrees, trees, options) => create(accessTrees, trees, { unitTest: true, ...options });

const fixtures = JSON.parse(readFileSync(new URL('../fixtures/checks.json', import.meta.url), 'utf8'));

const maxInt = (first, second) => String(Math.max(parseInt32(first), parseInt32(second)));
const pathCovers = (held, entry) => held === entry || entry.startsWith(`${held.replace(/\/+$/, '')}/`);

function parseInt32(text) {
  if (!/^[\t-\r ]*[+-]?\d+[\t-\r ]*$/.test(text)) throw new Error(`int.Parse: "${text}" is not a number.`);
  const value = Number(text.trim());
  if (value < -2147483648 || value > 2147483647) throw new Error(`int.Parse: "${text}" is out of range.`);
  return value;
}

function actionsOf(document) {
  const actions = new Map();
  const walk = (items) => items.forEach((item) => (item.kind === 'tree' ? walk(item.items) : actions.set(item.path, item)));
  walk(document.trees);
  return actions;
}

function rulesOf(actions) {
  const rules = {};
  for (const action of actions.values()) {
    if (action.combine?.rule === 'pick') rules[action.path] = { winner: maxInt };
    if (action.combine?.rule === 'list') rules[action.path] = { covers: pathCovers };
  }
  return rules;
}

const LISTED = { r: ['getReadableItems', 'read'], w: ['getWritableItems', 'write'], d: ['getDeletableItems', 'delete'], m: [null, 'maximum'] };
const TYPED = { r: ['canRead', ['read', 'readWrite', 'readWriteDelete']], w: ['canWrite', ['readWrite', 'readWriteDelete']], d: ['canDelete', ['readWriteDelete']], m: ['canAccess', ['boolean']] };

function outcome(run) {
  try {
    return { value: run() };
  } catch (error) {
    return { throws: error };
  }
}

function compareItems(failures, where, expected, actual) {
  if (actual.throws) {
    failures.push(`${where}: C# gives ${JSON.stringify(expected)}, JS throws ${actual.throws.message}`);
    return;
  }
  const { wildCard, accessibleIds } = actual.value;
  const given = wildCard && accessibleIds.length === 0 ? '*' : JSON.stringify([...accessibleIds].sort());
  const want = expected === '*' ? expected : JSON.stringify([...expected].sort());
  if (given !== want) failures.push(`${where}: C# gives ${want}, JS gives ${given}`);
}

function compare(failures, where, expected, actual, decimal) {
  if (expected !== null && typeof expected === 'object') {
    if (!actual.throws) failures.push(`${where}: C# throws ${expected.throws}, JS gives ${JSON.stringify(actual.value)}`);
    return;
  }
  if (actual.throws) {
    failures.push(`${where}: C# gives ${JSON.stringify(expected)}, JS throws ${actual.throws.message}`);
    return;
  }
  const want = decimal && expected !== null ? Number(expected) : expected;
  if (!Object.is(actual.value, want)) failures.push(`${where}: C# gives ${JSON.stringify(want)}, JS gives ${JSON.stringify(actual.value)}`);
}

test('every case gives the answer C# gives', () => {
  const failures = [];
  let checks = 0;

  for (const fixture of fixtures.cases) {
    const document = fixtures.actionTrees[fixture.actionTrees];
    const actions = actionsOf(document);
    const name = `${fixture.name} ${JSON.stringify(fixture.accessTrees).slice(0, 160)}`;
    const built = outcome(() => createTypeAuth(fixture.accessTrees, document, { rules: rulesOf(actions) }));

    if (fixture.throws) {
      checks++;
      if (!built.throws) failures.push(`${name}: C# refuses the trees (${fixture.throws}), JS takes them`);
      continue;
    }
    if (built.throws) {
      failures.push(`${name}: JS refuses the trees: ${built.throws.message}`);
      continue;
    }

    const typeAuth = built.value;
    for (const [kind, path, id, selfId, expected] of fixture.checks) {
      const action = actions.get(path);
      const row = action.dynamic ? [id, ...selfId] : [];
      const where = `${name} ${kind} ${path} ${JSON.stringify(row)}`;

      if (kind === 'can') {
        for (const access of ['r', 'w', 'd', 'm']) {
          checks++;
          compare(failures, `${where} ${access}`, expected.includes(access), outcome(() => typeAuth.can(action, access, ...row)));
          const [method, types] = TYPED[access];
          if (types.includes(action.type)) compare(failures, `${where} ${method}`, expected.includes(access), outcome(() => typeAuth[method](action, ...row)));
        }
      } else if (kind === 'value') {
        checks++;
        compare(failures, where, expected, outcome(() => typeAuth.accessValue(action, ...row)), action.decimal);
      } else if (kind === 'items') {
        checks++;
        compareItems(failures, `${where} w or m`, expected.wm, outcome(() => typeAuth.getAccessibleItems(action, (access) => access === 'w' || access === 'm', ...selfId)));
        for (const access of ['r', 'w', 'd', 'm']) {
          checks++;
          const [method, property] = LISTED[access];
          const listed = outcome(() => typeAuth.getAccessibleItemsByAccess(action, ...selfId));
          compareItems(failures, `${where} ${property}`, expected[access], listed.throws ? listed : { value: listed.value[property] });
          compareItems(failures, `${where} ${access}`, expected[access], outcome(() => typeAuth.getAccessibleItems(action, (given) => given === access, ...selfId)));
          if (method && TYPED[access][1].includes(action.type)) compareItems(failures, `${where} ${method}`, expected[access], outcome(() => typeAuth[method](action, ...selfId)));
        }
      } else {
        for (const [candidate, answer] of expected) {
          checks++;
          compare(failures, `${where} ${JSON.stringify(candidate)}`, answer, outcome(() => typeAuth.covers(action, candidate, ...row)));
        }
      }
    }
  }

  assert.ok(checks > 40000, `only ${checks} checks ran`);
  assert.deepEqual(failures.slice(0, 25), [], `${failures.length} of ${checks} checks differ from C#`);
});
