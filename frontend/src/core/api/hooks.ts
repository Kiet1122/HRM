import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { isApiMode } from './config';
import { hrmApi } from './hrm-api';
import { useSessionStore } from '@/app/store/session.store';

const attendanceKey = ['hrm-api', 'own-attendance'] as const;
const leaveKey = ['hrm-api', 'own-leave'] as const;
const employeeKey = ['hrm-api', 'employees'] as const;
const scopedAttendanceKey = ['hrm-api', 'scoped-attendance'] as const;
const scopedOvertimeKey = ['hrm-api', 'scoped-overtime'] as const;
const attendanceExceptionKey = ['hrm-api','attendance-exceptions'] as const;
const ownAttendanceLogProcessingKey = ['hrm-api','own-attendance-log-processing'] as const;
const attendancePeriodKey = ['hrm-api','attendance-periods'] as const;
const scopedLeaveKey = ['hrm-api', 'scoped-leave'] as const;
const organizationKey = ['hrm-api', 'organization'] as const;
const policyKey = ['hrm-api', 'policies'] as const;
const managerDashboardKey = ['hrm-api', 'dashboard', 'manager'] as const;
const approvalInboxKey = ['hrm-api', 'approval-inbox'] as const;

const useApiContext = () => useSessionStore((state)=>state.actor??'anonymous');

export const useOrganizationNodes = () => { const context=useApiContext(); return useQuery({queryKey:[...organizationKey,context],queryFn:hrmApi.organizationNodes,enabled:isApiMode}); };
export const useManagerDashboard = () => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...managerDashboardKey, context],
    queryFn: () => hrmApi.dashboard('manager'),
    enabled: isApiMode,
    staleTime: 30_000,
  });
};
export const useApprovalInbox = () => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...approvalInboxKey, context],
    queryFn: hrmApi.approvalInbox,
    enabled: isApiMode,
    staleTime: 15_000,
  });
};
export const useOrganizationLeaderAssignments = () => { const context=useApiContext(); return useQuery({queryKey:[...organizationKey,context,'leaders'],queryFn:hrmApi.organizationLeaderAssignments,enabled:isApiMode}); };
export const usePolicies = () => { const context=useApiContext(); return useQuery({queryKey:[...policyKey,context],queryFn:()=>hrmApi.policies(),enabled:isApiMode}); };
export const usePolicy = (id?: string) => { const context=useApiContext(); return useQuery({queryKey:[...policyKey,context,id],queryFn:()=>hrmApi.policy(id!),enabled:isApiMode&&Boolean(id)}); };
export const usePolicyTemplates = () => { const context=useApiContext(); return useQuery({queryKey:[...policyKey,context,'templates'],queryFn:hrmApi.policyTemplates,enabled:isApiMode}); };
export const usePolicyHistory = (id?: string) => { const context=useApiContext(); return useQuery({queryKey:[...policyKey,context,id,'history'],queryFn:()=>hrmApi.policyHistory(id!),enabled:isApiMode&&Boolean(id)}); };
export const useCreatePolicy = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:hrmApi.createPolicy,onSuccess:()=>queryClient.invalidateQueries({queryKey:policyKey})}); };
export const useUpdatePolicyDraft = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.updatePolicyDraft>)=>hrmApi.updatePolicyDraft(...input),onSuccess:(_, [id])=>{void queryClient.invalidateQueries({queryKey:policyKey});void queryClient.invalidateQueries({queryKey:[...policyKey,id]});}}); };
export const useCreatePolicyVersion = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.createPolicyVersion>)=>hrmApi.createPolicyVersion(...input),onSuccess:(_, [id])=>{void queryClient.invalidateQueries({queryKey:policyKey});void queryClient.invalidateQueries({queryKey:[...policyKey,id]});}}); };
const usePolicyTransition = (fn: (versionId:string, version:number, reason?:string)=>Promise<unknown>) => { const queryClient=useQueryClient(); return useMutation({mutationFn:({versionId,version,reason}:{versionId:string;version:number;reason?:string})=>fn(versionId,version,reason),onSuccess:()=>queryClient.invalidateQueries({queryKey:policyKey})}); };
export const useSubmitPolicy = () => usePolicyTransition(hrmApi.submitPolicy);
export const useApprovePolicy = () => usePolicyTransition(hrmApi.approvePolicy);
export const usePublishPolicy = () => usePolicyTransition(hrmApi.publishPolicy);
export const useReactivatePolicy = () => usePolicyTransition(hrmApi.reactivatePolicy);
export const useCancelPolicy = () => useMutation({mutationFn:({versionId,version,reason}:{versionId:string;version:number;reason:string})=>hrmApi.cancelPolicy(versionId,version,reason)});
export const useRejectPolicy = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:({versionId,version,reason}:{versionId:string;version:number;reason:string})=>hrmApi.rejectPolicy(versionId,version,reason),onSuccess:()=>queryClient.invalidateQueries({queryKey:policyKey})}); };
export const useSuspendPolicy = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:({versionId,version,reason}:{versionId:string;version:number;reason:string})=>hrmApi.suspendPolicy(versionId,version,reason),onSuccess:()=>queryClient.invalidateQueries({queryKey:policyKey})}); };
export const useSimulatePolicy = () => useMutation({mutationFn:({id,input}:{id:string;input:Parameters<typeof hrmApi.simulatePolicy>[1]})=>hrmApi.simulatePolicy(id,input)});
export const useJobPositions = () => { const context=useApiContext(); return useQuery({queryKey:['hrm-api','job-positions',context],queryFn:hrmApi.jobPositions,enabled:isApiMode}); };
export const useJobPositionHistory = (id?: string) => { const context=useApiContext(); return useQuery({queryKey:['hrm-api','job-position-history',context,id],queryFn:()=>hrmApi.jobPositionHistory(id!),enabled:isApiMode&&Boolean(id)}); };
export const useCreateOrganizationNode = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.createOrganizationNode>[0])=>hrmApi.createOrganizationNode(input),onSuccess:()=>queryClient.invalidateQueries({queryKey:organizationKey})}); };
export const useUpdateOrganizationNode = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.updateOrganizationNode>)=>hrmApi.updateOrganizationNode(...input),onSuccess:()=>queryClient.invalidateQueries({queryKey:organizationKey})}); };
export const useInactivateOrganizationNode = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.inactivateOrganizationNode>)=>hrmApi.inactivateOrganizationNode(...input),onSuccess:()=>queryClient.invalidateQueries({queryKey:organizationKey})}); };
export const useReactivateOrganizationNode = () => { const queryClient=useQueryClient(); return useMutation({mutationFn:(input:Parameters<typeof hrmApi.reactivateOrganizationNode>)=>hrmApi.reactivateOrganizationNode(...input),onSuccess:()=>queryClient.invalidateQueries({queryKey:organizationKey})}); };

