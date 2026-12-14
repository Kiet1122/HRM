import type {
  AttendanceRecord,
  AttendanceAdjustment,
  AttendancePunch,
  AttendanceException,
  AttendancePeriod,
  AttendancePeriodCreationResult,
  AttendancePeriodReadiness,
  AttendanceAuditEntry,
  AttendanceVerificationEvidence,
  StrategicAttendanceSummary,
  AttendanceVerificationSession,
  AttendanceVerificationContext,
  OfficeQrChallenge,
  CommittedAttendance,
  CommittedVerifiedAttendance,
  CommittedAttendanceException,
  CommittedAttendancePeriod,
  CommittedLeave,
  LeaveRequest,
  EmployeeDirectoryItem,
  EmployeeProfile,
  EmployeePositionAssignment,
  EmployeeOrganizationAssignment,
  EmployeeManagerAssignment,
  OrganizationLeaderAssignment,
  LeaveBalance,
  PageResult,
  Payslip,
  PersonalNotification,
  OrganizationNode,
  PolicySummary,
  PolicyTemplate,
  PolicySimulationResult,
  SystemSettingsSnapshot,
} from './contracts';
import { apiDownload, apiDownloadRequest, apiRequest, apiUpload } from './http-client';

export interface CalendarVersionSummary {
  id: string;
  calendarId: string;
  year: number;
  versionNumber: number;
  status: 'Draft' | 'Validated' | 'Published' | 'Superseded' | 'Archived';
  name: string;
  previousVersionId: string | null;
  checksum: string | null;
  version: number;
}

export interface AdminAccount {
  id: string;
  employeeId: string;
  employeeNumber: string;
  employeeName: string;
  userName: string;
  isActive: boolean;
  isLocked: boolean;
  mustChangePassword: boolean;
  version: number;
  lastLoginAtUtc: string | null;
}

export interface AccessContextCatalog {
  profiles: Array<{ id: string; code: string; profileVersion: number; actor: string; permissions: string[] }>;
  scopes: Array<{ id: string; code: string; revision: number; nodes: Array<{ nodeId: string; code: string; name: string }> }>;
}

export interface CalendarDayInput {
  dayType: 'WorkingDay' | 'WeeklyRestDay' | 'PublicHoliday' | 'CompanyHoliday' | 'MakeupWorkingDay';
  name: string;
  isPaidDayOff: boolean;
  makeupForDate: string | null;
  description: string | null;
}

export interface CalendarDay extends CalendarDayInput {
  id: string;
  date: string;
  source: string;
  version: number;
}

export interface CalendarVersionDetail extends CalendarVersionSummary {
  defaultWorkingWeekJson: string;
  days: CalendarDay[];
}

export interface CalendarShiftVersion {
  id: string;
  versionNumber: number;
  startLocalTime: string;
  endLocalTime: string;
  endDayOffset: number;
  effectiveFrom: string;
  effectiveTo: string | null;
  status: string;
}

export interface CalendarShift {
  id: string;
  code: string;
  name: string;
  status: string;
  versions: CalendarShiftVersion[];
}

export interface CalendarShiftScheduleDay {
  dayOfWeek: number;
  dayType: 'WorkDay' | 'DayOff';
  shiftVersionId: string | null;
}

export interface CalendarShiftSchedule {
  id: string;
  organizationNodeId: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  status: string;
  version: number;
  days: CalendarShiftScheduleDay[];
}

export interface FormulaComponent { id: string; code: string; name: string; category: string; outputUnit: string; displayOrder: number; status: string; version: number; }
export interface FormulaVersion { id: string; versionNumber: number; status: string; templateCode: string; effectiveFrom: string; effectiveTo: string | null; outputUnit: string; negativePolicy: string; operationBudget: number; policyVersionId: string | null; policyLinkStatus: 'Linked' | 'Missing'; policy: { id: string; code: string; name: string; policyType: string; versionNumber: number; status: string; effectiveFrom: string; effectiveTo: string | null } | null; version: number; bindings: Array<{ code: string; unit: string; sourceType: string; isRequired: boolean }>; }
export interface FormulaDefinition { id: string; code: string; name: string; component: FormulaComponent; ruleKey: string; version: number; versions: FormulaVersion[]; }
export interface FormulaReadiness { formulaId: string; formulaVersionId: string; status: string; canActivate: boolean; checks: Array<{ code: string; passed: boolean; message: string }>; }
export interface TotalPayrollFormula { code: string; name: string; expression: string; engine: string; readOnly: boolean; activePolicyCount: number; blockedPolicyCount?: number; policies: Array<{ policyVersionId: string; policyCode: string; policyName: string; outputCode: string; displayName: string; category: string; mode: string; baseVariableCode: string; branchCount: number; effectiveFrom: string; effectiveTo: string | null }>; policyErrors?: Array<{ policyVersionId: string; policyCode: string; message: string }>; }
export interface PayrollEffectInput { schemaVersion: 1; outputCode: string; displayName: string; category: 'Earning' | 'Deduction' | 'EmployerCost' | 'Information'; mode: 'Money' | 'Percent' | 'Factor'; baseVariableCode: 'BASE_SALARY' | 'PAYABLE_DAYS'; defaultValue: number; branches: Array<{ code: string; label: string; value: number; conditions: Array<{ field: 'OrganizationNodeId' | 'Ethnicity'; operator: 'Equals'; value: string }> }>; }
export interface FormulaDraftInput { policyVersionId: string | null; templateCode: string; constantValue: number; primaryVariableCode: string | null; secondaryVariableCode: string | null; effectiveFrom: string; effectiveTo: string | null; negativePolicy: string; operationBudget: number; changeReason: string; bindings: Array<{ variableCode: string; isRequired: boolean; defaultValueJson: string | null }>; }
export interface CompensationItem { id: string; componentCode: string; displayName: string; valueType: string; value: number; unit: string; }
export interface CompensationVersion { id: string; versionNumber: number; status: string; effectiveFrom: string; effectiveTo: string | null; baseSalaryAmount: number; currencyCode: string; payFrequency: string; employmentFraction: number; checksum: string | null; version: number; items: CompensationItem[]; }
export interface CompensationProfile { employeeId: string; profileId: string; version: number; versions: CompensationVersion[]; }
export interface PayrollPeriodSummary { id: string; year: number; month: number; revision: number; periodStart: string; periodEnd: string; status: string; attendancePeriodId: string; previousPeriodId: string | null; finalizedAtUtc: string | null; version: number; }
export interface PayrollPeriodDetail { period: PayrollPeriodSummary; employees: number; calculations: number; hardBlockers: number; warnings: number; manifests: Array<{ id: string; sourceType: string; sourceReference: string; checksum: string; capturedAtUtc: string }>; }
  export interface PayrollEmployeeRow { id: string; employeeId: string; employeeNumber: string; employeeName: string; organizationNodeId: string; standardDays: number; payableDays: number; baseSalary: number; overtimeMinutes?: number; grossAmount: number | null; deductions: number | null; netAmount: number | null; }
