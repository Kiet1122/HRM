import { Navigate, Route, Routes } from 'react-router-dom';
import { lazy, Suspense } from 'react';
import { AuthGuard } from '@/app/guards/AuthGuard';
import { EmployeeLayout } from '@/layouts/EmployeeLayout/EmployeeLayout';
import { ManagerLayout } from '@/layouts/ManagerLayout/ManagerLayout';
import { HrLayout } from '@/layouts/HrLayout/HrLayout';
import { DirectorLayout } from '@/layouts/DirectorLayout/DirectorLayout';
import { AdminLayout } from '@/layouts/AdminLayout/AdminLayout';
import { LoadingState, NotFoundState, PermissionDeniedState, UnavailableState } from '@/shared/components/feedback/FeedbackStates';
import { allRoutesForActor } from './route-config';
import { RoutePermissionGuard } from '@/app/guards/RoutePermissionGuard';
import {
  EmployeeAttendanceDetailPage,
  EmployeeAttendanceHistoryPage,
  EmployeeAttendancePage,
  EmployeeAttendanceVerificationPage,
  EmployeeAttendanceLogProcessingPage,
  EmployeeDashboardPage,
  EmployeeLeaveDetailPage,
  EmployeeLeaveBalancePage,
  EmployeeLeaveFormPage,
  EmployeeLeavePage,
  EmployeeNotificationsPage,
  EmployeePayslipDetailPage,
  EmployeePayslipsPage,
  EmployeeProfilePage,
} from '@/features/employee/pages/personal';
import { EmployeeMyShiftPage } from '@/features/employee/pages/personal/ShiftPage';
import {
  ManagerApprovalDetailPage,
  ManagerApprovalsPage,
  ManagerAttendancePage,
  ManagerDashboardPage,
  ManagerNotificationsPage,
  ManagerProfilePage,
  ManagerReportsPage,
  ManagerShiftsPage,
  ManagerTeamMemberPage,
  ManagerTeamPage,
  ManagerOvertimePage,
  ManagerOvertimeCreatePage,
} from '@/features/manager/pages/ManagerPages';
import { ManagerAttendanceExceptionsPage } from '@/features/manager/pages/ManagerAttendanceExceptionPages';
import {
  HrCreateEmployeePage,
  HrDashboardPage,
  HrEmployeeDetailPage,
  HrEmployeesPage,
  HrOrganizationNodePage,
  HrOrganizationTreePage,
  HrEmployeeTreePage,
  HrOrganizationCrudPage,
  HrJobPositionsPage,
} from '@/features/hr/pages/HrPeoplePages';
import {
  HrAttendanceEntryPage,
  HrAttendanceRecordDetailPage,
  HrAttendanceRecordsPage,
} from '@/features/hr/pages/HrAttendancePages';
import { HrAttendanceExceptionsPage } from '@/features/hr/pages/HrAttendanceExceptionsPage';
import { HrAttendanceAuditPage as HrAttendanceLiveAuditPage } from '@/features/hr/pages/HrAttendanceAuditPage';
import {
  HrLeaveApprovalDetailPage,
  HrLeaveApprovalsPage,
  HrLeaveBalancesPage,
  HrLeaveCalendarPage,
  HrLeaveDashboardPage,
} from '@/features/hr/pages/HrLeavePages';
import {
  HrPayrollCalculatePage,
  HrPayrollDashboardPage,
  HrPayrollEmployeeDetailPage,
  HrPayrollFinalizePage,
  HrPayrollReviewPage,
  HrPayrollSynchronizePage,
} from '@/features/hr/pages/HrPayrollPages';
import {
  HrFormulaBuilderRealPage as HrFormulaBuilderPage,
  HrFormulaComparisonRealPage as HrFormulaComparisonPage,
  HrFormulaLibraryRealPage as HrFormulaLibraryPage,
  HrFormulaSimulationRealPage as HrFormulaSimulationPage,
} from '@/features/hr/pages/HrFormulaRealPages';
import { HrPolicyCatalogPage, HrPolicyEditorPage, HrPolicyHistoryPage } from '@/features/hr/pages/HrPolicyPages';
import { HrCalendarPage } from '@/features/hr/pages/HrCalendarPage';
import { HrCompensationPage } from '@/features/hr/pages/HrCompensationPage';
import {
  HrActivityPage,
  HrAiInsightsPage,
  HrImportExportPage,
  HrNotificationsPage,
  HrOvertimePage,
  HrReportsPage,
  HrWorkflowsPage,
  HrWorkflowInstancesPage,
  HrApprovalInboxPage,
  HrShiftManagementPage,
} from '@/features/hr/pages/HrOperationsPages';
import { DirectorPage } from '@/features/director/pages/DirectorPages';
import {
  AdminAccountsPage,
  AdminActivityPage,
  AdminDashboardPage,
  AdminOrganizationPage,
  AdminPermissionsPage,
  AdminSettingsPage,
} from '@/features/admin/pages/AdminPages';
import { ManagementWorkspaceGuard, PersonalWorkspaceGuard } from '@/app/guards/WorkspaceGuard';