export const useOwnAttendance = (from: string, to: string) => {
  const context=useApiContext();
  return useQuery({
    queryKey: [...attendanceKey, context, from, to],
    queryFn: () => hrmApi.ownAttendance(from, to),
    enabled: isApiMode,
  });
};

export const useOwnAttendancePunches = (from: string, to: string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...attendanceKey,context,'punches',from,to],
    queryFn:()=>hrmApi.ownAttendancePunches(from,to),
    enabled:isApiMode,
  });
};

export const useOwnAttendanceLogProcessingRequests = () => {
  const context = useApiContext();
  return useQuery({ queryKey: [...ownAttendanceLogProcessingKey, context], queryFn: hrmApi.ownAttendanceLogProcessingRequests, enabled: isApiMode });
};

export const useSubmitAttendanceLogProcessingRequest = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ recordId, version, requestType, explanation }: { recordId: string; version: number; requestType: string; explanation: string }) =>
      hrmApi.submitAttendanceLogProcessingRequest(recordId, version, { requestType, explanation }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ownAttendanceLogProcessingKey });
      void queryClient.invalidateQueries({ queryKey: attendanceExceptionKey });
    },
  });
};

export const useOwnLeaveRequests = () => {
  const context=useApiContext();
  return useQuery({
    queryKey: [...leaveKey, context],
    queryFn: hrmApi.ownLeaveRequests,
    enabled: isApiMode,
  });
};