export interface PayrollEmployeeDetail {
  snapshot: PayrollEmployeeRow & { compensationProfileVersionId: string; employmentFraction: number; ethnicity?: string | null };
  calculation: null | { id: string; grossAmount: number; deductions: number; netAmount: number; calculatedAtUtc: string };
  lineItems: Array<{
    id: string;
    componentCode: string;
    displayName: string;
    category: string;
    amount: number;
    displayOrder: number;
    formulaVersionId?: string | null;
    appliedPolicyVersionId?: string | null;
    policyBranchCode?: string | null;
    evaluationTraceJson?: string | null;
    policy?: { id: string; code: string; name: string; versionNumber: number; status: string } | null;
  }>;
  issues: Array<{ id: string; code: string; message: string; severity: string; isResolved: boolean }>;
}
export interface WorkflowStep { id: string; stepCode: string; sequence: number; actorResolverType: string; allowedActions: string; slaMinutes: number; escalationTarget: string; }
export interface WorkflowVersion { id: string; versionNumber: number; status: string; routeTemplateCode: string; effectiveFrom: string; effectiveTo: string | null; managerSlaMinutes: number; hrSlaMinutes: number; reminderBeforeMinutes: number; allowRequestInformation: boolean; checksum: string | null; version: number; steps: WorkflowStep[]; }
export interface WorkflowDefinition { id: string; code: string; name: string; sourceType: string; description: string; scopeType: string; currentVersionId: string | null; version: number; versions: WorkflowVersion[]; }
export interface WorkflowInstance { id: string; sourceType: string; sourceId: string; workflowVersionId: string; currentStepCode: string; runtimeStatus: string; sourceVersionAtStart: number; sourceVersionLastSync: number; startedAtUtc: string; completedAtUtc: string | null; version: number; }
export interface ApprovalTask { id: string; sourceType: string; sourceId: string; sourceVersion: number; stage: string; taskStatus: string; requesterEmployeeId: string; assigneeEmployeeId: string | null; requiredPermission: string; openedAtUtc: string; dueAtUtc: string; isOverdue: boolean; version: number; }
export interface ApprovalEscalation { id: string; sourceType: string; stage: string; taskStatus: string; openedAtUtc: string; dueAtUtc: string; version: number; overdueMinutes: number; }
export interface DashboardMetric { metricCode:string; definitionVersion:number; name:string; value:number|null; unit:string; asOf:string; freshness:string; suppressionReason:string|null; source:string; }
export interface DashboardResult { scope:string; asOf:string; freshness:string; metrics:DashboardMetric[]; }
export interface ReportDefinitionSummary { id:string; code:string; definitionVersion:number; name:string; sourceOwner:string; columnsJson:string; filtersJson:string; requiredPermission:string; sensitivity:string; exportLimit:number; }
export interface ReportRunResult { id:string; reportCode:string; definitionVersion:number; name:string; scope:string; filtersJson:string; status:string; rowCount:number; rows:Array<Record<string,unknown>>; sourceAsOf:string; version:number; }
export interface AiInsight { id:string; runId:string; employeeId:string|null; category:string; summary:string; evidenceJson:string; score:number; confidence:number; limitations:string; asOf:string; reviewStatus:string; version:number; }
export interface AiAnalysisRun { id:string; status:string; scope:string; from:string; to:string; inputSnapshotHash:string; sourceWatermarksJson:string; modelCode:string; modelVersion:number; featureSchemaVersion:string; threshold:number; contamination:number; startedAtUtc:string; completedAtUtc:string; insights:AiInsight[]; }
export interface HrActivityEntry {
  id: string;
  operationId: string;
  correlationId: string;
  actorContextRevision: number;
  actor: string;
  capabilityId: string;
  aggregateType: string;
  aggregateId: string;
  transition: string;
  safeReason: string | null;
  occurredAtUtc: string;
  module: string;
}
export interface HrActivityResult {
  items: HrActivityEntry[];
  page: number;
  pageSize: number;
  totalCount: number;
  from: string;
  to: string;
  hasMore: boolean;
}
export interface IamAuditEntry {
  id: string; operationId: string; correlationId: string; actorContextRevision: number;
  actor: string; capabilityId: string; aggregateType: string; aggregateId: string;
  targetIdentityId: string | null; transition: string; safeReason: string | null;
  beforeSnapshot: string | null; afterSnapshot: string | null; occurredAtUtc: string;
}
export interface IamAuditResult {
  items: IamAuditEntry[]; page: number; pageSize: number; totalCount: number;
  from: string; to: string; hasMore: boolean;
}

