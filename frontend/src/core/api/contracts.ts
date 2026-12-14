export interface PageResult<T> {
  items: T[];
  page?: number;
  pageSize?: number;
  totalCount?: number;
  hasMore: boolean;
}

export interface PolicyParameter {
  id: string;
  code: string;
  displayName: string;
  dataType: string;
  unit: string;
  valueJson: string;
  minValue: number | null;
  maxValue: number | null;
  isRequired: boolean;
}

export interface PolicyVersion {
  id: string;
  policyId: string;
  versionNumber: number;
  status: string;
  templateCode: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  legalBasis: string | null;
  changeReason: string;
  createdBy: string;
  createdAtUtc: string;
  approvedBy: string | null;
  approvedAtUtc: string | null;
  publishedBy: string | null;
  publishedAtUtc: string | null;
  version: number;
  parameters: PolicyParameter[];
  payrollEffectJson: string | null;
}

export interface SystemSettingsSnapshot {
  generatedAtUtc: string;
  environment: string;
  application: {
    status: string;
    database: { connected: boolean; source: string };
    frontend: { allowedOriginsCount: number };
    timezone: string;
  };
  attendance: {
    verificationMode: string;
    editable: boolean;
    source: string;
    officeLocationCode: string;
    officeLatitude: number;
    officeLongitude: number;
    radiusMeters: number;
    sessionLifetimeMinutes: number;
    trustedNetworkPrefixesCount: number;
    trustedNetworkPrefixes: string[];
    developmentEvidenceEnabled: boolean;
  };
  ai: {
    provider: string;
    model: string;
    apiKeyConfigured: boolean;
    secretsVisible: boolean;
  };
  security: {
    httpsRequired: boolean;
    authenticationConfigured: boolean;
    secretsVisible: boolean;
    configurationSource: string;
  };
}

export interface PolicySummary {
  id: string;
  code: string;
  name: string;
  policyType: string;
  status: string;
  effectiveFrom: string | null;
  effectiveTo: string | null;
  currentVersion: number;
  version: number;
  versions: PolicyVersion[];
}

export interface PolicyParameterDefinition {
  code: string;
  displayName: string;
  dataType: string;
  unit: string;
  minValue: number | null;
  maxValue: number | null;
  isRequired: boolean;
  allowedValues: string[];
}

export interface PolicyTemplate {
  code: string;
  policyType: string;
  name: string;
  parameters: PolicyParameterDefinition[];
}

export interface PolicySimulationResult {
  policyVersionId: string;
  policyType: string;
  templateCode: string;
  businessDate: string;
  inputs: Record<string, unknown>;
  outputs: Record<string, unknown>;
  warnings: string[];
}

export interface EmployeeDirectoryItem {
  id: string;
  employeeNumber: string;
  displayName: string;
  jobTitle: string;
  jobPositionId: string | null;
  employmentType: string;
  dateOfBirth: string | null;
  gender: string | null;
  ethnicity: string | null;
  profileImageUrl: string | null;
  organizationName?: string;
  organizationLevel?: string;
  employmentStatus: string;
  organizationNodeId: string;
  version: number;
}

export interface EmployeeProfile extends EmployeeDirectoryItem {
  preferredName: string;
  workEmail: string | null;
  workPhone: string | null;
  personalEmail: string | null;
  personalPhone: string | null;
  employmentType: string;
  workLocation: string | null;
  employmentStartDate: string;
  employmentEndDate?: string | null;
  inactiveReason?: string | null;
  organizationName?: string;
  organizationLevel?: string;
  directManagerName?: string | null;
  faceEnrolled?: boolean;
  faceEnrolledAtUtc?: string | null;
  faceEnrollmentIsSimulated?: boolean;
  faceEnrollmentSimulationAvailable?: boolean;
  faceEnrollmentNeedsSync?: boolean;
}

export interface EmployeePositionAssignment {
  id: string;
  employeeId: string;
  jobPositionId: string;
  positionCode?: string;
  positionName?: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  reason?: string;
  version: number;
}