export const useOwnLeaveBalances = () => {
  const context=useApiContext();
  return useQuery({
    queryKey:['hrm-api','own-leave-balances',context],
    queryFn:hrmApi.ownLeaveBalances,
    enabled:isApiMode,
  });
};

export const useSubmitLeave = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: hrmApi.submitLeave,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: leaveKey }),
  });
};

export const useOwnEmployee = () => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...employeeKey,context,'self'],
    queryFn:hrmApi.ownEmployee,
    enabled:isApiMode,
  });
};

export const useScopedEmployees = (page = 1, pageSize = 25, sortBy = 'displayName', sortDirection = 'asc', search = '', status = 'all') => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...employeeKey,context,'scope',page,pageSize,sortBy,sortDirection,search,status],
    queryFn:()=>hrmApi.scopedEmployees(page,pageSize,sortBy,sortDirection,search,status),
    enabled:isApiMode,
  });
};

export const useScopedEmployee = (employeeId?:string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...employeeKey,context,employeeId],
    queryFn:()=>hrmApi.scopedEmployee(employeeId!),
    enabled:isApiMode&&Boolean(employeeId),
  });
};
export const useEmployeeHistory = (employeeId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: [...employeeKey, context, employeeId, 'history'], queryFn: () => hrmApi.employeeHistory(employeeId!), enabled: isApiMode && Boolean(employeeId) });
};
export const useOrganizationNodeHistory = (nodeId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: [...organizationKey, context, nodeId, 'history'], queryFn: () => hrmApi.organizationNodeHistory(nodeId!), enabled: isApiMode && Boolean(nodeId) });
};
export const useAccounts = (search = '', status = 'all') => {
  const context = useApiContext();
  return useQuery({ queryKey: ['hrm-api', 'accounts', context, search, status], queryFn: () => hrmApi.accounts(search, status), enabled: isApiMode });
};
export const useAccountHistory = (accountId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: ['hrm-api','accounts',context,accountId,'history'], queryFn: () => hrmApi.accountHistory(accountId!), enabled: isApiMode && Boolean(accountId) });
};
export const useAccountAccessContext = (accountId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: ['hrm-api','accounts',context,accountId,'access-context'], queryFn: () => hrmApi.accessContext(accountId!), enabled: isApiMode && Boolean(accountId) });
};
export const useAccessContextCatalog = (enabled = true) => {
  const context = useApiContext();
  return useQuery({ queryKey: ['hrm-api','access-context-catalog',context], queryFn: hrmApi.accessContextCatalog, enabled: isApiMode && enabled });
};
export const useAccountProvisionCandidates = (enabled = true) => {
  const context = useApiContext();
  return useQuery({ queryKey: ['hrm-api','account-provision-candidates',context], queryFn: hrmApi.accountProvisionCandidates, enabled: isApiMode && enabled });
};
export const useEmployeePositionAssignments = (employeeId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: [...employeeKey, context, employeeId, 'positions'], queryFn: () => hrmApi.employeePositionAssignments(employeeId!), enabled: isApiMode && Boolean(employeeId) });
};
export const useEmployeeOrganizationAssignments = (employeeId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: [...employeeKey, context, employeeId, 'organizations'], queryFn: () => hrmApi.employeeOrganizationAssignments(employeeId!), enabled: isApiMode && Boolean(employeeId) });
};
export const useEmployeeManagerAssignments = (employeeId?: string) => {
  const context = useApiContext();
  return useQuery({ queryKey: [...employeeKey, context, employeeId, 'managers'], queryFn: () => hrmApi.employeeManagerAssignments(employeeId!), enabled: isApiMode && Boolean(employeeId) });
};
export const useAssignEmployeePosition = () => { const queryClient = useQueryClient(); return useMutation({ mutationFn: ([employeeId, input]: Parameters<typeof hrmApi.assignEmployeePosition>) => hrmApi.assignEmployeePosition(employeeId, input), onSuccess: (_, [employeeId]) => { void queryClient.invalidateQueries({ queryKey: [...employeeKey, employeeId] }); void queryClient.invalidateQueries({ queryKey: employeeKey }); } }); };
export const useAssignEmployeeOrganization = () => { const queryClient = useQueryClient(); return useMutation({ mutationFn: hrmApi.assignEmployeeOrganization, onSuccess: (_, input) => { void queryClient.invalidateQueries({ queryKey: [...employeeKey, input.employeeId] }); void queryClient.invalidateQueries({ queryKey: organizationKey }); } }); };
export const useAssignEmployeeManager = () => { const queryClient = useQueryClient(); return useMutation({ mutationFn: ([employeeId, input]: Parameters<typeof hrmApi.assignEmployeeManager>) => hrmApi.assignEmployeeManager(employeeId, input), onSuccess: (_, [employeeId]) => { void queryClient.invalidateQueries({ queryKey: [...employeeKey, employeeId] }); } }); };

