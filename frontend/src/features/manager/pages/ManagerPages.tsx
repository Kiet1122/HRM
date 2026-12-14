import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import {
  BarChart3,
  CalendarDays,
  Check,
  ChevronLeft,
  ChevronRight,
  Clock3,
  Search,
  ShieldCheck,
  UserCheck,
  Users,
  X,
  XCircle,
} from 'lucide-react';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { MonthPicker } from '@/shared/components/ui/MonthPicker';

const leaveTypeLabels: Record<string, string> = {
  Annual: 'Phép năm',
  Marriage: 'Kết hôn',
  ChildMarriage: 'Con kết hôn',
  Bereavement: 'Tang chế',
  Sick: 'Ốm đau',
  Maternity: 'Thai sản',
  WorkInjury: 'Tai nạn lao động',
  Unpaid: 'Nghỉ không hưởng lương',
};

const labelLeaveType = (value: string) => leaveTypeLabels[value] ?? value;
import {
  useAttendanceExceptionDecision,
  useAttendanceExceptions,
  useApprovalInbox,
  useLeaveDecision,
  useManagerDashboard,
  useScopedAttendance,
  useScopedEmployee,
  useScopedEmployees,
  useScopedOvertimeRequests,
  useScopedLeaveRequest,
  useOwnEmployee,
} from '@/core/api/hooks';
import { ManagerHeading } from '../components/ManagerHeading';
import { apiRequest } from '@/core/api/http-client';
import { hrmApi, type CalendarShift, type CalendarShiftSchedule } from '@/core/api/hrm-api';
import { NotificationInbox } from '@/shared/components/notifications/NotificationInbox';

const Heading = ManagerHeading;

export function ManagerOvertimePage() {
  const navigate=useNavigate();
  const overtime = useScopedOvertimeRequests();
  const employees = useScopedEmployees();
  const names = new Map((employees.data?.items ?? []).map((item) => [item.id, item.displayName]));
  const items = overtime.data?.items ?? [];
  return <main className="page manager-page"><Heading title="Tăng ca" description="Theo dõi yêu cầu tăng ca của nhân viên cấp dưới trực tiếp." action={<div className="flex gap-2"><button className="btn secondary" onClick={() => void overtime.refetch()} disabled={overtime.isFetching}>{overtime.isFetching ? 'Đang cập nhật…' : 'Làm mới'}</button><button className="btn primary" onClick={()=>navigate('/manage/manager/overtime/new')}>Tạo yêu cầu mới</button></div>}/><section className="card">{overtime.isError?<div className="empty-state-box"><h2>Không thể tải yêu cầu tăng ca</h2><p>{overtime.error instanceof Error?overtime.error.message:'Vui lòng thử lại.'}</p><button className="btn secondary mt-4" onClick={()=>void overtime.refetch()}>Thử lại</button></div>:overtime.isLoading?<div className="loading-state">Đang tải yêu cầu tăng ca…</div>:items.length===0?<div className="empty-state-box"><h2>Chưa có yêu cầu tăng ca</h2><p>Tạo yêu cầu mới cho nhân viên cấp dưới trực tiếp.</p></div>:<div className="personal-list">{items.map(item=><div key={`${item.requesterId}-${item.date}`}><span><strong>{names.get(item.requesterId) ?? item.requesterId} · {item.date} · {item.hours} giờ</strong><small>Yêu cầu tăng ca của direct report</small></span><StatusBadge status={item.status}/></div>)}</div>}</section></main>;
}

export function ManagerOvertimeCreatePage() {
  const employees = useScopedEmployees();
  const [employeeId,setEmployeeId]=useState(''); const [date,setDate]=useState(new Date().toISOString().slice(0,10)); const [start,setStart]=useState('18:00'); const [end,setEnd]=useState('20:00'); const [hours,setHours]=useState('2'); const [reason,setReason]=useState(''); const [saved,setSaved]=useState(false); const [error,setError]=useState('');
  const submit=async()=>{setError(''); if(!employeeId){setError('Vui lòng chọn nhân viên cấp dưới trực tiếp.');return;} try{await apiRequest('/overtime/requests',{method:'POST',body:{employeeId,date,start,end,hours:Number(hours),reason}});setSaved(true);setReason('');toast.success('Đã gửi yêu cầu tăng ca cho Nhân sự')}catch(e){setError(e instanceof Error?e.message:'Không thể lưu yêu cầu')}};
  const options=employees.data?.items??[];
  return <main className="page manager-page"><Heading title="Tạo yêu cầu tăng ca" description="Manager tạo yêu cầu cho nhân viên cấp dưới trực tiếp và gửi HR duyệt."/><section className="card"><div className="form-grid"><label className="field full">Nhân viên cấp dưới *<select value={employeeId} onChange={e=>setEmployeeId(e.target.value)}><option value="">Chọn nhân viên</option>{options.map(item=><option key={item.id} value={item.id}>{item.displayName} · {item.employeeNumber}</option>)}</select></label><label className="field">Ngày tăng ca<input type="date" value={date} onChange={e=>setDate(e.target.value)}/></label><label className="field">Số giờ<input type="number" min="0.5" step="0.5" value={hours} onChange={e=>setHours(e.target.value)}/></label><label className="field">Giờ bắt đầu<input type="time" value={start} onChange={e=>setStart(e.target.value)}/></label><label className="field">Giờ kết thúc<input type="time" value={end} onChange={e=>setEnd(e.target.value)}/></label><label className="field full">Lý do<textarea rows={4} required value={reason} onChange={e=>setReason(e.target.value)} placeholder="Nhập lý do tăng ca"/></label></div>{error&&<div className="inline-alert danger">{error}</div>}{saved&&<div className="inline-alert success">Yêu cầu đã được lưu vào HRM API.</div>}<button className="btn primary" disabled={!employeeId||!reason.trim()||employees.isLoading} onClick={submit}>Gửi Nhân sự phê duyệt</button></section></main>;
}

