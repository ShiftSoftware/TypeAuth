import test from 'node:test';
import assert from 'node:assert/strict';
import { ACCESS_TREE_CLAIM, createTypeAuth as create, TypeAuthError } from '../../src/index.ts';
import { decimalText } from '../../src/decimal.ts';
import { actionTrees, CRMActions, DataLevel, SystemActions } from '../fixtures/shared-action-trees.ts';

const SELF = '_shift_software_type_auth_core_self_reference';
const UNASSIGNED = '_shift_software_type_auth_core_empty_or_null';
const createTypeAuth = (accessTrees, trees, options) => create(accessTrees, trees, { unitTest: true, ...options });

test('takes one access tree, or every tree of the user', () => {
  const one = createTypeAuth('{"CRMActions":{"Customers":["r"]}}', actionTrees);
  const two = createTypeAuth(['{"CRMActions":{"Customers":["r"]}}', '{"CRMActions":{"Customers":["w"]}}'], actionTrees);

  assert.equal(one.canWrite(CRMActions.Customers), false);
  assert.equal(two.canRead(CRMActions.Customers), true);
  assert.equal(two.canWrite(CRMActions.Customers), true);
  assert.equal(createTypeAuth([], actionTrees).canRead(CRMActions.Customers), false);
  assert.equal(ACCESS_TREE_CLAIM, 'ShiftSoftware/TypeAuth/Claims/AccessTree');
});

test('a wildcard on a tree grants every action beneath it', () => {
  const typeAuth = createTypeAuth('{"SystemActions":["r","w","d","m"]}', actionTrees);

  assert.equal(typeAuth.canDelete(SystemActions.UserModule.Roles), true);
  assert.equal(typeAuth.canAccess(SystemActions.Login.MultipleSession), true);
  assert.equal(typeAuth.canRead(CRMActions.Customers), false);
});

test('dynamic actions check a row, the self row and the unassigned row', () => {
  const tree = JSON.stringify({ DataLevel: { Departments: { 7: ['r', 'w'], [SELF]: ['r', 'w', 'd'] }, Cities: { _shift_software_type_auth_core_empty_or_null: ['m'] } } });
  const typeAuth = createTypeAuth(tree, actionTrees);

  assert.equal(typeAuth.canWrite(DataLevel.Departments, '7'), true);
  assert.equal(typeAuth.canDelete(DataLevel.Departments, '7'), false);
  assert.equal(typeAuth.canDelete(DataLevel.Departments, '9'), false);
  assert.equal(typeAuth.canDelete(DataLevel.Departments, '9', '9'), true);
  assert.equal(typeAuth.canAccess(DataLevel.Cities, null), true);
  assert.equal(typeAuth.canAccess(DataLevel.Cities, '3'), false);
});

test('refuses a dynamic action without a row id', () => {
  const tree = JSON.stringify({ DataLevel: { Departments: { [UNASSIGNED]: ['r', 'w', 'd'] }, Cities: { [UNASSIGNED]: ['m'] }, DiscountByDepartmentDecimal: { [UNASSIGNED]: '10' } } });
  const typeAuth = createTypeAuth(tree, actionTrees);
  const user = {};

  for (const id of [[], [undefined], [user.departmentId, '7']]) {
    assert.throws(() => typeAuth.canRead(DataLevel.Departments, ...id), /DataLevel\.Departments .* checked for one row/);
    assert.throws(() => typeAuth.canWrite(DataLevel.Departments, ...id), TypeError);
    assert.throws(() => typeAuth.canDelete(DataLevel.Departments, ...id), TypeError);
    assert.throws(() => typeAuth.canAccess(DataLevel.Cities, ...id), TypeError);
    assert.throws(() => typeAuth.accessValue(DataLevel.DiscountByDepartmentDecimal, ...id), TypeError);
    assert.throws(() => typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 5, ...id), TypeError);
  }
  assert.throws(() => typeAuth.can(DataLevel.Departments, 'r', undefined), TypeError);
  assert.equal(typeAuth.canRead(DataLevel.Departments, null), true);
});