export const useCreateEmployee = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.createEmployee>[0])=>hrmApi.createEmployee(input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:employeeKey}),
  });
};

export const useUpdateEmployee = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.updateEmployee>)=>
      hrmApi.updateEmployee(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:employeeKey}),
  });
};

export const useDeactivateEmployee = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:([employeeId,version,effectiveDate,reason]:[string,number,string,string])=>
      hrmApi.deactivateEmployee(employeeId,version,effectiveDate,reason),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:employeeKey}),
  });
};
export const useReactivateEmployee = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:([employeeId,version,reason]:[string,number,string])=>hrmApi.reactivateEmployee(employeeId,version,reason),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:employeeKey}),
  });
};

export const useScopedAttendance = (from:string,to:string,employeeId?:string,state?:string,result?:string,page=1,pageSize=100) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...scopedAttendanceKey,context,from,to,employeeId ?? '',state ?? '',result ?? '',page,pageSize],
    queryFn:()=>hrmApi.scopedAttendance(from,to,employeeId,state,result,page,pageSize),
    enabled:isApiMode,
  });
};
export const useScopedOvertimeRequests = (from?: string, to?: string) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...scopedOvertimeKey, context, from ?? '', to ?? ''],
    queryFn: () => hrmApi.scopedOvertimeRequests(from, to),
    enabled: isApiMode,
  });
};
export const useAttendanceRecord = (recordId?: string) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...scopedAttendanceKey, context, 'record', recordId],
    queryFn: () => hrmApi.attendanceRecord(recordId!),
    enabled: isApiMode && Boolean(recordId),
  });
};
export const useAttendanceRecordHistory = (recordId?: string) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...scopedAttendanceKey, context, 'record-history', recordId],
    queryFn: () => hrmApi.attendanceRecordHistory(recordId!),
    enabled: isApiMode && Boolean(recordId),
  });
};
export const useAttendanceVerificationEvidence = (recordId?: string) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...scopedAttendanceKey, context, 'verification-evidence', recordId],
    queryFn: () => hrmApi.attendanceVerificationEvidence(recordId!),
    enabled: isApiMode && Boolean(recordId),
  });
};

export const useScopedAttendanceAdjustments = (from:string,to:string,employeeId?:string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...scopedAttendanceKey,context,'adjustments',from,to,employeeId ?? ''],
    queryFn:()=>hrmApi.scopedAttendanceAdjustments(from,to,employeeId),
    enabled:isApiMode,
  });
};

export const useExportAttendance = () => useMutation({
  mutationFn: (input: Parameters<typeof hrmApi.exportAttendance>) => hrmApi.exportAttendance(...input),
});

export const useAdjustAttendance = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.adjustAttendance>)=>
      hrmApi.adjustAttendance(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:scopedAttendanceKey}),
  });
};

export const useAttendanceExceptions = (params: { periodId?: string; employeeId?: string; state?: string; page?: number; pageSize?: number } = {}) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...attendanceExceptionKey,context,params],
    queryFn:()=>hrmApi.scopedAttendanceExceptions(params),
    enabled:isApiMode,
  });
};

export const useAttendanceExceptionDecision = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.decideAttendanceException>)=>
      hrmApi.decideAttendanceException(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:attendanceExceptionKey}),
  });
};

export const useAttendanceExceptionHrDecision = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.decideAttendanceExceptionByHr>)=>hrmApi.decideAttendanceExceptionByHr(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:attendanceExceptionKey}),
  });
};

