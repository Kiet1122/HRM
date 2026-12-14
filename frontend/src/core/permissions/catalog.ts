import { ACTORS, type Actor } from '../access-context/types';

export const PERMISSION_LIFECYCLES = Object.freeze([
  'ACTIVE_MVP',
  'RESERVED_DEFERRED',
  'RESERVED_FUTURE',
  'OBSOLETE_ALIAS',
  'REMOVED_OUT_OF_SCOPE',
  'DEPRECATED',
] as const);

export type PermissionLifecycle = (typeof PERMISSION_LIFECYCLES)[number];

export interface PermissionCatalogEntry {
  readonly id: string;
  readonly lifecycle: PermissionLifecycle;
  readonly compatibleActors: readonly PermissionActor[];
  readonly capabilityReferences: readonly string[];
  readonly requirementReferences: readonly string[];
}

export type PermissionActor = Actor | 'Service';

const permissionIdPattern = /^[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*$/;
const actorSet = new Set<PermissionActor>([...ACTORS, 'Service']);

function activePermission<const TId extends string>(
  id: TId,
  compatibleActors: readonly PermissionActor[],
  capabilityReference: string,
): Readonly<PermissionCatalogEntry & { readonly id: TId; readonly lifecycle: 'ACTIVE_MVP' }> {
  return Object.freeze({
    id,
    lifecycle: 'ACTIVE_MVP',
    compatibleActors: Object.freeze([...compatibleActors]),
    capabilityReferences: Object.freeze([capabilityReference]),
    requirementReferences: Object.freeze(['DEC-PRM-001', capabilityReference]),
  });
}

export const ACTIVE_PERMISSION_CATALOG = Object.freeze([
  activePermission('access_context.view', ['Admin'], 'CAP-REQ-001'),
  activePermission('access_context.configure', ['Admin'], 'CAP-REQ-002'),
  activePermission('access_context.activate', ['Admin'], 'CAP-REQ-002'),
  activePermission('account.view_self', ['Employee', 'Manager', 'HR', 'Director', 'Admin'], 'CAP-REQ-001'),
  activePermission('account.view', ['Admin'], 'CAP-REQ-001'),
  activePermission('account.provision', ['Admin'], 'CAP-REQ-001'),
  activePermission('account.lock', ['Admin'], 'CAP-REQ-001'),
  activePermission('account.unlock', ['Admin'], 'CAP-REQ-001'),
  activePermission('account.reset_password', ['Admin'], 'CAP-REQ-001'),
  activePermission('permission_catalog.view', ['Admin'], 'CAP-REQ-001'),
  activePermission('iam.audit_view', ['Admin'], 'CAP-REQ-010'),
  activePermission('organization.view', ['Manager', 'HR', 'Director', 'Admin'], 'CAP-REQ-001'),
  activePermission('organization.create', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.update', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.assign_manager', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.assign_leader', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.view_history', ['HR', 'Manager'], 'CAP-REQ-002'),
  activePermission('organization.move', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.inactivate', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.reactivate', ['HR'], 'CAP-REQ-002'),
  activePermission('organization.assign_employee', ['HR'], 'CAP-REQ-002'),
  activePermission('employee.view_self', ['Employee', 'Manager', 'HR', 'Director', 'Admin'], 'CAP-REP-001'),
  activePermission('employee.view_scope', ['Manager', 'HR'], 'CAP-REP-001'),
  activePermission('employee.update_fixed_fields', ['HR'], 'CAP-REP-001'),
  activePermission('employee.deactivate', ['HR'], 'CAP-REP-001'),
  activePermission('employee.reactivate', ['HR'], 'CAP-REP-001'),
  activePermission('employee.assign_position', ['HR'], 'CAP-REP-001'),
  activePermission('employee.import', ['HR'], 'CAP-REP-001'),
  activePermission('employee.export', ['HR'], 'CAP-REP-001'),
  activePermission('job_position.view', ['HR', 'Manager'], 'CAP-REP-001'),
  activePermission('job_position.view_history', ['HR'], 'CAP-REP-001'),
  activePermission('job_position.create', ['HR'], 'CAP-REP-001'),
  activePermission('job_position.update', ['HR'], 'CAP-REP-001'),
  activePermission('job_position.deactivate', ['HR'], 'CAP-REP-001'),
  activePermission('job_position.reactivate', ['HR'], 'CAP-REP-001'),
  activePermission('attendance.check', ['Employee'], 'CAP-REQ-005'),
  activePermission('attendance.view_self', ['Employee'], 'CAP-REQ-005'),
  activePermission('attendance.explain', ['Employee'], 'CAP-REQ-005'),
  activePermission('attendance.view_scope', ['Manager', 'HR'], 'CAP-REQ-005'),
  activePermission('attendance.confirm_exception', ['Manager'], 'CAP-REQ-005'),
  activePermission('attendance.adjust', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.period_create', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.close', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.reopen', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.view_history', ['Manager', 'HR'], 'CAP-REQ-005'),
  activePermission('attendance.view_audit', ['HR'], 'CAP-REQ-005'),
  activePermission('shift.view', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-005'),
  activePermission('shift.create', ['HR'], 'CAP-REQ-005'),
  activePermission('shift.update', ['HR'], 'CAP-REQ-005'),
  activePermission('shift.inactivate', ['HR'], 'CAP-REQ-005'),
  activePermission('shift.reactivate', ['HR'], 'CAP-REQ-005'),
  activePermission('shift.view_history', ['HR'], 'CAP-REQ-005'),
  activePermission('shift_schedule.view', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-005'),
  activePermission('shift_schedule.create', ['HR'], 'CAP-REQ-005'),
  activePermission('shift_schedule.update', ['HR'], 'CAP-REQ-005'),
  activePermission('shift_schedule.inactivate', ['HR'], 'CAP-REQ-005'),
  activePermission('shift_schedule.reactivate', ['HR'], 'CAP-REQ-005'),
  activePermission('calendar.view', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-003'),
  activePermission('calendar.view_history', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.create', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.update_draft', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.validate', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.preview_impact', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.publish', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.create_revision', ['HR'], 'CAP-REQ-003'),
  activePermission('calendar.view_audit', ['HR'], 'CAP-REQ-003'),
  activePermission('leave.view_self', ['Employee'], 'CAP-REQ-004'),
  activePermission('leave.submit', ['Employee'], 'CAP-REQ-004'),
  activePermission('leave.edit_returned', ['Employee'], 'CAP-REQ-004'),
  activePermission('leave.cancel_pending', ['Employee'], 'CAP-REQ-004'),
  activePermission('leave.approve_manager', ['Manager'], 'CAP-REQ-004'),
  activePermission('leave.approve_hr', ['HR'], 'CAP-REQ-004'),
  activePermission('leave.manage_balance', ['HR'], 'CAP-REQ-004'),
  activePermission('leave.view_scope', ['Manager', 'HR'], 'CAP-REQ-004'),
  activePermission('leave.view_history', ['Manager', 'HR'], 'CAP-REQ-004'),
  activePermission('overtime.view_self', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-006'),
  activePermission('overtime.view_scope', ['Manager', 'HR'], 'CAP-REQ-006'),
  activePermission('overtime.create_for_report', ['Manager'], 'CAP-REQ-006'),
  activePermission('overtime.update_draft', ['Manager'], 'CAP-REQ-006'),
  activePermission('overtime.submit', ['Manager'], 'CAP-REQ-006'),
  activePermission('overtime.cancel_pending', ['Manager', 'HR'], 'CAP-REQ-006'),
  activePermission('overtime.add_information', ['Employee', 'Manager', 'HR'], 'CAP-REQ-006'),
  activePermission('overtime.view_history', ['Manager', 'HR'], 'CAP-REQ-006'),
  activePermission('notification.view_self', ['Employee', 'Manager', 'HR', 'Director', 'Admin'], 'CAP-REQ-010'),
  activePermission('notification.mark_self', ['Employee', 'Manager', 'HR', 'Director', 'Admin'], 'CAP-REQ-010'),
  activePermission('payslip.view_self', ['Employee'], 'CAP-REQ-009'),
  activePermission('payroll.view_summary', ['HR', 'Director'], 'CAP-REQ-008'),
  activePermission('payroll.open', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.synchronize', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.calculate', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.review', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.finalize', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.reopen', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.export', ['HR'], 'CAP-REQ-008'),
  activePermission('policy.view', ['Employee', 'Manager', 'HR', 'Director', 'Admin'], 'CAP-REQ-007'),
  activePermission('policy.view_history', ['HR', 'Admin'], 'CAP-REQ-007'),
  activePermission('policy.create', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.update_draft', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.create_version', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.submit', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.approve', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.reject', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.publish', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.suspend', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.reactivate', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.cancel', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.simulate', ['HR'], 'CAP-REQ-007'),
  activePermission('formula.view', ['HR'], 'CAP-REP-003'),
  activePermission('formula.view_history', ['HR'], 'CAP-REP-003'),
  activePermission('formula.create', ['HR'], 'CAP-REP-003'),
  activePermission('formula.create_version', ['HR'], 'CAP-REP-003'),
  activePermission('formula.update_draft', ['HR'], 'CAP-REP-003'),
  activePermission('formula.component_create', ['HR'], 'CAP-REP-003'),
  activePermission('formula.validate', ['HR'], 'CAP-REP-003'),
  activePermission('formula.simulate', ['HR'], 'CAP-REP-003'),
  activePermission('formula.approve', ['HR'], 'CAP-REP-003'),
  activePermission('formula.activate', ['HR'], 'CAP-REP-003'),
  activePermission('formula.inactivate', ['HR'], 'CAP-REP-003'),
  activePermission('formula.cancel', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.view', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.view_self', ['Employee'], 'CAP-REP-003'),
  activePermission('compensation.view_history', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.create', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.validate', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.activate', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.cancel', ['HR'], 'CAP-REP-003'),
  activePermission('workflow.view', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.create', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.create_version', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.update_draft', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.validate', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.simulate', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.approve', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.activate', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.inactivate', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.view_instances', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.reconcile', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.view_history', ['HR'], 'CAP-REP-004'),
  activePermission('workflow.view_audit', ['HR'], 'CAP-REP-004'),
  activePermission('approval.view_inbox', ['Manager', 'HR'], 'CAP-REP-004'),
  activePermission('approval.view_scope', ['Manager', 'HR'], 'CAP-REP-004'),
  activePermission('approval.view_history', ['Manager', 'HR'], 'CAP-REP-004'),
  activePermission('approval.view_escalation', ['Director'], 'CAP-REP-004'),
  activePermission('approval.send_reminder', ['Director'], 'CAP-REP-004'),
  activePermission('dashboard.view_self', ['Employee'], 'CAP-REP-002'),
  activePermission('dashboard.view_scope', ['Manager', 'HR'], 'CAP-REP-002'),
  activePermission('dashboard.view_company', ['Director'], 'CAP-REP-002'),
  activePermission('dashboard.view_technical', ['Admin'], 'CAP-REP-002'),
  activePermission('report.audit_view', ['HR'], 'CAP-REP-004'),
  activePermission('service_account.manage', ['Admin'], 'CAP-REQ-001'),
  activePermission('employee.create', ['HR'], 'CAP-REP-001'),
  activePermission('employee.view_history', ['Manager', 'HR'], 'CAP-REP-001'),
  activePermission('employee_face.view_status', ['Employee', 'HR'], 'CAP-REQ-005'),
  activePermission('employee_face.enroll', ['Employee'], 'CAP-REQ-005'),
  activePermission('employee_face.revoke', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.resolve_exception', ['HR'], 'CAP-REQ-005'),
  activePermission('attendance.export', ['HR'], 'CAP-REQ-005'),
  activePermission('leave.create', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-004'),
  activePermission('leave.update_draft', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-REQ-004'),
  activePermission('leave.reverse_approved', ['HR'], 'CAP-REQ-004'),
  activePermission('leave.view_audit', ['HR'], 'CAP-REQ-004'),
  activePermission('overtime.approve_hr', ['HR'], 'CAP-REQ-006'),
  activePermission('overtime.reconcile', ['HR'], 'CAP-REQ-006'),
  activePermission('overtime.adjust_reconciliation', ['HR'], 'CAP-REQ-006'),
  activePermission('overtime.export_payroll', ['HR'], 'CAP-REQ-006'),
  activePermission('overtime.view_audit', ['HR'], 'CAP-REQ-006'),
  activePermission('policy.template_view', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.output_view', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.validate', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.bind_formula', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.configure_sensitive_condition', ['HR'], 'CAP-REQ-007'),
  activePermission('policy.approve_legal_template', ['HR'], 'CAP-REQ-007'),
  activePermission('compensation.update_draft', ['HR'], 'CAP-REP-003'),
  activePermission('compensation.resolve', ['Service'], 'CAP-REP-003'),
  activePermission('formula.evaluate_internal', ['Service'], 'CAP-REP-003'),
  activePermission('payroll.view', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.view_audit', ['HR'], 'CAP-REQ-008'),
  activePermission('payroll.adjust', ['HR'], 'CAP-REQ-008'),
  activePermission('notification.broadcast', ['HR'], 'CAP-REQ-010'),
  activePermission('notification.delivery_view', ['Admin'], 'CAP-REQ-010'),
  activePermission('notification.delivery_retry', ['Admin'], 'CAP-REQ-010'),
  activePermission('report.run', ['HR', 'Director'], 'CAP-REP-004'),
  activePermission('report.employee_view', ['HR'], 'CAP-REP-004'),
  activePermission('report.employee_export', ['HR'], 'CAP-REP-004'),
  activePermission('report.attendance_view', ['Manager', 'HR', 'Director'], 'CAP-REP-004'),
  activePermission('report.attendance_export', ['HR'], 'CAP-REP-004'),
  activePermission('report.leave_view', ['Manager', 'HR', 'Director'], 'CAP-REP-004'),
  activePermission('report.leave_export', ['HR'], 'CAP-REP-004'),
  activePermission('report.overtime_view', ['Manager', 'HR', 'Director'], 'CAP-REP-004'),
  activePermission('report.overtime_export', ['HR'], 'CAP-REP-004'),
  activePermission('report.payroll_summary', ['HR', 'Director'], 'CAP-REP-004'),
  activePermission('report.payroll_detail', ['HR'], 'CAP-REP-004'),
  activePermission('report.payroll_export', ['HR'], 'CAP-REP-004'),
  activePermission('ai.catalog_view', ['Manager', 'HR', 'Director'], 'CAP-AI-001'),
  activePermission('ai.assistant_use', ['Employee', 'Manager', 'HR', 'Director'], 'CAP-AI-001'),
  activePermission('ai.analysis_run', ['HR'], 'CAP-AI-001'),
  activePermission('ai.insight_view_scope', ['Manager', 'HR', 'Director'], 'CAP-AI-001'),
  activePermission('ai.insight_review', ['HR', 'Director'], 'CAP-AI-001'),
  activePermission('ai.model_manage', ['Admin'], 'CAP-AI-001'),
  activePermission('ai.audit_view', ['HR', 'Admin'], 'CAP-AI-001'),
] as const);

export type CanonicalPermissionId = (typeof ACTIVE_PERMISSION_CATALOG)[number]['id'];

export const HISTORICAL_PERMISSION_ALIASES = Object.freeze([
  'personal.read',
  'attendance.self',
  'leave.self',
  'payslip.self',
  'team.read',
  'leave.manager-approve',
  'overtime.manager-review',
  'employees.manage',
  'attendance.manage',
  'leave.hr-approve',
  'payroll.manage',
  'configuration.manage',
  'reports.hr',
  'ai.review',
  'reports.strategic',
  'escalation.review',
  'accounts.manage',
  'roles.manage',
  'organization.configure',
  'settings.manage',
  'employee.manage',
  'organization.manage',
] as const);

export type HistoricalPermissionAlias = (typeof HISTORICAL_PERMISSION_ALIASES)[number];

const activePermissionById = new Map(
  ACTIVE_PERMISSION_CATALOG.map((entry) => [entry.id, entry] as const),
);
const activePermissionIdSet = new Set<string>(
  ACTIVE_PERMISSION_CATALOG.map((entry) => entry.id),
);
const historicalAliasSet = new Set<string>(HISTORICAL_PERMISSION_ALIASES);

export type PermissionIdentifierRejection =
  | 'MALFORMED'
  | 'NON_ACTIVE'
  | 'UNKNOWN';

export type CanonicalPermissionParseResult =
  | { readonly accepted: true; readonly permissionId: CanonicalPermissionId }
  | { readonly accepted: false; readonly reason: PermissionIdentifierRejection };

export function parseCanonicalPermissionId(value: unknown): CanonicalPermissionParseResult {
  if (typeof value !== 'string') {
    return { accepted: false, reason: 'MALFORMED' };
  }

  if (historicalAliasSet.has(value)) {
    return { accepted: false, reason: 'NON_ACTIVE' };
  }

  if (!permissionIdPattern.test(value)) {
    return { accepted: false, reason: 'MALFORMED' };
  }

  if (!activePermissionIdSet.has(value)) {
    return { accepted: false, reason: 'UNKNOWN' };
  }

  return { accepted: true, permissionId: value as CanonicalPermissionId };
}

export type PermissionAssignmentRejection =
  | PermissionIdentifierRejection
  | 'ACTOR_INCOMPATIBLE';

export type PermissionAssignmentResult =
  | { readonly accepted: true; readonly permissionId: CanonicalPermissionId; readonly actor: Actor }
  | { readonly accepted: false; readonly reason: PermissionAssignmentRejection };

export function validatePermissionAssignment(
  permissionId: unknown,
  actor: Actor,
): PermissionAssignmentResult {
  const parsed = parseCanonicalPermissionId(permissionId);
  if (!parsed.accepted) {
    return parsed;
  }

  const entry = activePermissionById.get(parsed.permissionId);
  if (!entry?.compatibleActors.includes(actor)) {
    return { accepted: false, reason: 'ACTOR_INCOMPATIBLE' };
  }

  return { accepted: true, permissionId: parsed.permissionId, actor };
}

export type PermissionCatalogIssue =
  | 'ACTOR_INCOMPATIBLE'
  | 'DUPLICATED'
  | 'MALFORMED'
  | 'NON_ACTIVE'
  | 'UNTRACEABLE';

export interface PermissionCatalogValidationIssue {
  readonly id: string;
  readonly issue: PermissionCatalogIssue;
}

export type PermissionCatalogValidationResult =
  | { readonly valid: true }
  | { readonly valid: false; readonly issues: readonly PermissionCatalogValidationIssue[] };

export function validatePermissionCatalog(
  entries: readonly PermissionCatalogEntry[],
): PermissionCatalogValidationResult {
  const issues: PermissionCatalogValidationIssue[] = [];
  const seen = new Set<string>();

  for (const entry of entries) {
    if (!permissionIdPattern.test(entry.id)) {
      issues.push({ id: entry.id, issue: 'MALFORMED' });
    }
    if (seen.has(entry.id)) {
      issues.push({ id: entry.id, issue: 'DUPLICATED' });
    }
    seen.add(entry.id);
    if (entry.lifecycle !== 'ACTIVE_MVP') {
      issues.push({ id: entry.id, issue: 'NON_ACTIVE' });
    }
    if (
      entry.capabilityReferences.length === 0
      || entry.requirementReferences.length === 0
    ) {
      issues.push({ id: entry.id, issue: 'UNTRACEABLE' });
    }
    if (
      entry.compatibleActors.length === 0
      || entry.compatibleActors.some((actor) => !actorSet.has(actor))
    ) {
      issues.push({ id: entry.id, issue: 'ACTOR_INCOMPATIBLE' });
    }
  }

  return issues.length === 0
    ? { valid: true }
    : { valid: false, issues: Object.freeze(issues) };
}
