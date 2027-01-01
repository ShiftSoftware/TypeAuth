// The JavaScript examples of TypeAuth.Docs. The pages show the lines between the "--8<--" marks, and the asserts check
// what the pages say about them.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createTypeAuth as create, TypeAuthError } from '../../src/index.ts';
import { actionTrees, ShopActions, ShopData } from '../../../../TypeAuth.Docs/docs/assets/demo/action-trees.ts';

const createTypeAuth = (accessTrees, trees, options) => create(accessTrees, trees, { unitTest: true, ...options });

test('checks', () => {
  const user = { accessTrees: ['{"ShopActions":{"Invoices":["r","w"],"SeeCostPrice":["m"],"MaxDiscount":10}}'] };

  // --8<-- [start:checks]
  const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

  typeAuth.canRead(ShopActions.Invoices);          // true
  typeAuth.canWrite(ShopActions.Invoices);         // true
  typeAuth.canDelete(ShopActions.Invoices);        // false
  typeAuth.canAccess(ShopActions.SeeCostPrice);    // true
  typeAuth.accessValue(ShopActions.MaxDiscount);   // 10
  typeAuth.covers(ShopActions.MaxDiscount, 12);    // false
  // --8<-- [end:checks]

  assert.equal(typeAuth.canRead(ShopActions.Invoices), true);
  assert.equal(typeAuth.canWrite(ShopActions.Invoices), true);
  assert.equal(typeAuth.canDelete(ShopActions.Invoices), false);
  assert.equal(typeAuth.canAccess(ShopActions.SeeCostPrice), true);
  assert.equal(typeAuth.accessValue(ShopActions.MaxDiscount), 10);
  assert.equal(typeAuth.covers(ShopActions.MaxDiscount, 12), false);
  assert.throws(() => typeAuth.canWrite(ShopActions.Reports), TypeError);
  // Without a bundler: an action found by its path in the exported JSON.
  assert.equal(typeAuth.canWrite(typeAuth.findActionTreeNode('ShopActions.Invoices')), true);
  assert.equal(typeAuth.findActionTreeNode('ShopActions.Invocies'), null);
});

test('rows', () => {
  const user = { accessTrees: ['{"ShopData":{"Warehouses":{"1":["r","w"],"3":["r"]}}}'] };
  const orders = [{ id: 1, warehouseId: '1' }, { id: 2, warehouseId: '2' }, { id: 3, warehouseId: '3' }];
  const typeAuth = createTypeAuth(user.accessTrees, actionTrees);

  // --8<-- [start:rows]
  typeAuth.canRead(ShopData.Warehouses, '1');     // true
  typeAuth.canWrite(ShopData.Warehouses, '3');    // false, only read
  typeAuth.canRead(ShopData.Warehouses, '2');     // false, it is not in the list

  const readable = typeAuth.getReadableItems(ShopData.Warehouses);
  const visible = orders.filter((order) => readable.hasAccessTo(order.warehouseId));    // orders 1 and 3
  // --8<-- [end:rows]

  assert.equal(typeAuth.canRead(ShopData.Warehouses, '1'), true);
  assert.equal(typeAuth.canWrite(ShopData.Warehouses, '3'), false);
  assert.equal(typeAuth.canRead(ShopData.Warehouses, '2'), false);
  assert.deepEqual(visible.map((order) => order.id), [1, 3]);
  assert.throws(() => typeAuth.canRead(ShopData.Warehouses), TypeError);

  // --8<-- [start:convert]
  const ids = readable.convertIds(Number);    // [1, 3]

  // null: every row, so no filter.
  // []:   no row, so return nothing. Do not skip the filter.
  // --8<-- [end:convert]

  assert.deepEqual(ids, [1, 3]);
  assert.equal(createTypeAuth('{"ShopData":["r"]}', actionTrees).getReadableItems(ShopData.Warehouses).convertIds(Number), null);
  assert.deepEqual(createTypeAuth('{}', actionTrees).getReadableItems(ShopData.Warehouses).convertIds(Number), []);
});

test('a rule written in C# needs the same rule in JavaScript', () => {
  const action = { kind: 'action', id: 'ExportLevel', path: 'LimitActions.ExportLevel', name: 'Export level', description: null, type: 'text', dynamic: false, decimal: false, minimum: 'none', maximum: 'high', combine: { rule: 'pick' } };
  const trees = [{ kind: 'tree', id: 'LimitActions', path: 'LimitActions', name: 'Limits', description: null, items: [action] }];
  const user = { accessTrees: ['{"LimitActions":{"ExportLevel":"low"}}', '{"LimitActions":{"ExportLevel":"medium"}}'] };

  // --8<-- [start:rules]
  const levels = ['none', 'low', 'medium', 'high'];

  const typeAuth = createTypeAuth(user.accessTrees, trees, {
    rules: {
      'LimitActions.ExportLevel': { winner: (a, b) => (levels.indexOf(a) >= levels.indexOf(b) ? a : b) }
    }
  });
  // --8<-- [end:rules]

  assert.equal(typeAuth.accessValue(action), 'medium');
  assert.throws(() => createTypeAuth(user.accessTrees, trees).accessValue(action), TypeAuthError);
});
