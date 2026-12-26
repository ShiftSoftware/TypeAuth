import { createTypeAuth, type Access, type Action, type TextAction } from '../src/index.ts';
import { actionTrees, CRMActions, DataLevel, SystemActions } from './fixtures/shared-action-trees.ts';

const typeAuth = createTypeAuth('{}', actionTrees);

const read: boolean = typeAuth.canRead(CRMActions.SocialMediaComments);
const write: boolean = typeAuth.canWrite(DataLevel.Companies, '1', '1');
const login: boolean = typeAuth.canAccess(SystemActions.Login.MultipleSession);
const discount: number | null = typeAuth.accessValue(CRMActions.DecimalDiscount);
const schedule: string | null = typeAuth.accessValue(CRMActions.WorkSchedule);
const covered: boolean = typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 10, '1');

const listed: (number | null)[] | null = typeAuth.getReadableItems(DataLevel.Departments, '1').convertIds(Number);

const user: { departmentId?: string | null } = {};
const own: boolean = createTypeAuth(undefined, actionTrees).canRead(DataLevel.Departments, null, user.departmentId);
const everyRow: boolean = typeAuth.can(DataLevel.Departments, 'r');

export const guard = (action: Action, access: Access, id: string): boolean => (action.dynamic ? typeAuth.can(action, access, id) : typeAuth.can(action, access));
export const limit = (action: TextAction, id: string): string | number | null => (action.dynamic ? typeAuth.accessValue(action, id) : typeAuth.accessValue(action));
const found = typeAuth.findActionTreeNode('DataLevel.Departments');
export const foundRow: boolean = found?.kind === 'action' && found.dynamic && typeAuth.can(found, 'r', '7');

// @ts-expect-error
typeAuth.canRead(DataLevel.Departments);
// @ts-expect-error
typeAuth.canWrite(DataLevel.Departments);
// @ts-expect-error
typeAuth.canDelete(DataLevel.Departments);
// @ts-expect-error
typeAuth.canAccess(DataLevel.Cities);
// @ts-expect-error
typeAuth.accessValue(DataLevel.DiscountByDepartment);
// @ts-expect-error
typeAuth.canWrite(CRMActions.Customers, '7');
// @ts-expect-error
typeAuth.canDelete(CRMActions.Customers, '7');
// @ts-expect-error
typeAuth.canAccess(SystemActions.Login.MultipleSession, '7');
// @ts-expect-error
typeAuth.accessValue(CRMActions.WorkSchedule, '7');
// @ts-expect-error
typeAuth.canRead(DataLevel.Departments, user.departmentId);
// @ts-expect-error
typeAuth.can(DataLevel.Departments, 'r', user.departmentId);
// @ts-expect-error
typeAuth.accessValue(DataLevel.DiscountByDepartmentDecimal);
// @ts-expect-error
typeAuth.covers(DataLevel.DiscountByDepartmentDecimal, 10);
// @ts-expect-error
typeAuth.canRead(CRMActions.Customers, '7');
// @ts-expect-error
typeAuth.can(CRMActions.Customers, 'r', '7');
// @ts-expect-error
typeAuth.accessValue(CRMActions.DecimalDiscount, '7');
// @ts-expect-error
typeAuth.covers(CRMActions.DecimalDiscount, 10, '7');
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

export { read, write, login, discount, schedule, covered, listed, own, everyRow, notText };