test('null reads the unassigned row in the can calls, and not in accessValue and covers, as in C#', () => {
  const tree = JSON.stringify({ DataLevel: { Cities: { [UNASSIGNED]: ['m'] }, DiscountByDepartmentDecimal: { [UNASSIGNED]: '10' } } });
  const typeAuth = createTypeAuth(tree, actionTrees);

  assert.equal(typeAuth.canAccess(DataLevel.Cities, null), true);
  assert.equal(typeAuth.accessValue(DataLevel.DiscountByDepartmentDecimal, null), 0);
  assert.equal(typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 5, null), false);
  assert.throws(() => typeAuth.accessValue(DataLevel.DiscountByDepartmentDecimal), (error) => !error.message.includes('null'));
});

test('can without a row id asks about every row, as in C#', () => {
  const some = createTypeAuth(JSON.stringify({ DataLevel: { Departments: { 7: ['r'], [SELF]: ['r'], [UNASSIGNED]: ['r'] } } }), actionTrees);
  const every = createTypeAuth('{"DataLevel":{"Departments":["r"]}}', actionTrees);

  assert.equal(some.can(DataLevel.Departments, 'r'), false);
  assert.equal(every.can(DataLevel.Departments, 'r'), true);
  assert.equal(every.can(DataLevel.Departments, 'w'), false);
});

test('refuses a row id for an action that has no rows', () => {
  const typeAuth = createTypeAuth('{"CRMActions":["r","w","d","m"],"SystemActions":["m"]}', actionTrees);

  for (const id of [['7'], [null], [undefined, '7']]) {
    assert.throws(() => typeAuth.canRead(CRMActions.Customers, ...id), /CRMActions\.Customers .* has no rows/);
    assert.throws(() => typeAuth.canWrite(CRMActions.Customers, ...id), TypeError);
    assert.throws(() => typeAuth.canDelete(CRMActions.Customers, ...id), TypeError);
    assert.throws(() => typeAuth.canAccess(SystemActions.Login.MultipleSession, ...id), TypeError);
    assert.throws(() => typeAuth.can(CRMActions.Customers, 'r', ...id), TypeError);
    assert.throws(() => typeAuth.accessValue(CRMActions.DecimalDiscount, ...id), TypeError);
    assert.throws(() => typeAuth.covers(CRMActions.DecimalDiscount, 5, ...id), TypeError);
  }
  assert.equal(typeAuth.canRead(CRMActions.Customers, undefined), true);
});

test('an empty self id stands for no row', () => {
  const tree = JSON.stringify({ DataLevel: { Departments: { 7: ['r'], [SELF]: ['r', 'w', 'd'] } } });
  const typeAuth = createTypeAuth(tree, actionTrees);

  for (const none of [null, undefined]) {
    assert.equal(typeAuth.canRead(DataLevel.Departments, '7', none), true);
    assert.equal(typeAuth.canWrite(DataLevel.Departments, '7', none), false);
    assert.equal(typeAuth.canWrite(DataLevel.Departments, null, none), false);
    assert.equal(typeAuth.canWrite(DataLevel.Departments, '9', none, '9'), true);
    assert.deepEqual(typeAuth.getReadableItems(DataLevel.Departments, none).accessibleIds, ['7']);
    assert.deepEqual(typeAuth.getWritableItems(DataLevel.Departments, none, '9').accessibleIds, ['9']);
    assert.deepEqual(typeAuth.getDeletableItems(DataLevel.Departments, none).accessibleIds, []);
    assert.deepEqual(typeAuth.getAccessibleItems(DataLevel.Departments, (access) => access === 'd', none, '9').accessibleIds, ['9']);
    assert.deepEqual(typeAuth.getAccessibleItemsByAccess(DataLevel.Departments, none).write.accessibleIds, []);
  }
  assert.throws(() => typeAuth.canRead(DataLevel.Departments, '7', 7), TypeError);
});

