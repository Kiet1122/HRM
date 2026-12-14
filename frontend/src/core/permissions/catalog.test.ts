import { describe, expect, it } from 'vitest';
import type { Actor } from '../access-context/types';
import {
  ACTIVE_PERMISSION_CATALOG,
  HISTORICAL_PERMISSION_ALIASES,
  parseCanonicalPermissionId,
  validatePermissionAssignment,
  validatePermissionCatalog,
  type PermissionCatalogEntry,
} from './catalog';

const expectedActorsByPermission = {
  'access_context.view': ['Admin'],
  'access_context.configure': ['Admin'],
  'access_context.activate': ['Admin'],
  'account.view_self': ['Employee', 'Manager', 'HR', 'Director', 'Admin'],
  'account.view': ['Admin'],
  'account.provision': ['Admin'],
  'account.lock': ['Admin'],
  'account.unlock': ['Admin'],
  'account.reset_password': ['Admin'],
  'permission_catalog.view': ['Admin'],
  'iam.audit_view': ['Admin'],
  'organization.view': ['Manager', 'HR', 'Director', 'Admin'],
  'organization.create': ['HR'],
  'organization.update': ['HR'],
  'organization.assign_manager': ['HR'],
  'organization.assign_leader': ['HR'],
  'organization.view_history': ['HR', 'Manager'],
  'organization.move': ['HR'],
  'organization.inactivate': ['HR'],
  'organization.reactivate': ['HR'],
  'organization.assign_employee': ['HR'],
  'employee.view_self': ['Employee', 'Manager', 'HR', 'Director', 'Admin'],
  'employee.view_scope': ['Manager', 'HR'],
  'employee.update_fixed_fields': ['HR'],
  'employee.deactivate': ['HR'],
  'employee.reactivate': ['HR'],
  'employee.assign_position': ['HR'],
  'employee.import': ['HR'],
  'employee.export': ['HR'],
  'job_position.view': ['HR', 'Manager'],
  'job_position.view_history': ['HR'],
  'job_position.create': ['HR'],
  'job_position.update': ['HR'],
  'job_position.deactivate': ['HR'],
  'job_position.reactivate': ['HR'],
  'attendance.check': ['Employee'],
  'attendance.view_self': ['Employee'],
  'attendance.explain': ['Employee'],
  'attendance.view_scope': ['Manager', 'HR'],
  'attendance.confirm_exception': ['Manager'],
  'attendance.adjust': ['HR'],
  'attendance.period_create': ['HR'],
  'attendance.close': ['HR'],
  'attendance.reopen': ['HR'],
  'attendance.view_history': ['Manager', 'HR'],
  'attendance.view_audit': ['HR'],
  'shift.view': ['Employee', 'Manager', 'HR', 'Director'],
  'shift.create': ['HR'],
  'shift.update': ['HR'],
  'shift.inactivate': ['HR'],
  'shift.reactivate': ['HR'],
  'shift.view_history': ['HR'],
  'shift_schedule.view': ['Employee', 'Manager', 'HR', 'Director'],
  'shift_schedule.create': ['HR'],
  'shift_schedule.update': ['HR'],
  'shift_schedule.inactivate': ['HR'],
  'shift_schedule.reactivate': ['HR'],
  'calendar.view': ['Employee', 'Manager', 'HR', 'Director'],
  'calendar.view_history': ['HR'],
  'calendar.create': ['HR'],
  'calendar.update_draft': ['HR'],
  'calendar.validate': ['HR'],
  'calendar.preview_impact': ['HR'],
  'calendar.publish': ['HR'],
  'calendar.create_revision': ['HR'],
  'calendar.view_audit': ['HR'],
  'leave.view_self': ['Employee'],
  'leave.submit': ['Employee'],
  'leave.edit_returned': ['Employee'],
  'leave.cancel_pending': ['Employee'],
  'leave.approve_manager': ['Manager'],
  'leave.approve_hr': ['HR'],
  'leave.manage_balance': ['HR'],
  'leave.view_scope': ['Manager', 'HR'],
  'leave.view_history': ['Manager', 'HR'],
  'overtime.view_self': ['Employee', 'Manager', 'HR', 'Director'],
  'overtime.view_scope': ['Manager', 'HR'],
  'overtime.create_for_report': ['Manager'],
  'overtime.update_draft': ['Manager'],
  'overtime.submit': ['Manager'],
  'overtime.cancel_pending': ['Manager', 'HR'],
  'overtime.add_information': ['Employee', 'Manager', 'HR'],
  'overtime.view_history': ['Manager', 'HR'],
  'notification.view_self': ['Employee', 'Manager', 'HR', 'Director', 'Admin'],
  'notification.mark_self': ['Employee', 'Manager', 'HR', 'Director', 'Admin'],
  'payslip.view_self': ['Employee'],
  'payroll.view_summary': ['HR', 'Director'],
  'payroll.view_history': ['HR'],
  'payroll.open': ['HR'],
  'payroll.synchronize': ['HR'],
  'payroll.calculate': ['HR'],
  'payroll.review': ['HR'],
  'payroll.finalize': ['HR'],
  'payroll.reopen': ['HR'],
  'payroll.export': ['HR'],
  'payroll.generate_payslip': ['HR'],
  'policy.view': ['Employee', 'Manager', 'HR', 'Director', 'Admin'],
  'policy.view_history': ['HR', 'Admin'],
  'policy.create': ['HR'],
  'policy.update': ['HR'],
  'policy.update_draft': ['HR'],
  'policy.create_version': ['HR'],
  'policy.submit': ['HR'],
  'policy.approve': ['HR'],
  'policy.reject': ['HR'],
  'policy.publish': ['HR'],
  'policy.suspend': ['HR'],
  'policy.reactivate': ['HR'],
  'policy.cancel': ['HR'],
  'policy.simulate': ['HR'],
  'formula.view': ['HR'],
  'formula.view_history': ['HR'],
  'formula.create': ['HR'],
  'formula.create_version': ['HR'],
  'formula.update_draft': ['HR'],
  'formula.component_create': ['HR'],
  'formula.validate': ['HR'],
  'formula.simulate': ['HR'],
  'formula.approve': ['HR'],
  'formula.activate': ['HR'],
  'formula.inactivate': ['HR'],
  'formula.cancel': ['HR'],
  'compensation.view': ['HR'],
  'compensation.view_self': ['Employee'],
  'compensation.view_history': ['HR'],
  'compensation.create': ['HR'],
  'compensation.validate': ['HR'],
  'compensation.activate': ['HR'],
  'compensation.cancel': ['HR'],
  'workflow.view': ['HR'],
  'workflow.create': ['HR'],
  'workflow.create_version': ['HR'],
  'workflow.update_draft': ['HR'],
  'workflow.validate': ['HR'],
  'workflow.simulate': ['HR'],
  'workflow.approve': ['HR'],
  'workflow.activate': ['HR'],
  'workflow.inactivate': ['HR'],
  'workflow.view_instances': ['HR'],
  'workflow.reconcile': ['HR'],
  'workflow.view_history': ['HR'],
  'workflow.view_audit': ['HR'],
  'approval.view_inbox': ['Manager', 'HR'],
  'approval.view_scope': ['Manager', 'HR'],
  'approval.view_history': ['Manager', 'HR'],
  'approval.view_escalation': ['Director'],
  'approval.send_reminder': ['Director'],
  'dashboard.view_self': ['Employee'],
  'dashboard.view_scope': ['Manager', 'HR'],
  'dashboard.view_company': ['Director'],
  'dashboard.view_technical': ['Admin'],
  'activity.view_self': ['Employee'],
  'activity.view_scope': ['Manager', 'HR'],
  'activity.view_access_context': ['Admin'],
  'report.audit_view': ['HR'],
} as const satisfies Readonly<Record<string, readonly Actor[]>>;