export const hrmApi = {
  hrActivity: (params: { from: string; to: string; module?: string; actor?: string; search?: string; page?: number; pageSize?: number }) => {
    const query = new URLSearchParams({ from: params.from, to: params.to, page: String(params.page ?? 1), pageSize: String(params.pageSize ?? 25) });
    if (params.module) query.set('module', params.module);
    if (params.actor) query.set('actor', params.actor);
    if (params.search?.trim()) query.set('search', params.search.trim());
    return apiRequest<HrActivityResult>(`/activity?${query.toString()}`);
  },
  createFaceResetRequest: (input: { employeeName: string; note: string }) => apiRequest<{ id: string; status: string }>('/approvals', {
    method: 'POST',
    body: {
      category: 'EmployeeUpdate',
      employeeName: input.employeeName,
      title: 'Yêu cầu đồng bộ / đăng ký lại khuôn mặt',
      data: { requestType: 'FaceEnrollmentReset', note: input.note },
    },
  }),
  employeeImportTemplate: () => apiDownload('/employees/import-template'),
  exportEmployees: (search = '', status = 'all') => apiDownload(`/employees/export?search=${encodeURIComponent(search)}&status=${encodeURIComponent(status)}`),
  importEmployees: (file: File) => apiUpload<{
    committed: boolean;
    fileName: string;
    templateVersion: string;
    totalRows: number;
    validRows: number;
    issues: Array<{ row: number; field: string; message: string }>;
    employeeIds: string[];
  }>('/employees/import', file),
  calendarVersions: (year: number) => apiRequest<{ items: CalendarVersionSummary[] }>(`/calendars/years/${year}`),
  calendarVersion: (id: string) => apiRequest<CalendarVersionDetail>(`/calendar-versions/${encodeURIComponent(id)}`),
  createCalendarVersion: (year: number, input: { name: string; reason: string }) => apiRequest<CalendarVersionSummary>(`/calendars/years/${year}/versions`, { method: 'POST', body: { year, ...input } }),
  validateCalendarVersion: (id: string, version: number, reason: string) => apiRequest<CalendarVersionSummary>(`/calendar-versions/${encodeURIComponent(id)}/validate`, { method: 'POST', version, body: { reason } }),
  publishCalendarVersion: (id: string, version: number, reason: string) => apiRequest<CalendarVersionSummary>(`/calendar-versions/${encodeURIComponent(id)}/publish`, { method: 'POST', version, body: { reason } }),
  createCalendarRevision: (id: string, version: number, reason: string) => apiRequest<CalendarVersionSummary>(`/calendar-versions/${encodeURIComponent(id)}/revisions`, { method: 'POST', version, body: { reason } }),
  saveCalendarDay: (id: string, date: string, version: number, input: CalendarDayInput) => apiRequest<CalendarVersionSummary>(`/calendar-versions/${encodeURIComponent(id)}/days/${date}`, { method: 'PUT', version, body: input }),
  removeCalendarDay: (id: string, date: string, version: number, reason: string) => apiRequest<CalendarVersionSummary>(`/calendar-versions/${encodeURIComponent(id)}/days/${date}/remove`, { method: 'POST', version, body: { reason } }),
  calendarHistory: (id: string) => apiRequest<{ items: Array<Record<string, unknown>> }>(`/calendar-versions/${encodeURIComponent(id)}/history`),
  calendarAudit: () => apiRequest<{ items: Array<Record<string, unknown>> }>('/calendar/audit'),
  resolveCalendarDay: (date: string, versionId?: string) => apiRequest<{ date: string; dayType: string; isPaidDayOff: boolean; source: string }>(`/calendar/resolve?${new URLSearchParams({ date, ...(versionId ? { versionId } : {}) }).toString()}`),
  calendarShifts: () => apiRequest<{ items: CalendarShift[] }>('/shifts'),
  calendarShiftSchedules: () => apiRequest<{ items: CalendarShiftSchedule[] }>('/shift-schedules'),
  resolveEmployeeShiftSchedule: (employeeId: string, businessDate: string) =>
    apiRequest<CalendarShiftSchedule>(`/shift-schedules/resolve?${new URLSearchParams({ employeeId, businessDate }).toString()}`),
  formulaVariables: () => apiRequest<{ items: Array<{ code: string; unit: string; sourceType: string; dataType: string }> }>('/formula-variable-catalog'),
  activePolicies: () => apiRequest<{ items: PolicySummary[] }>('/policies?status=Active'),
  formulaComponents: () => apiRequest<{ items: FormulaComponent[] }>('/payroll-components'),
  formulas: () => apiRequest<{ items: FormulaDefinition[] }>('/formulas'),
  totalFormula: () => apiRequest<TotalPayrollFormula>('/formulas/total'),
  formula: (id: string) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}`),
  formulaVersion: (id: string, versionId: string) => apiRequest<{ formula: { id: string; code: string; name: string; ruleKey: string; version: number }; version: Record<string, unknown>; bindings: Array<Record<string, unknown>>; policy: Record<string, unknown> | null }>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}`),
  formulaReadiness: (id: string, versionId: string) => apiRequest<FormulaReadiness>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/readiness`),
  formulaHistory: (id: string) => apiRequest<{ items: Array<Record<string, unknown>> }>(`/formulas/${encodeURIComponent(id)}/history`),
  createFormulaComponent: (input: { code: string; name: string; category: string; outputUnit: string; displayOrder: number }) => apiRequest<FormulaComponent>('/payroll-components', { method: 'POST', body: input }),
  createFormula: (input: FormulaDraftInput & { code: string; name: string; componentCode: string; ruleKey: string }) => apiRequest<FormulaDefinition>('/formulas', { method: 'POST', body: input }),
  createFormulaVersion: (id: string, version: number, input: FormulaDraftInput) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions`, { method: 'POST', version, body: input }),
  validateFormula: (id: string, versionId: string, version: number) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/validate`, { method: 'POST', version, body: {} }),
  approveFormula: (id: string, versionId: string, version: number, reason: string) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/approve`, { method: 'POST', version, body: { reason } }),
  activateFormula: (id: string, versionId: string, version: number, reason: string) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/activate`, { method: 'POST', version, body: { reason } }),
  inactivateFormula: (id: string, versionId: string, version: number, reason: string) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/inactivate`, { method: 'POST', version, body: { reason } }),
  cancelFormula: (id: string, versionId: string, version: number, reason: string) => apiRequest<FormulaDefinition>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/cancel`, { method: 'POST', version, body: { reason } }),
  simulateFormula: (id: string, versionId: string, inputs: Record<string, number>) => apiRequest<{ value: number; unit: string; trace: string[] }>(`/formulas/${encodeURIComponent(id)}/versions/${encodeURIComponent(versionId)}/simulate`, { method: 'POST', body: { inputs } }),
  compensationProfiles: () => apiRequest<{ items: Array<{ employeeId: string; version: number; versionCount: number }> }>('/compensation/profiles'),
  compensationProfile: (employeeId: string) => apiRequest<CompensationProfile>(`/compensation/profiles/${encodeURIComponent(employeeId)}`),
  compensationHistory: (employeeId: string) => apiRequest<{ items: Array<Record<string, unknown>> }>(`/compensation/profiles/${encodeURIComponent(employeeId)}/history`),
  createCompensationVersion: (employeeId: string, input: { effectiveFrom: string; effectiveTo: string | null; baseSalaryAmount: number; employmentFraction: number; changeReason: string; recurringItems: Array<{ componentCode: string; displayName: string; valueType: string; value: number; unit: string }> }) => apiRequest<CompensationProfile>(`/compensation/profiles/${encodeURIComponent(employeeId)}/versions`, { method: 'POST', body: input }),
  validateCompensation: (employeeId: string, versionId: string, version: number) => apiRequest<CompensationProfile>(`/compensation/profiles/${encodeURIComponent(employeeId)}/versions/${encodeURIComponent(versionId)}/validate`, { method: 'POST', version, body: {} }),
  activateCompensation: (employeeId: string, versionId: string, version: number, reason: string) => apiRequest<CompensationProfile>(`/compensation/profiles/${encodeURIComponent(employeeId)}/versions/${encodeURIComponent(versionId)}/activate`, { method: 'POST', version, body: { reason } }),
  cancelCompensation: (employeeId: string, versionId: string, version: number, reason: string) => apiRequest<CompensationProfile>(`/compensation/profiles/${encodeURIComponent(employeeId)}/versions/${encodeURIComponent(versionId)}/cancel`, { method: 'POST', version, body: { reason } }),
  payrollPeriods: () => apiRequest<{ items: PayrollPeriodSummary[] }>('/payroll/periods'),
  payrollPeriod: (id: string) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}`),
  payrollEmployees: (id: string) => apiRequest<{ items: PayrollEmployeeRow[] }>(`/payroll/periods/${encodeURIComponent(id)}/employees`),
  payrollEmployee: (id: string, employeeId: string) => apiRequest<PayrollEmployeeDetail>(`/payroll/periods/${encodeURIComponent(id)}/employees/${encodeURIComponent(employeeId)}`),
  payrollEmployeeExport: (id: string, employeeId: string, format: 'XLSX' | 'PDF') => apiDownloadRequest(`/payroll/periods/${encodeURIComponent(id)}/employees/${encodeURIComponent(employeeId)}/export`, { method: 'POST', body: { format } }),
  payrollIssues: (id: string) => apiRequest<{ items: Array<{ id: string; employeeId: string | null; code: string; message: string; severity: string; isResolved: boolean }> }>(`/payroll/periods/${encodeURIComponent(id)}/issues`),
  payrollHistory: (id: string) => apiRequest<{ items: Array<Record<string, unknown>> }>(`/payroll/periods/${encodeURIComponent(id)}/history`),
  payrollExport: (id: string, format: 'XLSX' | 'PDF') => apiDownloadRequest(`/payroll/periods/${encodeURIComponent(id)}/export`, { method: 'POST', body: { format } }),
  openPayrollPeriod: (year: number, month: number) => apiRequest<PayrollPeriodDetail>('/payroll/periods', { method: 'POST', body: { year, month } }),
  synchronizePayroll: (id: string, version: number) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}/synchronize`, { method: 'POST', version }),
  calculatePayroll: (id: string, version: number) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}/calculate`, { method: 'POST', version }),
  startPayrollReview: (id: string, version: number) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}/start-review`, { method: 'POST', version }),
  finalizePayroll: (id: string, version: number, reason: string) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}/finalize`, { method: 'POST', version, body: { reason } }),
  reopenPayroll: (id: string, version: number, reason: string) => apiRequest<PayrollPeriodDetail>(`/payroll/periods/${encodeURIComponent(id)}/reopen`, { method: 'POST', version, body: { reason } }),
  workflows: () => apiRequest<{ items: WorkflowDefinition[] }>('/workflow-definitions'),
  workflow: (id: string) => apiRequest<WorkflowDefinition>(`/workflow-definitions/${encodeURIComponent(id)}`),
  createWorkflow: (input: { code: string; name: string; sourceType: string; description: string; routeTemplateCode: string; effectiveFrom: string; effectiveTo: string | null; managerSlaMinutes: number; hrSlaMinutes: number; reminderBeforeMinutes: number; allowRequestInformation: boolean; changeReason: string }) => apiRequest<WorkflowDefinition>('/workflow-definitions', { method: 'POST', body: input }),
  validateWorkflow: (id: string, version: number) => apiRequest<WorkflowDefinition>(`/workflow-versions/${encodeURIComponent(id)}/validate`, { method: 'POST', version }),
  approveWorkflow: (id: string, version: number, reason: string) => apiRequest<WorkflowDefinition>(`/workflow-versions/${encodeURIComponent(id)}/approve`, { method: 'POST', version, body: { reason } }),
  activateWorkflow: (id: string, version: number, reason: string) => apiRequest<WorkflowDefinition>(`/workflow-versions/${encodeURIComponent(id)}/activate`, { method: 'POST', version, body: { reason } }),
  inactivateWorkflow: (id: string, version: number, reason: string) => apiRequest<WorkflowDefinition>(`/workflow-versions/${encodeURIComponent(id)}/inactivate`, { method: 'POST', version, body: { reason } }),
  simulateWorkflow: (id: string, requesterEmployeeId: string, businessDate: string) => apiRequest<{ definitionId: string; versionId: string; sourceType: string; routeTemplateCode: string; lifecycleStatus: string; steps: WorkflowStep[]; warnings: string[]; readOnly: boolean }>(`/workflow-versions/${encodeURIComponent(id)}/simulate`, { method: 'POST', body: { requesterEmployeeId, businessDate } }),
  workflowInstances: () => apiRequest<{ items: WorkflowInstance[] }>('/workflow-instances'),
  workflowInstance: (id: string) => apiRequest<{ instance: WorkflowInstance; tasks: ApprovalTask[]; transitions: Array<Record<string, unknown>>; blockers: Array<Record<string, unknown>> }>(`/workflow-instances/${encodeURIComponent(id)}`),
  approvalInbox: () => apiRequest<{ items: ApprovalTask[] }>('/approval-tasks/inbox'),
  approvalTask: (id: string) => apiRequest<{ task: ApprovalTask; history: Array<Record<string, unknown>>; sourceLink: string }>(`/approval-tasks/${encodeURIComponent(id)}`),
  approvalEscalations: () => apiRequest<{ items: ApprovalEscalation[]; total: number; asOf: string }>('/approval-escalations'),
  sendApprovalReminder: (id: string, version: number) => apiRequest<{ id: string; status: string; replayed: boolean }>(`/approval-tasks/${encodeURIComponent(id)}/reminders`, { method: 'POST', version, body: { taskId: id } }),
  reconcileApprovalTasks: () => apiRequest<{ created: number; updated: number; closed: number; total: number }>('/approval-tasks/reconcile', { method: 'POST' }),
  policies: (type?: string, status?: string, search?: string) => apiRequest<{items:PolicySummary[];hasMore:boolean}>(`/policies?${new URLSearchParams({ ...(type ? { type } : {}), ...(status ? { status } : {}), ...(search ? { search } : {}) }).toString()}`),
  policy: (id: string) => apiRequest<PolicySummary>(`/policies/${encodeURIComponent(id)}`),
  policyTemplates: () => apiRequest<{items: PolicyTemplate[]}>('/policy-templates'),
  policyHistory: (id: string) => apiRequest<{items: Array<Record<string, unknown>>}>(`/policies/${encodeURIComponent(id)}/history`),
  createPolicy: (input: { code: string; name: string; policyType: string; templateCode: string; effectiveFrom: string; effectiveTo: string | null; legalBasis: string | null; changeReason: string; parameters: Array<{ code: string; valueJson: string }>; payrollEffect?: PayrollEffectInput | null }) => apiRequest<{policy: PolicySummary; receipt: unknown}>('/policies', { method: 'POST', body: input }),
  updatePolicyDraft: (id: string, version: number, input: { name: string; templateCode: string; effectiveFrom: string; effectiveTo: string | null; legalBasis: string | null; changeReason: string; parameters: Array<{ code: string; valueJson: string }>; payrollEffect?: PayrollEffectInput | null }) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(id)}/draft`, { method: 'PATCH', version, body: input }),
  createPolicyVersion: (id: string, version: number, input: { templateCode: string; effectiveFrom: string; effectiveTo: string | null; legalBasis: string | null; changeReason: string; parameters: Array<{ code: string; valueJson: string }>; payrollEffect?: PayrollEffectInput | null }) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(id)}/versions`, { method: 'POST', version, body: input }),
  submitPolicy: (versionId: string, version: number, reason?: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/submit`, { method: 'POST', version, body: { reason: reason ?? null } }),
  approvePolicy: (versionId: string, version: number, reason?: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/approve`, { method: 'POST', version, body: { reason: reason ?? null } }),
  rejectPolicy: (versionId: string, version: number, reason: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/reject`, { method: 'POST', version, body: { reason } }),
  publishPolicy: (versionId: string, version: number, reason?: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/publish`, { method: 'POST', version, body: { reason: reason ?? null } }),
  suspendPolicy: (versionId: string, version: number, reason: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/suspend`, { method: 'POST', version, body: { reason } }),
  reactivatePolicy: (versionId: string, version: number, reason?: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/reactivate`, { method: 'POST', version, body: { reason: reason ?? null } }),
  cancelPolicy: (versionId: string, version: number, reason: string) => apiRequest<{policy: PolicySummary; receipt: unknown}>(`/policies/${encodeURIComponent(versionId)}/cancel`, { method: 'POST', version, body: { reason } }),
  simulatePolicy: (id: string, input: { policyVersionId?: string | null; businessDate: string; hours?: number | null; quantity?: number | null; lateMinutes?: number | null; earlyMinutes?: number | null; dayType?: string | null }) => apiRequest<PolicySimulationResult>(`/policies/${encodeURIComponent(id)}/simulate`, { method: 'POST', body: input }),
  jobPositions: () => apiRequest<{items:Array<{id:string;code:string;name:string;description:string|null;isActive:boolean;version:number;employeeCount:number}>;hasMore:boolean}>('/job-positions'),
  jobPositionHistory: (id:string) => apiRequest<{items:Array<Record<string, unknown>>;versions:Array<Record<string, unknown>>}>(`/job-positions/${encodeURIComponent(id)}/history`),
  createJobPosition: (input:{code:string;name:string;description:string|null}) => apiRequest('/job-positions',{method:'POST',body:input}),
  updateJobPosition: (id:string,version:number,input:{name:string;description:string|null}) => apiRequest(`/job-positions/${id}`,{method:'PATCH',version,body:input}),
  inactivateJobPosition: (id:string,version:number,reason:string) => apiRequest(`/job-positions/${id}/inactivate`,{method:'POST',version,body:{reason}}),
  reactivateJobPosition: (id:string,version:number,reason:string) => apiRequest(`/job-positions/${id}/reactivate`,{method:'POST',version,body:{reason}}),
  organizationNodes: () => apiRequest<PageResult<OrganizationNode>>('/organization/nodes'),
  organizationNodeHistory: (id:string) => apiRequest<{items:Array<Record<string, unknown>>}>(`/organization/nodes/${encodeURIComponent(id)}/history`),
  organizationLeaderAssignments: () => apiRequest<{ items: OrganizationLeaderAssignment[] }>('/organization/leader-assignments'),
  createOrganizationNode: (input:{code:string;name:string;parentId:string|null;descriptiveLevel:number;nodeType:string;effectiveFrom:string}) => apiRequest<{node:OrganizationNode;receipt:unknown}>('/organization/nodes',{method:'POST',body:input}),
  updateOrganizationNode: (nodeId:string,version:number,input:{name:string;parentId:string|null;descriptiveLevel:number;nodeType:string;effectiveTo:string|null;reason:string}) => apiRequest<{node:OrganizationNode;receipt:unknown}>(`/organization/nodes/${encodeURIComponent(nodeId)}`,{method:'PATCH',version,body:input}),
  inactivateOrganizationNode: (nodeId:string,version:number,effectiveDate:string,reason:string) => apiRequest<{node:OrganizationNode;receipt:unknown}>(`/organization/nodes/${encodeURIComponent(nodeId)}/inactivate`,{method:'POST',version,body:{effectiveDate,reason}}),
  reactivateOrganizationNode: (nodeId:string,version:number,effectiveDate:string,reason:string) => apiRequest<{node:OrganizationNode;receipt:unknown}>(`/organization/nodes/${encodeURIComponent(nodeId)}/reactivate`,{method:'POST',version,body:{effectiveDate,reason}}),
  ownEmployee: () => apiRequest<EmployeeProfile>('/employees/me'),

  scopedEmployees: (page = 1, pageSize = 25, sortBy = 'displayName', sortDirection = 'asc', search = '', status = 'all') =>
    apiRequest<PageResult<EmployeeDirectoryItem> & { totalCount: number; activeCount: number; inactiveCount: number }>(`/employees?page=${page}&pageSize=${pageSize}&sortBy=${sortBy}&sortDirection=${sortDirection}&search=${encodeURIComponent(search)}&status=${encodeURIComponent(status)}`),

  scopedEmployee: (employeeId: string) =>
    apiRequest<EmployeeProfile>(`/employees/${encodeURIComponent(employeeId)}`),
  employeeHistory: (employeeId: string) =>
    apiRequest<{items:Array<Record<string, unknown>>}>(`/employees/${encodeURIComponent(employeeId)}/history`),
  enrollOwnFace: (imageDataUrl: string, consentConfirmed: boolean) =>
    apiRequest<{ employee: EmployeeProfile; receipt: unknown }>('/employees/me/face-enrollment', {
      method: 'POST',
      body: { imageDataUrl, consentConfirmed },
    }),
  employeePositionAssignments: (employeeId: string) =>
    apiRequest<{ items: EmployeePositionAssignment[] }>(`/employees/${encodeURIComponent(employeeId)}/position-assignments`),
  assignEmployeePosition: (employeeId: string, input: { jobPositionId: string; effectiveFrom: string; reason: string }) =>
    apiRequest<{ assignment: EmployeePositionAssignment; receipt: unknown }>(`/employees/${encodeURIComponent(employeeId)}/position-assignments`, { method: 'POST', body: input }),
  employeeOrganizationAssignments: (employeeId: string) =>
    apiRequest<{ items: EmployeeOrganizationAssignment[] }>(`/employees/${encodeURIComponent(employeeId)}/organization-assignments`),
  assignEmployeeOrganization: (input: { employeeId: string; organizationNodeId: string; effectiveFrom: string; expectedAssignmentVersion: number; reason: string }) =>
    apiRequest<{ assignment: EmployeeOrganizationAssignment; receipt: unknown }>('/organization/employee-assignments', { method: 'POST', body: input }),
  employeeManagerAssignments: (employeeId: string) =>
    apiRequest<{ items: EmployeeManagerAssignment[] }>(`/employees/${encodeURIComponent(employeeId)}/manager-assignments`),
  assignEmployeeManager: (employeeId: string, input: { managerEmployeeId: string; effectiveFrom: string; expectedAssignmentRevision: number; reason: string }) =>
    apiRequest<{ assignment: EmployeeManagerAssignment; receipt: unknown }>(`/employees/${encodeURIComponent(employeeId)}/manager-assignments`, { method: 'POST', body: { employeeId, ...input } }),

  createEmployee: (input: {
    employeeNumber: string;
    preferredName: string;
    displayName: string;
    workEmail: string | null;
    workPhone: string | null;
    personalEmail?: string | null;
    personalPhone?: string | null;
    jobTitle: string;
    employmentType: string;
    workLocation: string | null;
    employmentStartDate: string;
    employmentStatus: string;
    organizationNodeId: string;
    dateOfBirth: string | null;
    gender: string | null;
    ethnicity: string | null;
    profileImageUrl: string | null;
    jobPositionId: string;
  }) => apiRequest<{ employee: EmployeeProfile; receipt: unknown }>('/employees', { method: 'POST', body: input }),

  updateEmployee: (
    employeeId:string,
    version:number,
    input: {
      preferredName: string;
      displayName: string;
      workEmail: string | null;
      workPhone: string | null;
      personalEmail?: string | null;
      personalPhone?: string | null;
      jobTitle: string;
      employmentType: string;
      workLocation: string | null;
      employmentStartDate: string;
      employmentStatus: string;
      dateOfBirth?: string | null;
      gender?: string | null;
      ethnicity?: string | null;
      organizationNodeId?: string;
      profileImageUrl?: string | null;
    },
  ) => apiRequest<{employee:EmployeeProfile;receipt:unknown}>(
    `/employees/${encodeURIComponent(employeeId)}`,
    {method:'PATCH',version,body:input},
  ),

  deactivateEmployee: (employeeId: string, version: number, effectiveDate: string, reason: string) =>
    apiRequest<{ employee: EmployeeProfile; receipt: unknown }>(
      `/employees/${encodeURIComponent(employeeId)}/deactivate`,
      { method: 'POST', version, body: { effectiveDate, reason } },
    ),

  reactivateEmployee: (employeeId: string, version: number, reason: string) =>
    apiRequest<{ employee: EmployeeProfile; receipt: unknown }>(
      `/employees/${encodeURIComponent(employeeId)}/reactivate`,
      { method: 'POST', version, body: { effectiveDate: new Date().toISOString().slice(0, 10), reason } },
    ),

  accounts: (search = '', status = 'all') => apiRequest<{items:AdminAccount[];hasMore:boolean}>(`/accounts?take=500&search=${encodeURIComponent(search)}&status=${encodeURIComponent(status)}`),
  account: (id: string) => apiRequest<AdminAccount>(`/accounts/${encodeURIComponent(id)}`),
  accountHistory: (id: string) => apiRequest<{items:Array<{id:string;transition:string;actor:string;capabilityId:string;safeReason:string|null;occurredAtUtc:string;correlationId:string}>;hasMore:boolean}>(`/accounts/${encodeURIComponent(id)}/history`),
  accountProvisionCandidates: () => apiRequest<{items:Array<{employeeId:string;employeeNumber:string;employeeName:string}>;hasMore:boolean}>('/accounts/provision-candidates?take=500'),
  accessContexts: () => apiRequest<{items:Array<{identityId:string;actor:string;profileVersionId:string;organizationNodeId:string;scopeVersionId:string;revision:number;active:boolean}>;hasMore:boolean}>('/access-contexts?pageSize=500'),
  accessContext: (identityId: string) => apiRequest<{identityId:string;actor:string;profileVersionId:string;organizationNodeId:string;scopeVersionId:string;revision:number;active:boolean}|null>(`/access-contexts/${encodeURIComponent(identityId)}`),
  accessContextCatalog: () => apiRequest<AccessContextCatalog>('/access-context-catalog'),
  permissionCatalog: () => apiRequest<{items:Array<{id:string;code:string;capabilityId:string;version:string;status:string}>;hasMore:boolean}>('/permissions'),
  iamAudit: (params: {from:string;to:string;actor?:string;operation?:string;scopeId?:string;organizationNodeId?:string;identityId?:string;page?:number;pageSize?:number}) => {
    const query = new URLSearchParams({from:params.from,to:params.to,page:String(params.page??1),pageSize:String(params.pageSize??25)});
    for (const key of ['actor','operation','scopeId','organizationNodeId','identityId'] as const) if(params[key]) query.set(key,params[key]!);
    return apiRequest<IamAuditResult>(`/iam/audit?${query.toString()}`);
  },
  configureAccessContext: (identityId:string, revision:number, input:{actor:string;profileVersionId:string;organizationNodeId:string;scopeVersionId:string}) => apiRequest<{context:{identityId:string;actor:string;profileVersionId:string;organizationNodeId:string;scopeVersionId:string;revision:number;active:boolean};receipt:unknown}>(`/access-contexts/${encodeURIComponent(identityId)}`,{method:'PUT',version:revision,body:input}),
  activateAccessContext: (identityId:string, revision:number) => apiRequest<{context:{identityId:string;actor:string;profileVersionId:string;organizationNodeId:string;scopeVersionId:string;revision:number;active:boolean};receipt:unknown}>(`/access-contexts/${encodeURIComponent(identityId)}/activate`,{method:'POST',version:revision,body:{}}),
  provisionAccount: (employeeId:string) => apiRequest<{account:AdminAccount;receipt:unknown}>('/accounts',{method:'POST',body:{employeeId}}),
  lockAccount: (id:string,version:number,reason:string) => apiRequest<{account:unknown;receipt:unknown}>(`/accounts/${encodeURIComponent(id)}/lock`,{method:'POST',version,body:{reason}}),
  unlockAccount: (id:string,version:number,reason:string) => apiRequest<{account:unknown;receipt:unknown}>(`/accounts/${encodeURIComponent(id)}/unlock`,{method:'POST',version,body:{reason}}),
  resetAccountPassword: (id:string,version:number,reason:string) => apiRequest<{account:AdminAccount;temporaryPassword:string|null;replay:boolean;receipt:unknown}>(`/accounts/${encodeURIComponent(id)}/reset-password`,{method:'POST',version,body:{reason}}),
  systemSettings: () => apiRequest<SystemSettingsSnapshot>('/system/settings'),
  updateAttendanceRuntimeSettings: (input: { latitude: number; longitude: number; radiusMeters: number; locationCode: string; trustedNetworkPrefixes: string[] }) =>
    apiRequest<{saved:boolean;requiresRestart:boolean;message:string}>('/system/settings/attendance',{method:'PUT',body:input}),

  ownAttendance: (from: string, to: string) =>
    apiRequest<PageResult<AttendanceRecord>>(
      `/attendance/me/records?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}&pageSize=100`,
    ),

  ownAttendancePunches: (from: string, to: string) =>
    apiRequest<PageResult<AttendancePunch>>(
      `/attendance/me/punches?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}&pageSize=500`,
    ),

  ownAttendanceLogProcessingRequests: () =>
    apiRequest<PageResult<AttendanceException>>('/attendance/me/log-processing-requests?pageSize=100'),

  submitAttendanceLogProcessingRequest: (recordId: string, version: number, input: { requestType: string; explanation: string }) =>
    apiRequest<CommittedAttendanceException>(
      `/attendance/me/records/${encodeURIComponent(recordId)}/log-processing-requests`,
      { method: 'POST', version, body: input },
    ),

  startAttendanceVerification: (action: 'CheckIn' | 'CheckOut') =>
    apiRequest<AttendanceVerificationSession>('/attendance/me/verification-sessions', {
      method: 'POST',
      body: { action },
    }),

  attendanceVerificationContext: () =>
    apiRequest<AttendanceVerificationContext>('/attendance/me/verification-context'),

  currentOfficeQr: () =>
    apiRequest<OfficeQrChallenge>('/attendance/office-qr/current'),

  verifyAttendanceWifi: (sessionId: string, networkReference?: string) =>
    apiRequest<AttendanceVerificationSession>(
      `/attendance/me/verification-sessions/${encodeURIComponent(sessionId)}/wifi`,
      { method: 'POST', body: { networkReference: networkReference ?? null } },
    ),

  verifyAttendanceGps: (
    sessionId: string,
    input: { latitude: number; longitude: number; accuracyMeters: number },
  ) => apiRequest<AttendanceVerificationSession>(
    `/attendance/me/verification-sessions/${encodeURIComponent(sessionId)}/gps`,
    { method: 'POST', body: input },
  ),

  verifyAttendanceQr: (sessionId: string, token: string) =>
    apiRequest<AttendanceVerificationSession>(
      `/attendance/me/verification-sessions/${encodeURIComponent(sessionId)}/qr`,
      { method: 'POST', body: { token } },
    ),

  verifyAttendanceFace: (sessionId: string, probeFrames: string[]) =>
    apiRequest<AttendanceVerificationSession>(
      `/attendance/me/verification-sessions/${encodeURIComponent(sessionId)}/face`,
      { method: 'POST', body: { probeFrames } },
    ),

  commitAttendanceVerification: (sessionId: string, expectedAttendanceVersion?: number) =>
    apiRequest<CommittedVerifiedAttendance>(
      `/attendance/me/verification-sessions/${encodeURIComponent(sessionId)}/commit`,
      {
        method: 'POST',
        body: { expectedAttendanceVersion: expectedAttendanceVersion ?? null },
      },
    ),

  ownLeaveRequests: () =>
    apiRequest<PageResult<LeaveRequest>>('/leave/me/requests?pageSize=100'),

  ownLeaveBalances: () =>
    apiRequest<PageResult<LeaveBalance>>('/leave/me/balances'),

  submitLeave: (input: {
    leaveType: string;
    startDate: string;
    endDate: string;
    quantity: number;
    reason: string;
  }) => apiRequest<CommittedLeave>('/leave/me/requests', {
    method: 'POST',
    body: input,
  }),

  scopedAttendance: (from: string, to: string, employeeId?: string, state?: string, result?: string, page = 1, pageSize = 100) =>
    apiRequest<PageResult<AttendanceRecord>>(
      `/attendance/records?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}${page === 1 ? '' : `&page=${page}`}&pageSize=${pageSize}${employeeId ? `&employeeId=${encodeURIComponent(employeeId)}` : ''}${state ? `&state=${encodeURIComponent(state)}` : ''}${result ? `&result=${encodeURIComponent(result)}` : ''}`,
    ),

  scopedOvertimeRequests: (from?: string, to?: string) =>
    apiRequest<{ items: Array<{ requesterId: string; date: string; hours: number; status: string }> }>(
      `/overtime/requests${from || to ? `?${[
        from ? `from=${encodeURIComponent(from)}` : '',
        to ? `to=${encodeURIComponent(to)}` : '',
      ].filter(Boolean).join('&')}` : ''}`,
    ),

  attendanceRecord: (recordId: string) =>
    apiRequest<AttendanceRecord>(`/attendance/records/${encodeURIComponent(recordId)}`),

  attendanceVerificationEvidence: (recordId: string) =>
    apiRequest<{ items: AttendanceVerificationEvidence[] }>(
      `/attendance/records/${encodeURIComponent(recordId)}/verification-evidence`,
    ),

  attendanceRecordHistory: (recordId: string) =>
    apiRequest<{ items: AttendanceAuditEntry[]; hasMore: boolean }>(
      `/attendance/records/${encodeURIComponent(recordId)}/history?pageSize=100`,
    ),

  exportAttendance: (from: string, to: string, employeeId?: string, state?: string) =>
    apiDownload(`/attendance/export?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}${employeeId ? `&employeeId=${encodeURIComponent(employeeId)}` : ''}${state ? `&state=${encodeURIComponent(state)}` : ''}`),

  scopedAttendanceAdjustments: (from: string, to: string, employeeId?: string) =>
    apiRequest<PageResult<AttendanceAdjustment>>(
      `/attendance/adjustments?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}&pageSize=100${employeeId ? `&employeeId=${encodeURIComponent(employeeId)}` : ''}`,
    ),

  scopedAttendanceExceptions: (params: { periodId?: string; employeeId?: string; state?: string; page?: number; pageSize?: number } = {}) => {
    const query = new URLSearchParams();
    if (params.periodId) query.set('periodId', params.periodId);
    if (params.employeeId) query.set('employeeId', params.employeeId);
    if (params.state) query.set('state', params.state);
    query.set('page', String(params.page ?? 1));
    query.set('pageSize', String(params.pageSize ?? 50));
    return apiRequest<PageResult<AttendanceException>>(`/attendance/exceptions?${query.toString()}`);
  },

  scopedAttendancePeriods: () =>
    apiRequest<PageResult<AttendancePeriod>>('/attendance/periods?pageSize=100'),

  createAttendancePeriod: (input: { year: number; month: number }) =>
    apiRequest<AttendancePeriodCreationResult>('/attendance/periods', { method: 'POST', body: input }),

  ensureAttendancePeriod: (input: { year: number; month: number }) =>
    apiRequest<AttendancePeriodCreationResult>('/attendance/periods/ensure', { method: 'POST', body: input }),

  attendancePeriodReadiness: (periodId: string) =>
    apiRequest<AttendancePeriodReadiness>(`/attendance/periods/${encodeURIComponent(periodId)}/readiness`),

  startClosingAttendancePeriod: (periodId: string, version: number) =>
    apiRequest<CommittedAttendancePeriod>(
      `/attendance/periods/${encodeURIComponent(periodId)}/start-closing`,
      { method: 'POST', version, body: {} },
    ),

  attendanceAudit: (params: { from?: string; to?: string; aggregateType?: string; aggregateId?: string; page?: number; pageSize?: number } = {}) => {
    const query = new URLSearchParams();
    if (params.from) query.set('from', params.from);
    if (params.to) query.set('to', params.to);
    if (params.aggregateType) query.set('aggregateType', params.aggregateType);
    if (params.aggregateId) query.set('aggregateId', params.aggregateId);
    query.set('page', String(params.page ?? 1));
    query.set('pageSize', String(params.pageSize ?? 50));
    return apiRequest<{ items: AttendanceAuditEntry[]; page: number; pageSize: number; totalCount: number; hasMore: boolean }>(`/attendance/audit?${query.toString()}`);
  },
  strategicAttendanceSummary: (from?: string, to?: string) => apiRequest<StrategicAttendanceSummary>(`/reports/attendance/summary${from && to ? `?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}` : ''}`),

  decideAttendanceException: (
    exceptionId:string,
    version:number,
    action:'Confirm'|'Return',
    comment?:string,
  ) => apiRequest<CommittedAttendanceException>(
    `/attendance/exceptions/${encodeURIComponent(exceptionId)}/manager-decision`,
    {method:'POST',version,body:{action,comment:comment||null}},
  ),

  decideAttendanceExceptionByHr: (
    exceptionId:string,
    version:number,
    action:'Resolve'|'Reject',
    reason:string,
  ) => apiRequest<CommittedAttendanceException>(
    `/attendance/exceptions/${encodeURIComponent(exceptionId)}/hr-decision`,
    {method:'POST',version,body:{action,reason}},
  ),

  adjustAttendance: (
    recordId:string,
    version:number,
    input:{
      correctedCheckInAt:string|null;
      correctedCheckOutAt:string|null;
      reason:string;
    },
  ) => apiRequest<CommittedAttendance>(
    `/attendance/records/${encodeURIComponent(recordId)}/adjustments`,
    {method:'POST',version,body:input},
  ),

  closeAttendancePeriod:(periodId:string,version:number)=>
    apiRequest<CommittedAttendancePeriod>(
      `/attendance/periods/${encodeURIComponent(periodId)}/close`,
      {method:'POST',version},
    ),

  reopenAttendancePeriod:(periodId:string,version:number,reason:string)=>
    apiRequest<CommittedAttendancePeriod>(
      `/attendance/periods/${encodeURIComponent(periodId)}/reopen`,
      {method:'POST',version,body:{reason}},
    ),

  scopedLeaveRequests: (status?: string) =>
    apiRequest<PageResult<LeaveRequest>>(
      `/leave/requests?pageSize=100${status?`&status=${encodeURIComponent(status)}`:''}`,
    ),

  scopedLeaveRequest: (requestId: string) =>
    apiRequest<LeaveRequest>(`/leave/requests/${encodeURIComponent(requestId)}`),

  decideLeave: (
    role: 'manager' | 'hr',
    requestId: string,
    version: number,
    action: 'Approve' | 'Reject' | 'RequestInformation',
    comment?: string,
  ) => apiRequest<CommittedLeave>(
    `/leave/requests/${encodeURIComponent(requestId)}/${role}-decision`,
    {method:'POST',version,body:{action,comment:comment||null}},
  ),

  leaveBalances: () =>
    apiRequest<PageResult<LeaveBalance>>('/leave/balances?pageSize=100'),

  ownPayslips: (year?:number) =>
    apiRequest<PageResult<Payslip>>(`/payroll/me/payslips?pageSize=100${year ? `&year=${year}` : ''}`),
  ownPayslip: (id:string) => apiRequest<Payslip>(`/payroll/me/payslips/${encodeURIComponent(id)}`),

  ownNotifications: (filters?:{readState?:string;severity?:string;sourceType?:string;search?:string;from?:string;to?:string;audienceActor?:string}) => {
    const query=new URLSearchParams({pageSize:'100'});
    if(filters?.readState)query.set('readState',filters.readState);
    if(filters?.severity)query.set('severity',filters.severity);
    if(filters?.sourceType)query.set('sourceType',filters.sourceType);
    if(filters?.search)query.set('search',filters.search);
    if(filters?.from)query.set('from',filters.from);
    if(filters?.to)query.set('to',filters.to);
    if(filters?.audienceActor)query.set('audienceActor',filters.audienceActor);
    return apiRequest<PageResult<PersonalNotification>>(`/notifications/me?${query.toString()}`);
  },
  notificationUnreadCount:(audienceActor?:string)=>apiRequest<{count:number}>(`/notifications/me/unread-count${audienceActor?`?audienceActor=${encodeURIComponent(audienceActor)}`:''}`),
  markNotificationRead:(id:string,audienceActor?:string)=>apiRequest<PersonalNotification>(`/notifications/me/${encodeURIComponent(id)}/read${audienceActor?`?audienceActor=${encodeURIComponent(audienceActor)}`:''}`,{method:'POST'}),
  markNotificationUnread:(id:string,audienceActor?:string)=>apiRequest<PersonalNotification>(`/notifications/me/${encodeURIComponent(id)}/unread${audienceActor?`?audienceActor=${encodeURIComponent(audienceActor)}`:''}`,{method:'POST'}),
  markAllNotificationsRead:(audienceActor?:string)=>apiRequest<{updated:number}>(`/notifications/me/read-all${audienceActor?`?audienceActor=${encodeURIComponent(audienceActor)}`:''}`,{method:'POST'}),
  broadcastNotification:(body:{title:string;body:string},idempotencyKey?:string)=>apiRequest<{id:string;title:string;senderName:string;recipientCount:number;queuedAtUtc:string;status:string}>('/notifications/broadcast',{method:'POST',body,idempotencyKey}),
  dashboard:(role:'me'|'manager'|'hr'|'director'|'admin')=>apiRequest<DashboardResult>(`/dashboards/${role}`),
  reports:()=>apiRequest<{items:ReportDefinitionSummary[]}>('/reports'),
  runReport:(reportCode:string,from:string|null,to:string|null)=>apiRequest<ReportRunResult>('/report-runs',{method:'POST',body:{reportCode,from,to}}),
  createReportExport:(runId:string,format:'CSV'|'XLSX')=>apiRequest<{id:string;fileName:string;expiresAtUtc:string}>(`/report-runs/${encodeURIComponent(runId)}/exports`,{method:'POST',body:{format}}),
  downloadReportExport:(exportId:string)=>apiDownload(`/report-exports/${encodeURIComponent(exportId)}/download`),
  aiUseCases:()=>apiRequest<{items:Array<{id:string;code:string;definitionVersion:number;purpose:string;modelClass:string;minimumCohort:number;status:string}>}>('/ai/use-cases'),
  runAiAnalysis:(useCaseCode:string,from:string,to:string)=>apiRequest<AiAnalysisRun>('/ai/analysis-runs',{method:'POST',body:{useCaseCode,from,to}}),
  aiInsights:(reviewStatus?:string)=>apiRequest<{items:AiInsight[]}>(`/ai/insights${reviewStatus?`?reviewStatus=${encodeURIComponent(reviewStatus)}`:''}`),
  reviewAiInsight:(id:string,version:number,outcome:'Reviewed'|'AcceptedAsLead'|'Dismissed',reasonCode:string)=>apiRequest<{id:string;reviewStatus:string;version:number}>(`/ai/insights/${encodeURIComponent(id)}/reviews`,{method:'POST',version,body:{outcome,reasonCode}}),
  askAiAssistant:(question:string,contextReferences:string[]=[])=>apiRequest<{answer:string;citations:Array<{code:string;definitionVersion:number;sourceOwner:string}>;asOf:string;limitations:string[];safetyStatus:string;provider:string;model:string|null;advisory:boolean;toolCalls:unknown[]}>('/ai/assistant/messages',{method:'POST',body:{question,contextReferences}}),
};
