export type Actor = 'employee' | 'manager' | 'hr' | 'director' | 'admin';
export type Permission =
  | 'personal.read' | 'attendance.self' | 'leave.self' | 'payslip.self'
  | 'team.read' | 'leave.manager-approve' | 'overtime.manager-review'
  | 'account.view_self' | 'employee.view_scope' | 'attendance.view_scope'
  | 'attendance.confirm_exception' | 'attendance.view_history'
  | 'shift.view' | 'shift_schedule.view' | 'leave.view_scope'
  | 'leave.approve_manager' | 'leave.view_history'
  | 'overtime.view_scope' | 'overtime.create_for_report' | 'overtime.update_draft'
  | 'overtime.submit' | 'overtime.add_information' | 'overtime.cancel_pending'
  | 'overtime.view_history' | 'approval.view_inbox' | 'approval.view_scope'
  | 'approval.view_history' | 'dashboard.view_scope' | 'report.run'
  | 'notification.view_self'
  | 'employees.manage' | 'attendance.manage' | 'leave.hr-approve' | 'payroll.manage'
  | 'configuration.manage' | 'reports.hr' | 'ai.review' | 'reports.strategic'
  | 'escalation.review' | 'accounts.manage' | 'roles.manage' | 'organization.configure' | 'settings.manage' | 'access_context.configure';

const actorPermissions: Record<Actor, readonly Permission[]> = {
  employee: ['personal.read','attendance.self','leave.self','payslip.self'],
  manager: [
    'account.view_self', 'employee.view_scope', 'attendance.view_scope',
    'attendance.confirm_exception', 'attendance.view_history', 'shift.view',
    'shift_schedule.view', 'leave.view_scope', 'leave.approve_manager',
    'leave.view_history', 'overtime.view_scope', 'overtime.create_for_report',
    'overtime.update_draft', 'overtime.submit', 'overtime.add_information',
    'overtime.cancel_pending', 'overtime.view_history', 'approval.view_inbox',
    'approval.view_scope', 'approval.view_history', 'dashboard.view_scope',
    'notification.view_self',
  ],
  hr: ['personal.read','employees.manage','attendance.manage','leave.hr-approve','payroll.manage','configuration.manage','reports.hr','ai.review'],
  director: ['personal.read','reports.strategic','escalation.review','ai.review'],
  admin: ['personal.read','accounts.manage','roles.manage','organization.configure','settings.manage','access_context.configure'],
};

export interface OrganizationScope { rootNodeId: string; permittedNodeIds: readonly string[]; }
export function isAuthorized(actor: Actor, permission: Permission, scope?: OrganizationScope, nodeId?: string) {
  const hasPermission = actorPermissions[actor].includes(permission);
  const isInScope = !nodeId || Boolean(scope?.permittedNodeIds.includes(nodeId));
  return hasPermission && isInScope;
}

export const ACTOR_LABELS: Record<Actor,string> = { employee:'Nhân viên',manager:'Quản lý',hr:'Nhân sự',director:'Giám đốc',admin:'Quản trị' };
