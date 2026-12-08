// Compiled by `npm test` only: the checks a generated module allows, and the ones TypeScript must refuse.
import { createTypeAuth } from '../src/index.ts';
import { actionTrees, CRMActions, DataLevel, SystemActions } from './fixtures/shared-action-trees.ts';

const typeAuth = createTypeAuth('{}', actionTrees);

const read: boolean = typeAuth.canRead(CRMActions.SocialMediaComments);
const write: boolean = typeAuth.canWrite(DataLevel.Companies, '1', '1');
const login: boolean = typeAuth.canAccess(SystemActions.Login.MultipleSession);
const discount: number | null = typeAuth.accessValue(CRMActions.DecimalDiscount);
const schedule: string | null = typeAuth.accessValue(CRMActions.WorkSchedule);
const covered: boolean = typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 10, '1');

// @ts-expect-error A read action can't be written.
typeAuth.canWrite(CRMActions.SocialMediaComments);
// @ts-expect-error Only a read-write-delete action can be deleted.
typeAuth.canDelete(CRMActions.Tickets);
// @ts-expect-error A boolean action is checked with canAccess.
typeAuth.canRead(SystemActions.Login.MultipleSession);
// @ts-expect-error A decimal action's value is a number.
const notText: string | null = typeAuth.accessValue(CRMActions.DecimalDiscount);
// @ts-expect-error Only text actions have a value.
typeAuth.accessValue(CRMActions.Customers);
// @ts-expect-error Accesses are r, w, d and m.
typeAuth.can(CRMActions.Customers, 'x');

export { read, write, login, discount, schedule, covered, notText };