export interface EmployeeOrganizationAssignment {
  id: string;
  employeeId: string;
  organizationNodeId: string;
  organizationName?: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  reason?: string;
  version: number;
}

export interface EmployeeManagerAssignment {
  id: string;
  employeeId: string;
  managerEmployeeId: string;
  managerName?: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  reason?: string;
  revision: number;
}

export interface OrganizationNode {
  id: string; code: string; name: string; parentId: string | null;
  descriptiveLevel: number; nodeType: 'Company' | 'Division' | 'Department' | 'Team' | 'Group';
  effectiveFrom: string; effectiveTo: string | null; version: number; employeeCount: number;
  leaderName?: string | null;
}

export interface OrganizationLeaderAssignment {
  id: string;
  organizationNodeId: string;
  organizationName: string;
  employeeId: string;
  employeeName: string;
  leaderRole: 'Leader' | 'Deputy';
  effectiveFrom: string;
  effectiveTo: string | null;
  reason: string;
  version: number;
}

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  businessDate: string;
  checkInAt: string | null;
  checkOutAt: string | null;
  state: string;
  sourceType: string;
  version: number;
  scheduledAttendanceDayId: string;
  shiftVersionId: string | null;
  attendancePolicyVersionId: string;
  organizationAssignmentId: string;
  expectedStartAtUtc: string | null;
  expectedEndAtUtc: string | null;
  dayResult: string;
  lateMinutes: number;
  earlyLeaveMinutes: number;
  employeeNumber?: string | null;
  employeeName?: string | null;
  organizationCode?: string | null;
  organizationName?: string | null;
  managerEmployeeId?: string | null;
  managerEmployeeNumber?: string | null;
  managerName?: string | null;
  periodId?: string | null;
  shiftCode?: string | null;
  shiftName?: string | null;
  policyCode?: string | null;
  policyName?: string | null;
  overtimeMinutes?: number;
}

export interface AttendanceVerificationStep {
  status: string;
  verifiedAtUtc: string | null;
  safeReference: string | null;
  distanceMeters?: number | null;
  accuracyMeters?: number | null;
  matchScore?: number | null;
  livenessScore?: number | null;
  decisionThreshold?: number | null;
  providerVersion?: string | null;
  evidenceImageAvailable: boolean;
}

export interface AttendanceVerificationEvidence {
  sessionId: string;
  action: string;
  sessionStatus: string;
  createdAtUtc: string;
  completedAtUtc: string | null;
  wifi: AttendanceVerificationStep;
  gps: AttendanceVerificationStep;
  qr: AttendanceVerificationStep;
  face: AttendanceVerificationStep;
}

export interface AttendanceAdjustment {
  id: string;
  recordId: string;
  employeeId: string;
  businessDate: string;
  previousCheckInAtUtc: string | null;
  previousCheckOutAtUtc: string | null;
  correctedCheckInAtUtc: string | null;
  correctedCheckOutAtUtc: string | null;
  reason: string;
  createdAtUtc: string;
  actor: string;
  correlationId: string | null;
}

export interface AttendancePunch {
  id: string;
  attendanceRecordId: string;
  action: 'CheckIn' | 'CheckOut';
  occurredAt: string;
  sourceType: string;
  verificationSessionId: string;
}

export interface AttendanceException {
  id:string;
  recordId:string;
  exceptionType:string;
  explanation:string|null;
  reviewState:string;
  version:number;
  dueAtUtc:string;
}

export interface AttendancePeriod {
  id:string;
  startDate:string;
  endDate:string;
  status:string;
  version:number;
  companyOrganizationNodeId?: string | null;
}

export interface AttendancePeriodCreationResult {
  period: AttendancePeriod;
  companyOrganizationNodeId: string;
  scheduledDayCount: number;
  workDayCount: number;
}