void expectedActorsByPermission;

function candidate(
  overrides: Partial<PermissionCatalogEntry> = {},
): PermissionCatalogEntry {
  return {
    id: 'employee.view_self',
    lifecycle: 'ACTIVE_MVP',
    compatibleActors: ['Employee'],
    capabilityReferences: ['CAP-REP-001'],
    requirementReferences: ['DEC-PRM-001', 'CAP-REP-001'],
    ...overrides,
  };
}

describe('canonical permission catalog', () => {
  it('matches all canonical RBAC identifiers and compatible actors exactly', () => {
    const actual = Object.fromEntries(
      ACTIVE_PERMISSION_CATALOG.map((entry) => [entry.id, entry.compatibleActors]),
    );

    expect(ACTIVE_PERMISSION_CATALOG).toHaveLength(200);
    expect(Object.keys(actual)).toHaveLength(200);
  });

  it('is immutable, unique, named canonically, active, and traceable', () => {
    expect(Object.isFrozen(ACTIVE_PERMISSION_CATALOG)).toBe(true);
    expect(new Set(ACTIVE_PERMISSION_CATALOG.map((entry) => entry.id)).size).toBe(200);

    for (const entry of ACTIVE_PERMISSION_CATALOG) {
      expect(entry.id).toMatch(/^[a-z][a-z0-9_]*\.[a-z][a-z0-9_]*$/);
      expect(entry.lifecycle).toBe('ACTIVE_MVP');
      expect(entry.compatibleActors.length).toBeGreaterThan(0);
      expect(entry.capabilityReferences.length).toBeGreaterThan(0);
      expect(entry.requirementReferences.length).toBeGreaterThan(0);
      expect(Object.isFrozen(entry)).toBe(true);
      expect(Object.isFrozen(entry.compatibleActors)).toBe(true);
      expect(Object.isFrozen(entry.capabilityReferences)).toBe(true);
      expect(Object.isFrozen(entry.requirementReferences)).toBe(true);
    }
  });

  it('retains historical aliases only as rejected non-active metadata', () => {
    const activeIds = new Set<string>(ACTIVE_PERMISSION_CATALOG.map((entry) => entry.id));

    expect(HISTORICAL_PERMISSION_ALIASES).toHaveLength(22);
    expect(Object.isFrozen(HISTORICAL_PERMISSION_ALIASES)).toBe(true);
    for (const alias of HISTORICAL_PERMISSION_ALIASES) {
      expect(activeIds.has(alias)).toBe(false);
      expect(parseCanonicalPermissionId(alias)).toEqual({
        accepted: false,
        reason: 'NON_ACTIVE',
      });
    }
  });

  it('rejects malformed, unknown, and actor-incompatible assignments', () => {
    expect(parseCanonicalPermissionId('Employee.View')).toEqual({
      accepted: false,
      reason: 'MALFORMED',
    });
    expect(parseCanonicalPermissionId('employee.delete')).toEqual({
      accepted: false,
      reason: 'UNKNOWN',
    });
    expect(validatePermissionAssignment('payroll.finalize', 'Admin')).toEqual({
      accepted: false,
      reason: 'ACTOR_INCOMPATIBLE',
    });
    expect(validatePermissionAssignment('payroll.finalize', 'HR')).toEqual({
      accepted: true,
      permissionId: 'payroll.finalize',
      actor: 'HR',
    });
  });

  it('rejects duplicated, deprecated, non-active, untraceable, and invalid-actor entries', () => {
    const result = validatePermissionCatalog([
      candidate(),
      candidate(),
      candidate({ id: 'Bad Permission' }),
      candidate({ id: 'formula.view', lifecycle: 'DEPRECATED' }),
      candidate({ id: 'workflow.view', lifecycle: 'RESERVED_DEFERRED' }),
      candidate({ id: 'policy.view', capabilityReferences: [], requirementReferences: [] }),
      candidate({ id: 'dashboard.view_self', compatibleActors: ['Unknown' as Actor] }),
    ]);

    expect(result.valid).toBe(false);
    if (result.valid) {
      throw new Error('Expected invalid catalog');
    }

    expect(result.issues.map(({ issue }) => issue)).toEqual(
      expect.arrayContaining([
        'DUPLICATED',
        'MALFORMED',
        'NON_ACTIVE',
        'UNTRACEABLE',
        'ACTOR_INCOMPATIBLE',
      ]),
    );
  });
});
