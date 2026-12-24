import { createTypeAuth } from '../src/index.ts';
import { actionTrees, CRMActions, DataLevel, SystemActions } from './fixtures/shared-action-trees.ts';

const typeAuth = createTypeAuth('{}', actionTrees);

const read: boolean = typeAuth.canRead(CRMActions.SocialMediaComments);
const write: boolean = typeAuth.canWrite(DataLevel.Companies, '1', '1');
const login: boolean = typeAuth.canAccess(SystemActions.Login.MultipleSession);
const discount: number | null = typeAuth.accessValue(CRMActions.DecimalDiscount);
const schedule: string | null = typeAuth.accessValue(CRMActions.WorkSchedule);
const covered: boolean = typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 10, '1');

const listed: (number | null)[] | null = typeAuth.getReadableItems(DataLevel.Departments, '1').convertIds(Number);

// @ts-expect-error
typeAuth.getReadableItems(CRMActions.Customers);
// @ts-expect-error
typeAuth.canWrite(CRMActions.SocialMediaComments);
// @ts-expect-error
typeAuth.canDelete(CRMActions.Tickets);
// @ts-expect-error
typeAuth.canRead(SystemActions.Login.MultipleSession);
// @ts-expect-error
const notText: string | null = typeAuth.accessValue(CRMActions.DecimalDiscount);
// @ts-expect-error
typeAuth.accessValue(CRMActions.Customers);
// @ts-expect-error
typeAuth.can(CRMActions.Customers, 'x');

export { read, write, login, discount, schedule, covered, listed, notText };
