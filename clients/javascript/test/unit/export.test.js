import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createTypeAuth as create } from '../../src/index.ts';
import * as shared from '../fixtures/shared-action-trees.ts';

const createTypeAuth = (accessTrees, trees, options) => create(accessTrees, trees, { unitTest: true, ...options });

const json = JSON.parse(readFileSync(new URL('../fixtures/shared-action-trees.json', import.meta.url), 'utf8'));

function actions(value, found = []) {
  if (value?.kind === 'action') found.push(value);
  else if (value && typeof value === 'object') Object.values(value).forEach((child) => actions(child, found));
  return found;
}

test('the TypeScript module holds the JSON document as it is', () => {
  assert.deepEqual(JSON.parse(JSON.stringify(shared.actionTrees)), json);
});

test('the named exports are the document actions, each at its path', () => {
  const named = actions({ CRMActions: shared.CRMActions, DataLevel: shared.DataLevel, SystemActions: shared.SystemActions });
  const paths = (list) => list.map((action) => action.path).sort();

  assert.deepEqual(paths(named), paths(actions(shared.actionTrees)));
  assert.equal(shared.SystemActions.UserModule.Users.path, 'SystemActions.UserModule.Users');
  for (const action of named) assert.equal(action.path.endsWith(`.${action.id}`), true);
});

test('the JSON and the module give the same answers', () => {
  const tree = '{"CRMActions":{"Customers":["r","w"],"DecimalDiscount":12.5},"SystemActions":{"Login":["m"]}}';
  const fromJson = createTypeAuth(tree, json);
  const fromModule = createTypeAuth(tree, shared.actionTrees);

  for (const typeAuth of [fromJson, fromModule]) {
    assert.equal(typeAuth.canWrite(shared.CRMActions.Customers), true);
    assert.equal(typeAuth.canDelete(shared.CRMActions.Customers), false);
    assert.equal(typeAuth.canAccess(shared.SystemActions.Login.DestroyOtherSession), true);
    assert.equal(typeAuth.accessValue(shared.CRMActions.DecimalDiscount), 12.5);
  }
});