test('no access trees grant nothing', () => {
  for (const none of [undefined, null, [], '', [undefined], [null, '']]) {
    const typeAuth = createTypeAuth(none, actionTrees);

    assert.equal(typeAuth.canRead(CRMActions.Customers), false);
    assert.equal(typeAuth.canRead(DataLevel.Departments, null), false);
    assert.equal(typeAuth.accessValue(CRMActions.DecimalDiscount), 0);
    assert.deepEqual(typeAuth.getReadableItems(DataLevel.Departments, '7').accessibleIds, []);
  }
});

test('lists the rows of a dynamic action', () => {
  const tree = JSON.stringify({ DataLevel: { Departments: { 7: ['r', 'w'], [SELF]: ['r'], _shift_software_type_auth_core_empty_or_null: ['r'] }, Companies: ['r'] } });
  const typeAuth = createTypeAuth(tree, actionTrees);
  const readable = typeAuth.getReadableItems(DataLevel.Departments, '9');

  assert.equal(readable.wildCard, false);
  assert.deepEqual(readable.accessibleIds, ['9', '7', '_shift_software_type_auth_core_empty_or_null']);
  assert.equal(readable.hasAccessTo('7'), true);
  assert.equal(readable.hasAccessTo('8'), false);
  assert.deepEqual(readable.convertIds(Number), [9, 7, null]);
  assert.equal(readable.hasAccessTo(Number, 8, null), true);
  assert.equal(readable.hasAccessTo(Number, 8), false);
  assert.throws(() => readable.hasAccessTo(Number), TypeError);

  assert.deepEqual(typeAuth.getWritableItems(DataLevel.Departments, '9').accessibleIds, ['7']);
  assert.deepEqual(typeAuth.getDeletableItems(DataLevel.Departments).accessibleIds, []);

  const companies = typeAuth.getAccessibleItemsByAccess(DataLevel.Companies);
  assert.equal(companies.read.wildCard, true);
  assert.equal(companies.read.convertIds(Number), null);
  assert.equal(companies.read.hasAccessTo(Number, 1), true);
  assert.equal(companies.for('w'), companies.write);
  assert.equal(companies.write.wildCard, false);
  assert.throws(() => companies.for('x'), TypeError);

  assert.throws(() => typeAuth.getReadableItems(CRMActions.Customers), TypeError);
  assert.throws(() => typeAuth.getReadableItems(DataLevel.Departments, 9), TypeError);
  assert.throws(() => typeAuth.getAccessibleItems(DataLevel.Departments, 'r'), TypeError);
});