const LoginPage=lazy(()=>import('@/features/authentication/pages/LoginPage').then((module)=>({default:module.LoginPage})));

export function AppRouter(){
  return <Suspense fallback={<LoadingState/>}><Routes>
    <Route path="/" element={<Navigate to="/login" replace/>}/>
    <Route path="/login" element={<LoginPage/>}/>
    <Route path="/forbidden" element={<PermissionDeniedState/>}/>
    <Route path="/unavailable" element={<UnavailableState/>}/>
    <Route path="/not-found" element={<NotFoundState/>}/>
    <Route element={<AuthGuard/>}>
      <Route path="/personal" element={<PersonalWorkspaceGuard/>}>
        <Route element={<EmployeeLayout/>}>
          <Route index element={<Navigate to="dashboard" replace/>}/>
          <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_self"><EmployeeDashboardPage/></RoutePermissionGuard>}/>
          <Route path="attendance" element={<RoutePermissionGuard permission="attendance.check"><EmployeeAttendancePage/></RoutePermissionGuard>}/>
          <Route path="attendance/history" element={<RoutePermissionGuard permission="attendance.view_self"><EmployeeAttendanceHistoryPage/></RoutePermissionGuard>}/>
          <Route path="attendance/log-processing" element={<RoutePermissionGuard permission="attendance.explain"><EmployeeAttendanceLogProcessingPage/></RoutePermissionGuard>}/>
          <Route path="attendance/verify" element={<RoutePermissionGuard permission="attendance.check"><EmployeeAttendanceVerificationPage/></RoutePermissionGuard>}/>
          <Route path="attendance/:recordId" element={<RoutePermissionGuard permission="attendance.view_self"><EmployeeAttendanceDetailPage/></RoutePermissionGuard>}/>
          <Route path="leave" element={<RoutePermissionGuard permission="leave.view_self"><EmployeeLeavePage/></RoutePermissionGuard>}/>
          <Route path="leave/balance" element={<RoutePermissionGuard permission="leave.view_self"><EmployeeLeaveBalancePage/></RoutePermissionGuard>}/>
          <Route path="leave/new" element={<RoutePermissionGuard permission="leave.submit"><EmployeeLeaveFormPage/></RoutePermissionGuard>}/>
          <Route path="leave/:requestId" element={<RoutePermissionGuard permission="leave.view_self"><EmployeeLeaveDetailPage/></RoutePermissionGuard>}/>
          <Route path="payslips" element={<RoutePermissionGuard permission="payslip.view_self"><EmployeePayslipsPage/></RoutePermissionGuard>}/>
          <Route path="payslips/:payslipId" element={<RoutePermissionGuard permission="payslip.view_self"><EmployeePayslipDetailPage/></RoutePermissionGuard>}/>
          <Route path="notifications" element={<EmployeeNotificationsPage/>}/>
          <Route path="profile" element={<RoutePermissionGuard permission="employee.view_self"><EmployeeProfilePage/></RoutePermissionGuard>}/>
          <Route path="shifts" element={<RoutePermissionGuard permission="shift_schedule.view"><EmployeeMyShiftPage/></RoutePermissionGuard>}/>
          <Route path="*" element={<NotFoundState/>}/>
        </Route>
      </Route>
      <Route path="/manage/manager" element={<ManagementWorkspaceGuard role="manager"/>}>
        <Route element={<ManagerLayout/>}>
          <Route index element={<Navigate to="dashboard" replace/>}/>
          <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_scope"><ManagerDashboardPage/></RoutePermissionGuard>}/>
          <Route path="team" element={<RoutePermissionGuard permission="employee.view_scope"><ManagerTeamPage/></RoutePermissionGuard>}/>
          <Route path="team/:employeeId" element={<RoutePermissionGuard permission="employee.view_scope"><ManagerTeamMemberPage/></RoutePermissionGuard>}/>
          <Route path="attendance" element={<RoutePermissionGuard permission="attendance.view_scope"><ManagerAttendancePage/></RoutePermissionGuard>}/>
          <Route path="attendance/exceptions" element={<RoutePermissionGuard permission="attendance.view_scope"><ManagerAttendanceExceptionsPage/></RoutePermissionGuard>}/>
          <Route path="approvals" element={<RoutePermissionGuard permission="leave.approve_manager"><ManagerApprovalsPage/></RoutePermissionGuard>}/>
          <Route path="approvals/:requestId" element={<RoutePermissionGuard permission="leave.approve_manager"><ManagerApprovalDetailPage/></RoutePermissionGuard>}/>
          <Route path="overtime" element={<RoutePermissionGuard permission="overtime.view_scope"><ManagerOvertimePage/></RoutePermissionGuard>}/>
          <Route path="overtime/new" element={<RoutePermissionGuard permission="overtime.create_for_report"><ManagerOvertimeCreatePage/></RoutePermissionGuard>}/>
          <Route path="reports" element={<RoutePermissionGuard permission="dashboard.view_scope"><ManagerReportsPage/></RoutePermissionGuard>}/>
          <Route path="notifications" element={<RoutePermissionGuard permission="notification.view_self"><ManagerNotificationsPage/></RoutePermissionGuard>}/>
          <Route path="profile" element={<RoutePermissionGuard permission="account.view_self"><ManagerProfilePage/></RoutePermissionGuard>}/>
          <Route path="shifts" element={<RoutePermissionGuard permission="shift_schedule.view"><ManagerShiftsPage/></RoutePermissionGuard>}/>
          <Route path="*" element={<NotFoundState/>}/>
        </Route>
      </Route>
      <Route path="/manage/hr" element={<ManagementWorkspaceGuard role="hr"/>}>
        <Route element={<HrLayout/>}>
          <Route index element={<Navigate to="dashboard" replace/>}/>
          <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_scope"><HrDashboardPage/></RoutePermissionGuard>}/>
          <Route path="employees" element={<RoutePermissionGuard permission="employee.view_scope"><HrEmployeesPage/></RoutePermissionGuard>}/>
          <Route path="employees/org-tree" element={<RoutePermissionGuard permission="employee.view_scope"><HrEmployeeTreePage/></RoutePermissionGuard>}/>
          <Route path="job-positions" element={<RoutePermissionGuard permission="job_position.view"><HrJobPositionsPage/></RoutePermissionGuard>}/>
          <Route path="employees/new" element={<RoutePermissionGuard permission="employee.update_fixed_fields"><HrCreateEmployeePage/></RoutePermissionGuard>}/>
          <Route path="employees/:employeeId" element={<RoutePermissionGuard permission="employee.view_scope"><HrEmployeeDetailPage/></RoutePermissionGuard>}/>
          <Route path="organization" element={<RoutePermissionGuard permission="organization.view"><HrOrganizationTreePage/></RoutePermissionGuard>}/>
          <Route path="organization/new" element={<RoutePermissionGuard permission="organization.create"><HrOrganizationCrudPage/></RoutePermissionGuard>}/>
          <Route path="organization/nodes/:nodeId" element={<RoutePermissionGuard permission="organization.view"><HrOrganizationNodePage/></RoutePermissionGuard>}/>
          <Route path="attendance" element={<RoutePermissionGuard permission="attendance.view_scope"><HrAttendanceEntryPage/></RoutePermissionGuard>}/>
          <Route path="attendance/records" element={<RoutePermissionGuard permission="attendance.view_scope"><HrAttendanceRecordsPage/></RoutePermissionGuard>}/>
          <Route path="attendance/records/:recordId" element={<RoutePermissionGuard permission="attendance.view_history"><HrAttendanceRecordDetailPage/></RoutePermissionGuard>}/>
          <Route path="attendance/exceptions" element={<RoutePermissionGuard permission="attendance.view_scope"><HrAttendanceExceptionsPage/></RoutePermissionGuard>}/>
          <Route path="attendance/adjustments" element={<RoutePermissionGuard permission="attendance.adjust"><Navigate to="/manage/hr/attendance/exceptions?view=adjustments" replace/></RoutePermissionGuard>}/>
          <Route path="attendance/periods" element={<RoutePermissionGuard permission="attendance.view_scope"><Navigate to="/manage/hr/attendance/records" replace/></RoutePermissionGuard>}/>
          <Route path="attendance/periods/:periodId/closing" element={<RoutePermissionGuard permission="attendance.close"><Navigate to="/manage/hr/attendance/records" replace/></RoutePermissionGuard>}/>
          <Route path="attendance/audit" element={<RoutePermissionGuard permission="attendance.view_audit"><HrAttendanceLiveAuditPage/></RoutePermissionGuard>}/>
          <Route path="leave" element={<RoutePermissionGuard permission="leave.view_scope"><HrLeaveDashboardPage/></RoutePermissionGuard>}/>
          <Route path="leave/approvals" element={<RoutePermissionGuard permission="leave.approve_hr"><HrLeaveApprovalsPage/></RoutePermissionGuard>}/>
          <Route path="leave/approvals/:requestId" element={<RoutePermissionGuard permission="leave.approve_hr"><HrLeaveApprovalDetailPage/></RoutePermissionGuard>}/>
          <Route path="leave/:requestId" element={<RoutePermissionGuard permission="leave.view_scope"><HrLeaveApprovalDetailPage/></RoutePermissionGuard>}/>
          <Route path="leave/balances" element={<RoutePermissionGuard permission="leave.manage_balance"><HrLeaveBalancesPage/></RoutePermissionGuard>}/>
          <Route path="leave/calendar" element={<RoutePermissionGuard permission="leave.view_scope"><HrLeaveCalendarPage/></RoutePermissionGuard>}/>
          <Route path="calendar" element={<RoutePermissionGuard permission="calendar.view"><HrCalendarPage/></RoutePermissionGuard>}/>
          <Route path="compensation" element={<RoutePermissionGuard permission="compensation.view"><HrCompensationPage/></RoutePermissionGuard>}/>
          <Route path="payroll" element={<RoutePermissionGuard permission="payroll.open"><HrPayrollDashboardPage/></RoutePermissionGuard>}/>
          <Route path="payroll/periods/:periodId/synchronize" element={<RoutePermissionGuard permission="payroll.synchronize"><HrPayrollSynchronizePage/></RoutePermissionGuard>}/>
          <Route path="payroll/periods/:periodId/calculate" element={<RoutePermissionGuard permission="payroll.calculate"><HrPayrollCalculatePage/></RoutePermissionGuard>}/>
          <Route path="payroll/periods/:periodId/review" element={<RoutePermissionGuard permission="payroll.review"><HrPayrollReviewPage/></RoutePermissionGuard>}/>
          <Route path="payroll/periods/:periodId/finalize" element={<RoutePermissionGuard permission="payroll.finalize"><HrPayrollFinalizePage/></RoutePermissionGuard>}/>
          <Route path="payroll/periods/:periodId/employees/:employeeId" element={<RoutePermissionGuard permission="payroll.review"><HrPayrollEmployeeDetailPage/></RoutePermissionGuard>}/>
          <Route path="payroll-formula" element={<Navigate to="/manage/hr/formulas" replace/>}/>
          <Route path="policies" element={<RoutePermissionGuard permission="policy.view"><HrPolicyCatalogPage/></RoutePermissionGuard>}/>
          <Route path="policies/new" element={<Navigate to="/manage/hr/policies" replace/>}/>
          <Route path="policies/:policyId" element={<RoutePermissionGuard permission="policy.view"><HrPolicyEditorPage/></RoutePermissionGuard>}/>
          <Route path="policies/:policyId/edit" element={<RoutePermissionGuard permission="policy.update_draft"><HrPolicyEditorPage/></RoutePermissionGuard>}/>
          <Route path="policies/:policyId/history" element={<RoutePermissionGuard permission="policy.view_history"><HrPolicyHistoryPage/></RoutePermissionGuard>}/>
          <Route path="formulas" element={<RoutePermissionGuard permission="formula.view"><HrFormulaLibraryPage/></RoutePermissionGuard>}/>
          <Route path="formulas/new" element={<RoutePermissionGuard permission="formula.create"><HrFormulaBuilderPage/></RoutePermissionGuard>}/>
          <Route path="formulas/:formulaId" element={<RoutePermissionGuard permission="formula.view"><HrFormulaBuilderPage/></RoutePermissionGuard>}/>
          <Route path="formulas/:formulaId/simulate" element={<RoutePermissionGuard permission="formula.simulate"><HrFormulaSimulationPage/></RoutePermissionGuard>}/>
          <Route path="formulas/:formulaId/compare" element={<RoutePermissionGuard permission="formula.view"><HrFormulaComparisonPage/></RoutePermissionGuard>}/>
          <Route path="overtime" element={<RoutePermissionGuard permission="overtime.view_scope"><HrOvertimePage/></RoutePermissionGuard>}/>
          <Route path="workflows" element={<RoutePermissionGuard permission="workflow.view"><HrWorkflowsPage/></RoutePermissionGuard>}/>
          <Route path="approvals" element={<RoutePermissionGuard permission="approval.view_inbox"><HrApprovalInboxPage/></RoutePermissionGuard>}/>
          <Route path="import-export" element={<RoutePermissionGuard permission="employee.import"><HrImportExportPage/></RoutePermissionGuard>}/>
          <Route path="imports" element={<RoutePermissionGuard permission="employee.import"><HrImportExportPage/></RoutePermissionGuard>}/>
          <Route path="imports/history" element={<RoutePermissionGuard permission="employee.import"><HrImportExportPage/></RoutePermissionGuard>}/>
          <Route path="imports/new/mapping" element={<RoutePermissionGuard permission="employee.import"><HrImportExportPage/></RoutePermissionGuard>}/>
          <Route path="imports/new/validation" element={<RoutePermissionGuard permission="employee.import"><HrImportExportPage/></RoutePermissionGuard>}/>
          <Route path="shifts" element={<RoutePermissionGuard permission="shift.view"><HrShiftManagementPage/></RoutePermissionGuard>}/>
          <Route path="workflows/:workflowId/edit" element={<RoutePermissionGuard permission="workflow.view"><HrWorkflowsPage/></RoutePermissionGuard>}/>
          <Route path="workflows/instances" element={<RoutePermissionGuard permission="workflow.view_instances"><HrWorkflowInstancesPage/></RoutePermissionGuard>}/>
          <Route path="workflows/:workflowId/simulate" element={<RoutePermissionGuard permission="workflow.view"><HrWorkflowsPage/></RoutePermissionGuard>}/>
          <Route path="shared" element={<RoutePermissionGuard permission="overtime.view_scope"><HrOvertimePage/></RoutePermissionGuard>}/>
          <Route path="reports" element={<RoutePermissionGuard permission="dashboard.view_scope"><HrReportsPage/></RoutePermissionGuard>}/>
          <Route path="ai-insights" element={<RoutePermissionGuard permission="dashboard.view_scope"><HrAiInsightsPage/></RoutePermissionGuard>}/>
          <Route path="notifications" element={<HrNotificationsPage/>}/>
          <Route path="activity" element={<RoutePermissionGuard permission="report.audit_view"><HrActivityPage/></RoutePermissionGuard>}/>
          <Route path="*" element={<NotFoundState/>}/>
        </Route>
      </Route>
      <Route path="/manage/director" element={<ManagementWorkspaceGuard role="director"/>}>
        <Route element={<DirectorLayout/>}>
          <Route index element={<Navigate to="dashboard" replace/>}/>
          <Route path="shifts" element={<RoutePermissionGuard permission="shift_schedule.view"><DirectorPage kind="shifts"/></RoutePermissionGuard>}/>
          {allRoutesForActor('director').map((route)=><Route key={route.slug} path={route.slug} element={<RoutePermissionGuard permission={route.permission === 'personal.read' ? 'account.view_self' : route.slug === 'payroll' ? 'payroll.view_summary' : 'dashboard.view_company'}><DirectorPage kind={route.slug as Parameters<typeof DirectorPage>[0]['kind']}/></RoutePermissionGuard>}/>)}
          <Route path="*" element={<NotFoundState/>}/>
        </Route>
      </Route>
      <Route path="/manage/admin" element={<ManagementWorkspaceGuard role="admin"/>}>
        <Route element={<AdminLayout/>}>
          <Route index element={<Navigate to="dashboard" replace/>}/>
          <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_technical"><AdminDashboardPage/></RoutePermissionGuard>}/>
          <Route path="accounts" element={<RoutePermissionGuard permission="access_context.view"><AdminAccountsPage/></RoutePermissionGuard>}/>
          <Route path="permissions" element={<RoutePermissionGuard permission="access_context.configure"><AdminPermissionsPage/></RoutePermissionGuard>}/>
          <Route path="organization" element={<RoutePermissionGuard permission="organization.view"><AdminOrganizationPage/></RoutePermissionGuard>}/>
          <Route path="organization/new" element={<RoutePermissionGuard permission="organization.create"><HrOrganizationCrudPage/></RoutePermissionGuard>}/>
          <Route path="settings" element={<RoutePermissionGuard permission="access_context.configure"><AdminSettingsPage/></RoutePermissionGuard>}/>
          <Route path="activity" element={<RoutePermissionGuard permission="iam.audit_view"><AdminActivityPage/></RoutePermissionGuard>}/>
          <Route path="*" element={<NotFoundState/>}/>
        </Route>
      </Route>
      <Route path="/employee/*" element={<Navigate to="/personal/dashboard" replace/>}/>
      <Route path="/manager/*" element={<Navigate to="/manage/manager/dashboard" replace/>}/>
      <Route path="/hr/*" element={<Navigate to="/manage/hr/dashboard" replace/>}/>
      <Route path="/director/*" element={<Navigate to="/manage/director/dashboard" replace/>}/>
      <Route path="/admin/*" element={<Navigate to="/manage/admin/dashboard" replace/>}/>
    </Route>
    <Route path="*" element={<NotFoundState/>}/>
  </Routes></Suspense>;
}