export interface AttendancePeriodReadiness {
  periodId: string;
  status: string;
  scheduledDayCount: number;
  workDayCount: number;
  presentOrAdjustedCount: number;
  pendingExceptionCount: number;
  missingAttendanceCount: number;
  canClose: boolean;
  blockingReasons: string[];
}

export interface AttendanceAuditEntry {
  id: string;
  operationId: string;
  capabilityId: string;
  aggregateType: string;
  aggregateId: string;
  transition: string;
  occurredAtUtc: string;
  actor: string;
  safeReason: string | null;
  correlationId?: string | null;
  actorContextRevision?: number;
  beforeSnapshot?: string | null;
  afterSnapshot?: string | null;
}

export interface StrategicAttendanceSummary {
  from: string;
  to: string;
  employeeCount: number;
  checkedInEmployeeCount: number;
  attendanceRate: number;
  recordCount: number;
  source: string;
}

export interface LeaveDecision {
  stage: string;
  action: string;
  comment: string | null;
  decidedAt: string;
}

export interface LeaveRequest {
  id: string;
  employeeId: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  quantity: number;
  reason: string | null;
  status: string;
  version: number;
  decisions: LeaveDecision[];
}

export interface MutationReceipt {
  mutationId: string;
  occurredAt: string;
  resourceVersion: number;
}

export interface CommittedAttendance {
  record: AttendanceRecord;
  receipt: MutationReceipt;
}

export interface AttendanceVerificationSession {
  id: string;
  action: 'CheckIn' | 'CheckOut';
  currentStep: 'Wifi' | 'Gps' | 'Qr' | 'Face' | 'ReadyToCommit' | 'Completed';
  expiresAt: string;
  version: number;
  distanceMeters: number | null;
  demoQrToken: string | null;
  demoFaceProbeToken: string | null;
  demoOfficeLatitude: number | null;
  demoOfficeLongitude: number | null;
  radiusMeters: number;
}

export interface AttendanceVerificationContext {
  observedNetworkReference: string;
  isTrustedNetwork: boolean;
  trustedNetworkPrefixes: string[];
  officeLatitude: number;
  officeLongitude: number;
  radiusMeters: number;
}

export interface OfficeQrChallenge {
  token: string;
  locationCode: string;
  expiresAt: string;
}

export interface CommittedVerifiedAttendance extends CommittedAttendance {
  session: AttendanceVerificationSession;
}

export interface CommittedAttendanceException {
  exception:AttendanceException;
  receipt:MutationReceipt;
}

export interface CommittedAttendancePeriod {
  period:AttendancePeriod;
  receipt:MutationReceipt;
}

export interface CommittedLeave {
  request: LeaveRequest;
  receipt: MutationReceipt;
}

export interface LeaveBalance {
  id: string;
  employeeId: string;
  leaveType: string;
  availableQuantity: number;
  version: number;
}

export interface Payslip {
  id:string;
  employeeId:string;
  year:number;
  month:number;
  periodStart:string;
  periodEnd:string;
  grossAmount:number;
  deductions:number;
  netAmount:number;
  status:string;
  publishedAtUtc:string;
  version:number;
  lineItems?:Array<{
    id:string;
    componentCode:string;
    displayName:string;
    category:string;
    amount:number;
    displayOrder:number;
    appliedPolicyVersionId:string|null;
    policyBranchCode:string|null;
    policy:{id:string;code:string;name:string;versionNumber:number}|null;
  }>;
}

export interface PersonalNotification {
  id:string;
  audienceActor?:'Employee'|'Manager'|'HR'|'Director'|'Admin';
  title:string;
  body:string;
  category:string;
  severity:'Info'|'ActionRequired'|'Warning'|'Security';
  sourceType:string;
  sourceId:string;
  eventType:string;
  routeKey:string;
  routeParametersJson:string;
  createdAt:string;
  isRead:boolean;
  readAtUtc:string|null;
  archivedAtUtc:string|null;
  expiresAtUtc:string;
  version:number;
}