test('refuses a converter that cannot read a row id', () => {
  const tree = JSON.stringify({ DataLevel: { Departments: { aB3: ['r'], [UNASSIGNED]: ['r'] } } });
  const readable = createTypeAuth(tree, actionTrees).getReadableItems(DataLevel.Departments);
  const keys = new Map([['zZ9', 9]]);

  assert.throws(() => readable.hasAccessTo(Number, Number('zZ9')), /can't read the row id "aB3"/);
  assert.throws(() => readable.hasAccessTo((id) => keys.get(id), keys.get('other')), TypeError);
  assert.throws(() => readable.hasAccessTo((id) => keys.get(id) ?? null, null), TypeError);
  assert.throws(() => readable.convertIds(Number), TypeError);
  assert.equal(readable.hasAccessTo((id) => id, 'zZ9', null), true);
  assert.equal(readable.hasAccessTo((id) => id, 'zZ9'), false);
  assert.deepEqual(readable.convertIds((id) => id), ['aB3', null]);
});

test('refuses a list of action trees that holds something else', () => {
  const tree = '{"CRMActions":["r","w","d"],"SystemActions":["m"]}';
  const userModule = createTypeAuth(tree, actionTrees).findActionTreeNode('SystemActions.UserModule');

  assert.equal(userModule.kind, 'tree');
  for (const wrong of [CRMActions, CRMActions.Customers, actionTrees, userModule, undefined, null, 'CRMActions']) {
    assert.throws(() => createTypeAuth(tree, [wrong]), /holds root trees/);
  }
  const one = createTypeAuth(tree, actionTrees.trees.filter((x) => x.id === 'CRMActions'));
  assert.equal(one.canWrite(CRMActions.Customers), true);
  assert.equal(one.canAccess(SystemActions.Login.MultipleSession), false);
});

test('covers reads very small and very large numbers', () => {
  const typeAuth = createTypeAuth('{"CRMActions":{"DecimalDiscount":"0.0000002"}}', actionTrees);
  const covers = (value) => typeAuth.covers(CRMActions.DecimalDiscount, value);

  const text = (value) => decimalText(value);
  assert.deepEqual([1e-7, -1e-7, 2.5e-9, -2.5e-9, 1e21, -1e21, 1.5e21, -1.25e22, 0.5, -3, 0].map(text), [
    '0.0000001', '-0.0000001', '0.0000000025', '-0.0000000025', '1000000000000000000000', '-1000000000000000000000',
    '1500000000000000000000', '-12500000000000000000000', '0.5', '-3', '0'
  ]);
  assert.deepEqual([1e-7, 2e-7, 2.1e-7, 3e-7, -1e-7, -2.5e-9, 1e21, 1.5e22].map(covers), [true, true, false, false, true, true, false, false]);
  for (const value of [NaN, Infinity, -Infinity]) assert.throws(() => covers(value), RangeError);
});

test('refuses to run on a server', () => {
  const { process } = globalThis;
  const navigator = Object.getOwnPropertyDescriptor(globalThis, 'navigator');
  const refused = (error) => error instanceof TypeAuthError && /doesn't support servers/.test(error.message);

  assert.throws(() => create('{}', actionTrees), refused);
  assert.throws(() => create('{}', actionTrees, { unitTest: 'yes' }), refused);
  assert.equal(create('{"CRMActions":["r"]}', actionTrees, { unitTest: true }).canRead(CRMActions.Customers), true);
  try {
    globalThis.document = {};
    assert.equal(create('{"CRMActions":["r"]}', actionTrees).canRead(CRMActions.Customers), true, 'a page, or a simulated one');
    delete globalThis.document;
    for (const other of [undefined, { env: {} }, { env: {}, versions: {} }]) {
      globalThis.process = other;
      assert.equal(create('{"CRMActions":["r"]}', actionTrees).canRead(CRMActions.Customers), true, 'a web worker or React Native');
    }
    for (const host of ['Deno', 'EdgeRuntime']) {
      globalThis[host] = 'host';
      assert.throws(() => create('{}', actionTrees), refused, host);
      delete globalThis[host];
    }
    Object.defineProperty(globalThis, 'navigator', { value: { userAgent: 'Cloudflare-Workers' }, configurable: true });
    assert.throws(() => create('{}', actionTrees), refused, 'Cloudflare Workers');
  } finally {
    globalThis.process = process;
    delete globalThis.document;
    delete globalThis.Deno;
    delete globalThis.EdgeRuntime;
    Object.defineProperty(globalThis, 'navigator', navigator);
  }
});

test('finds a tree or an action by its path', () => {
  const typeAuth = createTypeAuth('{}', actionTrees);

  assert.equal(typeAuth.findActionTreeNode('CRMActions.Customers'), CRMActions.Customers);
  assert.equal(typeAuth.findActionTreeNode('SystemActions.Login').kind, 'tree');
  assert.equal(typeAuth.findActionTreeNode('SystemActions'), actionTrees.trees.find((tree) => tree.id === 'SystemActions'));
  assert.equal(typeAuth.findActionTreeNode('CRMActions.customers'), null);
  assert.equal(typeAuth.findActionTreeNode(''), null);
});

test('text and decimal values, and what they cover', () => {
  const typeAuth = createTypeAuth(
    ['{"CRMActions":{"DecimalDiscount":"15.50","WorkSchedule":"08:00 - 12:00"}}', '{"CRMActions":{"DecimalDiscount":9,"WorkSchedule":"13:00 - 17:00"}}'],
    actionTrees
  );

  assert.equal(typeAuth.accessValue(CRMActions.DecimalDiscount), 15.5);
  assert.equal(typeAuth.accessValue(CRMActions.WorkSchedule), '08:00 - 12:00, 13:00 - 17:00');
  assert.equal(typeAuth.covers(CRMActions.DecimalDiscount, 15), true);
  assert.equal(typeAuth.covers(CRMActions.DecimalDiscount, '15.6'), false);
  assert.equal(typeAuth.covers(CRMActions.WorkSchedule, '13:00 - 17:00'), true);
  assert.equal(typeAuth.covers(CRMActions.WorkSchedule, '18:00 - 19:00'), false);
  assert.equal(createTypeAuth('{}', actionTrees).accessValue(CRMActions.DecimalDiscount), 0);
});

test('a C# function is needed only where values meet', () => {
  const single = createTypeAuth('{"CRMActions":{"DiscountValue":"20"}}', actionTrees);
  const several = ['{"CRMActions":{"DiscountValue":"20"}}', '{"CRMActions":{"DiscountValue":"7"}}'];

  assert.equal(single.accessValue(CRMActions.DiscountValue), '20');
  assert.equal(single.covers(CRMActions.DiscountValue, '0'), true);
  assert.throws(() => single.covers(CRMActions.DiscountValue, '10'), TypeAuthError);
  assert.throws(() => createTypeAuth(several, actionTrees).accessValue(CRMActions.DiscountValue), TypeAuthError);

  const winner = (a, b) => String(Math.max(Number(a), Number(b)));
  const withRule = createTypeAuth(several, actionTrees, { rules: { 'CRMActions.DiscountValue': { winner } } });
  assert.equal(withRule.accessValue(CRMActions.DiscountValue), '20');
  assert.equal(withRule.covers(CRMActions.DiscountValue, '10'), true);
});

test('refuses rules that match no C# function', () => {
  const covers = () => true;
  assert.throws(() => createTypeAuth('{}', actionTrees, { rules: { 'CRMActions.Nothing': { covers } } }), TypeError);
  assert.throws(() => createTypeAuth('{}', actionTrees, { rules: { 'CRMActions.WorkSchedule': { covers } } }), TypeError);
  assert.throws(() => createTypeAuth('{}', actionTrees, { rules: { 'CRMActions.DiscountValue': { covers } } }), TypeError);
});

test('refuses a check that C# would not compile', () => {
  const typeAuth = createTypeAuth('{"CRMActions":["r","w","d","m"]}', actionTrees);

  assert.throws(() => typeAuth.canWrite(CRMActions.SocialMediaComments), TypeError);
  assert.throws(() => typeAuth.canAccess(CRMActions.Customers), TypeError);
  assert.throws(() => typeAuth.accessValue(CRMActions.Customers), TypeError);
  assert.throws(() => typeAuth.can(CRMActions.Customers, 'x'), TypeError);
  assert.throws(() => typeAuth.canRead({ path: 'CRMActions.Customers' }), TypeError);
  assert.throws(() => typeAuth.canRead(DataLevel.Countries, 7), TypeError);
  assert.equal(typeAuth.can(CRMActions.Customers, 'm'), true);
});

test('refuses what is not an access tree or an action tree document', () => {
  assert.throws(() => createTypeAuth('{"CRMActions":', actionTrees), SyntaxError);
  assert.throws(() => createTypeAuth({ CRMActions: ['r'] }, actionTrees), TypeError);
  assert.throws(() => createTypeAuth('{}', { format: 2, trees: [] }), TypeError);
  assert.equal(createTypeAuth('{"CRMActions":["r"]}', actionTrees.trees).canRead(CRMActions.Customers), true);
});