/* -------------------------------------------------------------------------- */
/* 1. MANAGER DASHBOARD PAGE                                                  */
/* -------------------------------------------------------------------------- */
export function ManagerDashboardPage() {
  const navigate = useNavigate();
  const dashboard = useManagerDashboard();
  const metrics = dashboard.data?.metrics ?? [];
  const metric = (code: string) => metrics.find((item) => item.metricCode === code);
  const leaveQueue = metric('PendingLeaveRequests');
  const exceptions = metric('OpenAttendanceExceptions');
  const displayMetric = (code: string, suffix = '') => {
    const item = metric(code);
    if (!item || item.value === null || item.suppressionReason) return '—';
    return `${item.value.toLocaleString('vi-VN')}${suffix}`;
  };
  const suppressionText = (code: string) => {
    const reason = metric(code)?.suppressionReason;
    return reason === 'SOURCE_NOT_READY' ? 'Nguồn dữ liệu chưa sẵn sàng' : reason === 'MINIMUM_COHORT' ? 'Ẩn theo quy tắc riêng tư' : reason ? 'Không khả dụng trong phạm vi' : 'Dữ liệu từ HRM API';
  };

  return (
    <main className="page manager-page manager-dashboard-page">
      <Heading title="Bảng điều khiển đội ngũ" description="Tổng quan chỉ số vận hành và hàng đợi tác vụ trong phạm vi cấp dưới trực tiếp." action={<button type="button" className="btn secondary" onClick={() => void dashboard.refetch()} disabled={dashboard.isFetching}>{dashboard.isFetching ? 'Đang cập nhật…' : 'Làm mới'}</button>} />

      {dashboard.isLoading && <section className="card"><div className="loading-state">Đang tải dữ liệu dashboard…</div></section>}
      {dashboard.isError && <section className="card"><div className="inline-alert danger">Không thể tải dashboard Manager. {dashboard.error instanceof Error ? dashboard.error.message : 'Hãy thử lại.'}</div><button type="button" className="btn secondary mt-4" onClick={() => void dashboard.refetch()}>Thử lại</button></section>}
      {!dashboard.isLoading && !dashboard.isError && !dashboard.data && <section className="card"><div className="empty-state-box"><h2>Chưa có dữ liệu dashboard</h2><p>API chưa trả về dữ liệu trong phạm vi hiện hành.</p></div></section>}

      {/* KPI Cards Grid */}
      <section className="manager-kpi-grid" aria-label="Chỉ số đội ngũ">
        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap primary">
            <Users className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Nhân viên đang làm</span>
            <strong className="kpi-value">{displayMetric('ActiveHeadcount', ' người')}</strong>
            <small className="kpi-subtext">{suppressionText('ActiveHeadcount')}</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap success">
            <UserCheck className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Tỷ lệ hiện diện</span>
            <strong className="kpi-value success">{displayMetric('AttendancePresenceRate', '%')}</strong>
            <small className="kpi-subtext">{suppressionText('AttendancePresenceRate')}</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap warning">
            <Clock3 className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Đơn nghỉ chờ duyệt</span>
            <strong className="kpi-value warning">{displayMetric('PendingLeaveRequests', ' đơn')}</strong>
            <small className="kpi-subtext">{suppressionText('PendingLeaveRequests')}</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap primary">
            <Clock3 className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Tăng ca đã duyệt</span>
            <strong className="kpi-value primary">{displayMetric('ApprovedOvertimeHours', ' giờ')}</strong>
            <small className="kpi-subtext">{suppressionText('ApprovedOvertimeHours')}</small>
          </div>
        </article>
      </section>

      {/* Main Dashboard Layout */}
      <section className="manager-dashboard-layout">
        {/* Left: Pending Priority Tasks */}
        <article className="card manager-card">
          <div className="card-head">
            <div>
              <h2>Hàng đợi tác vụ cần xử lý</h2>
              <p>Danh sách công việc cần xét duyệt thuộc thẩm quyền quản lý</p>
            </div>
          </div>

          <div className="task-priority-list">
            <button
              type="button"
              className="task-item-btn"
              onClick={() => navigate('/manage/manager/approvals')}
            >
              <div className="task-index-badge p1">1</div>
              <div className="task-meta">
                <strong>{displayMetric('PendingLeaveRequests', ' yêu cầu xin nghỉ phép')}</strong>
                <small>{leaveQueue?.value ? 'Yêu cầu đang chờ API trả về để duyệt' : 'Không có yêu cầu chờ duyệt'}</small>
              </div>
              <span className="task-action-tag">Duyệt ngay</span>
              <ChevronRight className="w-4 h-4 text-slate-400" />
            </button>

            <button
              type="button"
              className="task-item-btn"
              onClick={() => navigate('/manage/manager/attendance/exceptions')}
            >
              <div className="task-index-badge p2">2</div>
              <div className="task-meta">
                <strong>{displayMetric('OpenAttendanceExceptions', ' ngoại lệ chấm công')}</strong>
                <small>{exceptions?.value ? 'Cần quản lý xác nhận trong API' : 'Không có ngoại lệ cần xử lý'}</small>
              </div>
              <span className="task-action-tag">Xác nhận</span>
              <ChevronRight className="w-4 h-4 text-slate-400" />
            </button>

            <button
              type="button"
              className="task-item-btn"
              onClick={() => navigate('/manage/manager/team')}
            >
              <div className="task-index-badge p3">3</div>
              <div className="task-meta">
                <strong>Danh sách thành viên</strong>
                <small>{displayMetric('ActiveHeadcount', ' nhân sự trong phạm vi quản lý')}</small>
              </div>
              <span className="task-action-tag">Xem đội ngũ</span>
              <ChevronRight className="w-4 h-4 text-slate-400" />
            </button>
          </div>
        </article>

      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 2. MANAGER TEAM PAGE                                                       */
/* -------------------------------------------------------------------------- */
export function ManagerTeamPage() {
  const [query, setQuery] = useState('');
  const navigate = useNavigate();
  const employees = useScopedEmployees();

  const apiItems = employees.data?.items;
  const rows = (apiItems ?? []).map((item) => ({
    id: item.id,
    employeeNumber: item.employeeNumber,
    displayName: item.displayName,
    jobTitle: item.jobTitle,
    employmentStatus: item.employmentStatus,
  }));

  const filtered = rows.filter((row) => {
    const needle = query.toLowerCase().trim();
    return [row.employeeNumber, row.displayName, row.jobTitle]
      .some((value) => String(value ?? '').toLowerCase().includes(needle));
  });

  return (
    <main className="page manager-page">
      <Heading
        title="Thành viên trong phạm vi"
        description="Danh sách nhân sự thuộc phạm vi quản lý trực tiếp và cây bộ phận được phân công."
      />

      {/* Filter and Search Bar */}
      <section className="card manager-filter-card">
        <div className="filter-search-box">
          <Search className="search-icon w-4 h-4" />
          <input
            type="text"
            className="search-input"
            placeholder="Tìm thành viên theo tên, chức danh, mã nhân viên..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
          {query && (
            <button type="button" className="search-clear-btn" onClick={() => setQuery('')}>
              <X className="w-4 h-4" />
            </button>
          )}
        </div>
      </section>

      {/* Team Members List */}
      <section className="card manager-table-card">
        <div className="table-responsive-wrap">
          <table className="manager-data-table">
            <thead>
              <tr>
                <th>Mã NV / Thành viên</th>
                <th>Chức danh công việc</th>
                <th>Trạng thái làm việc</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {filtered.length === 0 ? (
                <tr>
                  <td colSpan={4} className="text-center py-8 text-slate-500">
                    Không tìm thấy thành viên nào phù hợp với từ khóa tìm kiếm.
                  </td>
                </tr>
              ) : (
                filtered.map(({ id, employeeNumber, displayName, jobTitle, employmentStatus }) => (
                  <tr
                    key={id}
                    className="cursor-pointer hover:bg-slate-50"
                    onClick={() => navigate(`/manage/manager/team/${id}`)}
                  >
                    <td>
                      <div className="person-cell-item">
                        <div className="avatar-circle-sm">
                          {String(displayName)
                            .split(' ')
                            .slice(-2)
                            .map((part) => part[0])
                            .join('')}
                        </div>
                        <div>
                          <strong className="person-name">{displayName}</strong>
                          <span className="person-id">{employeeNumber || 'Chưa có mã nhân viên'}</span>
                        </div>
                      </div>
                    </td>
                    <td>{jobTitle}</td>
                    <td>
                      <StatusBadge status={String(employmentStatus)} />
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn-view-member"
                        onClick={(e) => {
                          e.stopPropagation();
                          navigate(`/manage/manager/team/${id}`);
                        }}
                      >
                        <span>Hồ sơ</span>
                        <ChevronRight className="w-4 h-4" />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 3. MANAGER TEAM MEMBER DETAIL PAGE                                         */
/* -------------------------------------------------------------------------- */
export function ManagerTeamMemberPage() {
  const { employeeId } = useParams();
  const result = useScopedEmployee(employeeId);
  const currentMonth = new Date().toISOString().slice(0, 7);
  const [year, month] = currentMonth.split('-').map(Number);
  const attendance = useScopedAttendance(
    `${currentMonth}-01`,
    new Date(Date.UTC(year, month, 0)).toISOString().slice(0, 10),
    employeeId,
  );
  const employee = result.data;

  if (result.isLoading) {
    return <main className="page manager-page"><Heading title="Chi tiết thành viên" description="Đang tải dữ liệu nhân viên..." /></main>;
  }

  if (!employee) {
    return <main className="page manager-page"><Heading title="Không thể mở hồ sơ" description="Nhân viên không tồn tại hoặc nằm ngoài phạm vi quản lý trực tiếp." action={<Link to="/manage/manager/team" className="btn-back-link"><ChevronLeft className="w-4 h-4" /><span>Danh sách đội ngũ</span></Link>} /></main>;
  }

  const displayName = employee.displayName;
  const jobTitle = employee.jobTitle || 'Chưa phân công chức vụ';
  const employmentStatus = employee.employmentStatus;
  const employeeNumber = employee.employeeNumber;
  const workEmail = employee.workEmail ?? '—';
  const workLocation = employee.organizationName ?? employee.workLocation ?? '—';
  const monthlyRecords = attendance.data?.items ?? [];
  const checkedInDays = monthlyRecords.filter((record) => Boolean(record.checkInAt)).length;

  const initials = displayName
    .split(' ')
    .slice(-2)
    .map((part) => part[0])
    .join('')
    .toUpperCase();

  return (
    <main className="page manager-page">
      <Heading
        title={`Chi tiết thành viên: ${displayName}`}
        description={`Hồ sơ công việc của mã ${employeeNumber} trong phạm vi quản lý.`}
        action={
          <Link to="/manage/manager/team" className="btn-back-link">
            <ChevronLeft className="w-4 h-4" />
            <span>Danh sách đội ngũ</span>
          </Link>
        }
      />

      <div className="manager-two-column-layout">
        {/* Profile Info Card */}
        <section className="card manager-card">
          <div className="member-profile-header">
            <div className="avatar-circle-lg">{initials}</div>
            <div className="member-identity">
              <h2>{displayName}</h2>
              <p className="member-role">{jobTitle}</p>
              <StatusBadge status={employmentStatus} />
            </div>
          </div>

          <div className="member-info-fields">
            <div className="info-row">
              <span className="label">Mã nhân viên</span>
              <strong className="val text-primary">{employeeNumber}</strong>
            </div>
            <div className="info-row">
              <span className="label">Mối quan hệ</span>
              <strong className="val">Cấp dưới trực tiếp</strong>
            </div>
            <div className="info-row">
              <span className="label">Email công việc</span>
              <strong className="val">{workEmail}</strong>
            </div>
            <div className="info-row">
              <span className="label">Phòng ban / Đơn vị</span>
              <strong className="val">{workLocation}</strong>
            </div>
          </div>
        </section>

        {/* Activity Summary Card */}
        <section className="card manager-card">
          <div className="card-head">
            <div>
              <span className="eyebrow">TÓM TẮT CHẤM CÔNG {currentMonth.split('-').reverse().join('/')}</span>
              <h2>Tình trạng làm việc</h2>
            </div>
          </div>

          <div className="summary-boxes-grid">
            <div className="summary-box">
              <span className="box-label">Hiện diện tháng này</span>
              <strong className="box-val">{attendance.isLoading ? 'Đang tải...' : `${checkedInDays} / ${monthlyRecords.length} bản ghi`}</strong>
            </div>
            <div className="summary-box">
              <span className="box-label">Ngoại lệ đi muộn</span>
              <strong className="box-val">{attendance.isLoading ? '—' : `${monthlyRecords.filter((record) => record.lateMinutes > 0).length} bản ghi`}</strong>
            </div>
          </div>

          <div className="manager-security-banner mt-4">
            <ShieldCheck className="w-4 h-4 text-slate-500 flex-shrink-0" />
            <span>Thông tin thu nhập và lý do cá nhân được ẩn theo chính sách bảo mật HRM.</span>
          </div>
        </section>
      </div>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 4. MANAGER ATTENDANCE PAGE                                                 */
/* -------------------------------------------------------------------------- */
export function ManagerAttendancePage() {
  const [selectedMonth, setSelectedMonth] = useState(() => new Date().toISOString().slice(0, 7));
  const [selectedYear, selectedMonthNumber] = selectedMonth.split('-').map(Number);
  const fromDate = `${selectedMonth}-01`;
  const toDate = new Date(Date.UTC(selectedYear, selectedMonthNumber, 0)).toISOString().slice(0, 10);
  const attendance = useScopedAttendance(fromDate, toDate);
  const employees = useScopedEmployees();
  const exceptions = useAttendanceExceptions();
  const decision = useAttendanceExceptionDecision();

  const people = new Map((employees.data?.items ?? []).map((item) => [item.id, item]));
  const exceptionByRecord = new Map((exceptions.data?.items ?? []).map((item) => [item.recordId, item]));
  const rows = attendance.data?.items ?? [];

  const confirm = async (recordId: string) => {
    const item = exceptionByRecord.get(recordId);
    if (!item) return;
    try {
      await decision.mutateAsync([item.id, item.version, 'Confirm', 'Đã đối chiếu giải trình']);
      toast.success('Đã xác nhận ngoại lệ chấm công');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể xác nhận ngoại lệ');
    }
  };

  return (
    <main className="page manager-page">
      <Heading
        title="Chấm công đội ngũ"
        description="Theo dõi giờ vào ca và xác nhận ngoại lệ chấm công của thành viên trong phạm vi."
      />

      <section className="card manager-table-card">
        <div className="card-head px-6 pt-5 pb-3 border-b border-slate-200">
          <div>
            <h2>Tình trạng chấm công tháng {selectedMonth.split('-').reverse().join('/')}</h2>
            <p>Dữ liệu tổng hợp {fromDate}–{toDate} · Dữ liệu HRM API</p>
          </div>
          <StatusBadge status={attendance.isFetching ? 'Đang cập nhật' : 'Sẵn sàng'} />
        </div>

        <div className="px-6 py-4 border-b border-slate-200">
          <label className="text-xs font-semibold text-slate-600" htmlFor="manager-attendance-month">Tháng công</label>
          <MonthPicker id="manager-attendance-month" value={selectedMonth} onValueChange={setSelectedMonth} className="mt-1" />
        </div>

        <div className="table-responsive-wrap">
          <table className="manager-data-table">
            <thead>
              <tr>
                <th>Thành viên</th>
                <th>Ngày làm việc</th>
                <th>Giờ vào ca</th>
                <th>Trạng thái chấm công</th>
                <th>Hành động xử lý</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((record) => {
                    const exception = exceptionByRecord.get(record.id);
                    return (
                      <tr key={record.id}>
                        <td>
                          {(() => {
                            const person = people.get(record.employeeId);
                            const displayName = record.employeeName ?? person?.displayName;
                            const employeeNumber = record.employeeNumber ?? person?.employeeNumber;
                            if (displayName) {
                              return <div className="person-cell-item"><div className="avatar-circle-sm">{displayName.split(' ').slice(-2).map((part) => part[0]).join('').toUpperCase()}</div><div><strong className="person-name">{displayName}</strong><span className="person-id">{employeeNumber ?? 'Chưa có mã nhân viên'}</span></div></div>;
                            }
                            return <div><strong className="person-name">Không xác định</strong><span className="person-id">Mã nội bộ: {record.employeeId}</span></div>;
                          })()}
                        </td>
                        <td>{new Date(`${record.businessDate}T00:00:00`).toLocaleDateString('vi-VN')}</td>
                        <td>
                          {record.checkInAt
                            ? new Date(record.checkInAt).toLocaleTimeString('vi-VN', {
                                hour: '2-digit',
                                minute: '2-digit',
                              })
                            : '—'}
                        </td>
                        <td>
                          <StatusBadge status={exception?.reviewState ?? record.state} />
                        </td>
                        <td>
                          {exception?.reviewState === 'Explained' ? (
                            <button
                              type="button"
                              className="btn compact secondary"
                              disabled={decision.isPending}
                              onClick={() => confirm(record.id)}
                            >
                              Xác nhận giải trình
                            </button>
                          ) : (
                            '—'
                          )}
                        </td>
                      </tr>
                    );
                  })}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 5. MANAGER APPROVALS PAGE                                                  */
/* -------------------------------------------------------------------------- */
export function ManagerApprovalsPage() {
  const navigate = useNavigate();
  const queue = useApprovalInbox();
  const employees = useScopedEmployees();
  const names = new Map((employees.data?.items ?? []).map((item) => [item.id, item.displayName]));

  const rows = (queue.data?.items ?? [])
    .filter((item) => item.sourceType === 'Leave' && item.stage === 'ManagerReview')
    .map((item) => [
      item.sourceId,
      names.get(item.requesterEmployeeId) ?? item.requesterEmployeeId,
      item.isOverdue ? 'Quá hạn xử lý' : `Hạn xử lý ${new Date(item.dueAtUtc).toLocaleDateString('vi-VN')}`,
      item.taskStatus,
    ]);

  return (
    <main className="page manager-page">
      <Heading
        title="Hàng đợi duyệt nghỉ phép"
        description="Danh sách yêu cầu nghỉ phép chờ Quản lý duyệt từ các cấp dưới trực tiếp."
      />

      <section className="manager-approvals-container">
        {queue.isError && (
          <div className="inline-alert danger mb-4">
            Không thể tải hàng đợi phê duyệt.{' '}
            <button type="button" className="btn compact secondary" onClick={() => void queue.refetch()}>Thử lại</button>
          </div>
        )}
        {queue.isLoading && <div className="card loading-state">Đang tải hàng đợi phê duyệt…</div>}
        {rows.length === 0 ? (
          <div className="card empty-state-box text-center py-10">
            <CalendarDays className="w-10 h-10 text-slate-400 mx-auto mb-3" />
            <h2 className="text-base font-bold text-slate-800">Không có đơn xin nghỉ phép nào chờ duyệt</h2>
            <p className="text-xs text-slate-500 mt-1">
              Tất cả các yêu cầu xin nghỉ phép của cấp dưới trực tiếp đã được xử lý.
            </p>
          </div>
        ) : (
          <div className="approvals-grid">
            {rows.map(([id, name, date, status]) => (
              <article
                key={id}
                className="card manager-approval-card cursor-pointer"
                onClick={() =>
                  navigate(`/manage/manager/approvals/${id}`)
                }
              >
                <div className="approval-card-main">
                  <div className="approval-icon-box">
                    <CalendarDays className="w-5 h-5 text-primary" />
                  </div>
                  <div className="approval-meta">
                    <div className="meta-top-row">
                      <strong className="requester-name">{name}</strong>
                      <span className="request-id-tag">{id}</span>
                    </div>
                    <p className="request-dates-text">Thời gian xin nghỉ: {date}</p>
                  </div>
                </div>

                <div className="approval-card-action">
                  <StatusBadge status={String(status)} />
                  <span className="btn-review-link">
                    <span>Xem xét</span>
                    <ChevronRight className="w-4 h-4" />
                  </span>
                </div>
              </article>
            ))}
          </div>
        )}
      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 6. MANAGER APPROVAL DETAIL PAGE                                            */
/* -------------------------------------------------------------------------- */
export function ManagerApprovalDetailPage() {
  const { requestId } = useParams();
  const [dialog, setDialog] = useState<'approve' | 'reject' | null>(null);
  const [comment, setComment] = useState('');

  const request = useScopedLeaveRequest(requestId);
  const mutation = useLeaveDecision('manager');
  const item = request.data;

  const allowed = item?.status === 'Submitted';

  if (request.isLoading) {
    return <main className="page manager-page"><Heading title="Xem xét đơn xin nghỉ phép" description="Đang tải yêu cầu..." /></main>;
  }

  if (!item) {
    return <main className="page manager-page"><Heading title="Không thể mở yêu cầu" description="Yêu cầu không tồn tại hoặc không thuộc phạm vi quản lý trực tiếp." action={<Link to="/manage/manager/approvals" className="btn-back-link"><ChevronLeft className="w-4 h-4" /><span>Hàng đợi duyệt</span></Link>} /></main>;
  }

  const commit = async () => {
    if (!dialog) return;
    if (!item) return;
    if (dialog === 'reject' && !comment.trim()) {
      toast.error('Vui lòng nhập lý do từ chối.');
      return;
    }
    try {
      await mutation.mutateAsync({
        requestId: item.id,
        version: item.version,
        action: dialog === 'approve' ? 'Approve' : 'Reject',
        comment,
      });
      setDialog(null);
      toast.success(dialog === 'approve' ? 'Đã phê duyệt. Đơn đã được chuyển đến HR xử lý bước cuối.' : 'Đã từ chối yêu cầu');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể lưu quyết định');
    }
  };

  return (
    <main className="page manager-page">
      <Heading
        title="Xem xét đơn xin nghỉ phép"
        description={`Chi tiết mã yêu cầu ${item.id} · Cấp dưới trực tiếp.`}
        action={
          <Link to="/manage/manager/approvals" className="btn-back-link">
            <ChevronLeft className="w-4 h-4" />
          </Link>
        }
      />

      <div className="manager-two-column-layout">
        <article className="card manager-card">
          <div className="card-head">
            <div>
              <h2>{item.employeeId}</h2>
              <p>
                {`${new Date(`${item.startDate}T00:00:00`).toLocaleDateString('vi-VN')} – ${new Date(`${item.endDate}T00:00:00`).toLocaleDateString('vi-VN')} · ${item.quantity} ngày`}
              </p>
            </div>
            <StatusBadge status={item.status} />
          </div>

          {!allowed && item.status === 'ManagerApproved' && (
            <div className="manager-alert-banner success">
              <Check className="w-4 h-4 flex-shrink-0" />
              <div>
                <strong>Quản lý đã duyệt</strong>
                <p>Đơn đã được chuyển đến HR xử lý bước cuối.</p>
              </div>
            </div>
          )}

          {!allowed && item.status !== 'ManagerApproved' && (
            <div className="manager-alert-banner warning">
              <XCircle className="w-4 h-4 flex-shrink-0" />
              <div>
                <strong>Không thể phê duyệt</strong>
                <p>Yêu cầu không ở trạng thái chờ Manager duyệt hoặc vi phạm chính sách phân quyền.</p>
              </div>
            </div>
          )}

          <div className="request-details-summary">
            <div className="detail-cell">
              <span className="cell-title">Loại phép xin nghỉ</span>
              <strong className="cell-val">{labelLeaveType(item.leaveType)}</strong>
            </div>
            <div className="detail-cell">
              <span className="cell-title">Lý do riêng tư</span>
              <strong className="cell-val">
                {item.reason ?? 'Chỉ Nhân sự và nhân viên gửi đơn được xem'}
              </strong>
            </div>
          </div>

          <div className="approval-actions-bar">
            <button
              type="button"
              className="btn secondary"
              disabled={!allowed || mutation.isPending}
              onClick={() => setDialog('reject')}
            >
              <X className="w-4 h-4" />
              <span>Từ chối</span>
            </button>
            <button
              type="button"
              className="btn primary"
              disabled={!allowed || mutation.isPending}
              onClick={() => setDialog('approve')}
            >
              <Check className="w-4 h-4" />
              <span>Phê duyệt</span>
            </button>
          </div>
        </article>

        <aside className="card manager-card">
          <span className="eyebrow">DÒNG THỜI GIAN</span>
          <h2>Lịch sử yêu cầu</h2>
          <div className="timeline-list">
            <div className="timeline-item">
              <span className="timeline-dot" />
              <div className="timeline-meta flex min-w-0 flex-col gap-1">
                <strong className="block leading-5">Nhân viên đã gửi yêu cầu</strong>
                <small className="block leading-5 text-slate-500">Đã ghi nhận trên hệ thống HRM</small>
              </div>
            </div>
            {item.decisions.map((decision, index) => {
              const isApproved = decision.action === 'Approve';
              const isRejected = decision.action === 'Reject';
              const stageLabel = decision.stage === 'Manager' ? 'Quản lý' : 'HR';
              const actionLabel = isApproved ? 'đã duyệt' : isRejected ? 'đã từ chối' : 'yêu cầu bổ sung thông tin';
              return (
                <div className="timeline-item" key={`${decision.stage}-${decision.decidedAt}-${index}`}>
                  <span className="timeline-dot" />
                  <div className="timeline-meta flex min-w-0 flex-col gap-1">
                    <strong className="block leading-5">{stageLabel} {actionLabel}</strong>
                    <small className="block leading-5 text-slate-500">
                      {decision.comment || 'Đã ghi nhận trên hệ thống HRM'} · {new Date(decision.decidedAt).toLocaleString('vi-VN')}
                    </small>
                  </div>
                </div>
              );
            })}
          </div>
        </aside>
      </div>

      {dialog && (
        <div className="modal-backdrop">
          <div className="modal manager-modal" role="dialog" aria-modal="true">
            <h2>{dialog === 'approve' ? 'Xác nhận phê duyệt' : 'Xác nhận từ chối'}</h2>
            <p>
              {dialog === 'approve'
                ? 'Đơn xin nghỉ phép sẽ được phê duyệt và chuyển tới Bộ phận HR xử lý chốt số dư.'
                : 'Từ chối đơn xin nghỉ phép này của nhân viên.'}
            </p>
            <label className="field">
              <span>Ghi chú phản hồi</span>
              <textarea
                rows={3}
                className="form-textarea"
                value={comment}
                onChange={(event) => setComment(event.target.value)}
                placeholder={dialog === 'reject' ? 'Nhập lý do từ chối (bắt buộc)...' : 'Ghi chú thêm (tùy chọn)...'}
              />
            </label>
            <div className="modal-actions">
              <button type="button" className="btn secondary" onClick={() => setDialog(null)}>
                Hủy
              </button>
              <button type="button" className="btn primary" disabled={mutation.isPending || (dialog === 'reject' && !comment.trim())} onClick={commit}>
                {mutation.isPending ? 'Đang lưu...' : 'Xác nhận'}
              </button>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 7. MANAGER REPORTS PAGE                                                    */
/* -------------------------------------------------------------------------- */
export function ManagerReportsPage() {
  const dashboard = useManagerDashboard();
  const metric = (code: string) => dashboard.data?.metrics.find((item) => item.metricCode === code);
  const value = (code: string, suffix = '') => {
    const item = metric(code);
    return !item || item.value === null || item.suppressionReason ? '—' : `${item.value.toLocaleString('vi-VN')}${suffix}`;
  };
  return (
    <main className="page manager-page">
      <Heading
        title="Báo cáo đội ngũ"
        description="Tổng hợp chỉ số hiện diện và nghỉ phép của nhân sự thuộc phạm vi quản lý."
        action={<button type="button" className="btn secondary" onClick={() => void dashboard.refetch()} disabled={dashboard.isFetching}>{dashboard.isFetching ? 'Đang cập nhật…' : 'Làm mới'}</button>}
      />

      {dashboard.isError && <div className="inline-alert danger">Không thể tải số liệu báo cáo. <button type="button" className="btn compact secondary" onClick={() => void dashboard.refetch()}>Thử lại</button></div>}

      <section className="manager-kpi-grid">
        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap primary">
            <BarChart3 className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Tỷ lệ hiện diện</span>
            <strong className="kpi-value primary">{value('AttendancePresenceRate', '%')}</strong>
            <small className="kpi-subtext">Dữ liệu hiện diện từ dashboard API</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap warning">
            <Clock3 className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Ngoại lệ đang mở</span>
            <strong className="kpi-value warning">{value('OpenAttendanceExceptions', ' lượt')}</strong>
            <small className="kpi-subtext">Ngoại lệ mở trong phạm vi</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap success">
            <CalendarDays className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Đơn nghỉ đang chờ</span>
            <strong className="kpi-value success">{value('PendingLeaveRequests', ' đơn')}</strong>
            <small className="kpi-subtext">Đơn nghỉ đang chờ xử lý</small>
          </div>
        </article>
      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 8. MANAGER NOTIFICATIONS PAGE                                              */
/* -------------------------------------------------------------------------- */
export function ManagerNotificationsPage() {
  return <NotificationInbox title="Thông báo quản lý" description="Các yêu cầu cần bạn xử lý và cập nhật thuộc phạm vi quản lý trực tiếp." audienceActor="Manager"/>;
}

/* -------------------------------------------------------------------------- */
/* 9. MANAGER TEAM SHIFTS PAGE                                                */
/* -------------------------------------------------------------------------- */
export function ManagerShiftsPage() {
  const employees = useScopedEmployees();
  const [businessDate, setBusinessDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [shifts, setShifts] = useState<CalendarShift[]>([]);
  const [schedules, setSchedules] = useState<Record<string, CalendarShiftSchedule | null>>({});
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const load = async () => {
    if (!employees.data?.items) return;
    setLoading(true);
    setError('');
    try {
      const shiftResult = await hrmApi.calendarShifts();
      const resolved = await Promise.all(employees.data.items.map(async (employee) => {
        try {
          return [employee.id, await hrmApi.resolveEmployeeShiftSchedule(employee.id, businessDate)] as const;
        } catch {
          return [employee.id, null] as const;
        }
      }));
      setShifts(shiftResult.items);
      setSchedules(Object.fromEntries(resolved));
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Không tải được lịch ca của đội ngũ.');
      setSchedules({});
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, [employees.data?.items, businessDate]);

  const shiftByVersionId = useMemo(() => {
    const result = new Map<string, { name: string; start: string; end: string; overnight: boolean }>();
    shifts.forEach((shift) => shift.versions.forEach((version) => result.set(version.id, {
      name: shift.name,
      start: version.startLocalTime,
      end: version.endLocalTime,
      overnight: version.endDayOffset > 0,
    })));
    return result;
  }, [shifts]);

  const weekday = new Date(`${businessDate}T00:00:00`).getDay();
  const rows = employees.data?.items ?? [];

  return (
    <main className="page manager-page">
      <Heading title="Ca/kíp đội ngũ" description="Xem lịch ca áp dụng của nhân viên cấp dưới trực tiếp theo từng ngày." action={<button type="button" className="btn secondary" onClick={() => void load()} disabled={loading || employees.isLoading}>{loading ? 'Đang tải…' : 'Làm mới'}</button>} />
      <section className="card">
        <div className="form-grid">
          <label className="field">
            <span>Ngày xem lịch</span>
            <input type="date" value={businessDate} onChange={(event) => setBusinessDate(event.target.value)} />
          </label>
          <div className="field">
            <span>Phạm vi</span>
            <div className="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm text-slate-700">Cấp dưới trực tiếp · {rows.length} người</div>
          </div>
        </div>
        {error && <div role="alert" className="inline-alert danger mt-4">{error}<button type="button" className="btn compact secondary ml-3" onClick={() => void load()}>Thử lại</button></div>}
        {employees.isError && <div role="alert" className="inline-alert danger mt-4">Không tải được danh sách nhân viên trong phạm vi quản lý.</div>}
        {loading && <div className="loading-state">Đang tải lịch ca áp dụng…</div>}
        {!loading && !error && rows.length === 0 && <div className="empty-state-box mt-4"><h2>Chưa có nhân viên cấp dưới trực tiếp</h2><p>Lịch ca sẽ hiển thị khi Manager được phân công nhân viên.</p></div>}
        {!loading && rows.length > 0 && <div className="table-wrap mt-4">
          <table className="data-table">
            <thead><tr><th>Nhân viên</th><th>Đơn vị</th><th>Ca áp dụng</th><th>Giờ làm</th><th>Trạng thái</th></tr></thead>
            <tbody>{rows.map((employee) => {
              const schedule = schedules[employee.id];
              const day = schedule?.days.find((item) => item.dayOfWeek === weekday);
              const shift = day?.shiftVersionId ? shiftByVersionId.get(day.shiftVersionId) : null;
              return <tr key={employee.id}>
                <td><strong>{employee.displayName}</strong><small className="block text-slate-500">{employee.employeeNumber}</small></td>
                <td>{employee.organizationName ?? '—'}</td>
                <td>{!schedule || !day ? 'Chưa phân lịch' : day.dayType === 'DayOff' ? 'Nghỉ theo lịch' : shift?.name ?? 'Ca chưa cấu hình'}</td>
                <td>{shift ? `${shift.start.slice(0, 5)} – ${shift.end.slice(0, 5)}${shift.overnight ? ' (+1 ngày)' : ''}` : '—'}</td>
                <td><StatusBadge status={!schedule || !day ? 'Chưa phân lịch' : day.dayType === 'DayOff' ? 'Ngày nghỉ' : 'Đã phân lịch'} /></td>
              </tr>;
            })}</tbody>
          </table>
        </div>}
        <p className="mt-4 text-xs text-slate-500">Màn hình chỉ xem; Manager không được tạo, sửa hoặc ngừng ca/kíp.</p>
      </section>
    </main>
  );
}

/* -------------------------------------------------------------------------- */
/* 10. MANAGER PROFILE PAGE                                                   */
/* -------------------------------------------------------------------------- */
export function ManagerProfilePage() {
  const employee = useOwnEmployee();
  const team = useScopedEmployees();
  if (employee.isLoading || team.isLoading) return <main className="page manager-page"><Heading title="Hồ sơ & Phạm vi quản lý" description="Đang tải thông tin tài khoản và phạm vi được phân công." /><section className="card"><div className="loading-state">Đang tải hồ sơ…</div></section></main>;
  if (employee.isError || !employee.data) return <main className="page manager-page"><Heading title="Hồ sơ & Phạm vi quản lý" description="Thông tin tài khoản quản lý và thông số phạm vi được phân công." /><section className="card"><div className="empty-state-box"><h2>Không tải được hồ sơ</h2><p>{employee.error instanceof Error ? employee.error.message : 'Vui lòng thử lại sau.'}</p><button type="button" className="btn secondary mt-4" onClick={() => void employee.refetch()}>Thử lại</button></div></section></main>;
  const profile = employee.data;
  const initials = profile.displayName.split(' ').map((part) => part[0]).join('').slice(-2).toUpperCase();
  const directReports = team.data?.items ?? [];
  return (
    <main className="page manager-page">
      <Heading
        title="Hồ sơ & Phạm vi quản lý"
        description="Thông tin tài khoản quản lý và thông số phạm vi được phân công."
      />

      <div className="manager-two-column-layout">
        <article className="card manager-card">
          <div className="member-profile-header">
            <div className="avatar-circle-lg">{initials}</div>
            <div className="member-identity">
              <h2>{profile.displayName}</h2>
              <p className="member-role">{profile.jobTitle || 'Quản lý'}</p>
              <StatusBadge status={profile.employmentStatus} />
            </div>
          </div>
        </article>

        <article className="card manager-card">
          <div className="card-head">
            <div>
              <span className="eyebrow">PHẠM VI ĐƯỢC GÁN</span>
              <h2>{profile.organizationName ?? 'Chưa phân công đơn vị'}</h2>
            </div>
          </div>

          <div className="summary-boxes-grid">
            <div className="summary-box">
              <span className="box-label">Cấp dưới trực tiếp</span>
              <strong className="box-val">{directReports.length} nhân sự</strong>
            </div>
            <div className="summary-box">
              <span className="box-label">Tổng thành viên nhánh</span>
              <strong className="box-val">Chưa cung cấp</strong>
            </div>
          </div>

          <div className="manager-security-banner mt-4">
            <ShieldCheck className="w-4 h-4 text-slate-500 flex-shrink-0" />
            <span>
              Quyền quản lý tuân thủ Scope Engine. Hiện chỉ hiển thị nhân viên cấp dưới trực tiếp; dữ liệu thu nhập và bảng lương không thuộc màn hình này.
            </span>
          </div>
        </article>
      </div>
    </main>
  );
}