export const useAttendancePeriods = () => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...attendancePeriodKey,context],
    queryFn:hrmApi.scopedAttendancePeriods,
    enabled:isApiMode,
  });
};

export const useCreateAttendancePeriod = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: hrmApi.createAttendancePeriod,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: attendancePeriodKey }),
  });
};

export const useEnsureAttendancePeriod = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: hrmApi.ensureAttendancePeriod,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: attendancePeriodKey });
      queryClient.invalidateQueries({ queryKey: scopedAttendanceKey });
    },
  });
};

export const useAttendancePeriodReadiness = (periodId?: string) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...attendancePeriodKey, context, periodId, 'readiness'],
    queryFn: () => hrmApi.attendancePeriodReadiness(periodId!),
    enabled: isApiMode && Boolean(periodId),
  });
};

export const useAttendanceAudit = (params: { from?: string; to?: string; aggregateType?: string; aggregateId?: string; page?: number; pageSize?: number } = {}) => {
  const context = useApiContext();
  return useQuery({
    queryKey: [...attendancePeriodKey, context, 'audit', params],
    queryFn: () => hrmApi.attendanceAudit(params),
    enabled: isApiMode,
  });
};

export const useStrategicAttendanceSummary = (from?:string,to?:string) => {
  const context = useApiContext();
  return useQuery({
    queryKey:['hrm-api','strategic-attendance-summary',context,from ?? '',to ?? ''],
    queryFn:()=>hrmApi.strategicAttendanceSummary(from,to),
    enabled:isApiMode,
  });
};

export const useStartClosingAttendancePeriod = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (input: Parameters<typeof hrmApi.startClosingAttendancePeriod>) =>
      hrmApi.startClosingAttendancePeriod(...input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: attendancePeriodKey }),
  });
};

export const useCloseAttendancePeriod = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.closeAttendancePeriod>)=>
      hrmApi.closeAttendancePeriod(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:attendancePeriodKey}),
  });
};

export const useReopenAttendancePeriod = () => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:Parameters<typeof hrmApi.reopenAttendancePeriod>)=>
      hrmApi.reopenAttendancePeriod(...input),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:attendancePeriodKey}),
  });
};

export const useScopedLeaveRequests = (status?:string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...scopedLeaveKey,context,status??'all'],
    queryFn:()=>hrmApi.scopedLeaveRequests(status),
    enabled:isApiMode,
  });
};

export const useScopedLeaveRequest = (requestId?:string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:[...scopedLeaveKey,context,requestId],
    queryFn:()=>hrmApi.scopedLeaveRequest(requestId!),
    enabled:isApiMode&&Boolean(requestId),
  });
};

export const useLeaveDecision = (role:'manager'|'hr') => {
  const queryClient=useQueryClient();
  return useMutation({
    mutationFn:(input:{requestId:string;version:number;action:'Approve'|'Reject'|'RequestInformation';comment?:string})=>
      hrmApi.decideLeave(role,input.requestId,input.version,input.action,input.comment),
    onSuccess:()=>queryClient.invalidateQueries({queryKey:scopedLeaveKey}),
  });
};

export const useLeaveBalances = () => {
  const context=useApiContext();
  return useQuery({
    queryKey:['hrm-api','leave-balances',context],
    queryFn:hrmApi.leaveBalances,
    enabled:isApiMode,
  });
};

export const useOwnPayslips = (year?:number) => {
  const context=useApiContext();
  return useQuery({
    queryKey:['hrm-api','own-payslips',context,year??'all'],
    queryFn:()=>hrmApi.ownPayslips(year),
    enabled:isApiMode,
  });
};

export const useOwnPayslip = (id?:string) => {
  const context=useApiContext();
  return useQuery({
    queryKey:['hrm-api','own-payslip',context,id],
    queryFn:()=>hrmApi.ownPayslip(id!),
    enabled:isApiMode&&Boolean(id),
  });
};

export const useOwnNotifications = () => {
  const context=useApiContext();
  return useQuery({
    queryKey:['hrm-api','own-notifications',context],
    queryFn:()=>hrmApi.ownNotifications(),
    enabled:isApiMode,
  });
};
