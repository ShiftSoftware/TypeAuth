import test from 'node:test';
import assert from 'node:assert/strict';
import { ACCESS_TREE_CLAIM, createTypeAuth, TypeAuthError } from '../../src/index.ts';
import { actionTrees, CRMActions, DataLevel, SystemActions } from '../fixtures/shared-action-trees.ts';

const SELF = '_shift_software_type_auth_core_self_reference';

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
  assert.equal(typeAuth.canAccess(DataLevel.Cities), true);
  assert.equal(typeAuth.canAccess(DataLevel.Cities, '3'), false);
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
