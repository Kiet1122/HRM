import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { toast } from 'sonner';
import {
  ArrowRight,
  Calendar,
  CalendarDays,
  CheckCircle2,
  ChevronRight,
  Clock3,
  Eye,
  EyeOff,
  FileText,
  Fingerprint,
  MapPin,
  RefreshCw,
  ScanFace,
  ShieldCheck,
  Umbrella,
  Wifi,
} from 'lucide-react';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { MonthPicker } from '@/shared/components/ui/MonthPicker';
import { NotificationInbox } from '@/shared/components/notifications/NotificationInbox';
import { hrmApi, type CalendarShift } from '@/core/api/hrm-api';
import {
  useOwnAttendance,
  useOwnAttendancePunches,
  useOwnEmployee,
  useOwnLeaveBalances,
  useOwnLeaveRequests,
  useOwnPayslip,
  useOwnPayslips,
  useSubmitLeave,
} from '@/core/api/hooks';

const leaveTypeLabels: Record<string, string> = {
  Annual: 'Nghỉ phép năm',
  Marriage: 'Kết hôn',
  ChildMarriage: 'Con kết hôn',
  Bereavement: 'Tang chế',
  Sick: 'Nghỉ ốm đau',
  Maternity: 'Nghỉ thai sản',
  WorkInjury: 'Tai nạn lao động',
  Unpaid: 'Nghỉ không lương',
};

const attendanceSourceLabels: Record<string, string> = {
  Browser: 'Trình duyệt',
  SimulatedWifi: 'Wi-Fi nội bộ',
  SimulatedGps: 'GPS',
  SimulatedQr: 'Mã QR',
};

const labelLeaveType = (value: string) => leaveTypeLabels[value] ?? value;
const labelAttendanceSource = (value: string) => attendanceSourceLabels[value] ?? value;

// Shared Page Header Component with Breadcrumbs & Actions
function PageHeader({
  eyebrow = 'KHÔNG GIAN CÁ NHÂN',
  title,
  description,
  breadcrumbs,
  action,
}: {
  eyebrow?: string;
  title: string;
  description: string;
  breadcrumbs?: Array<{ label: string; to?: string }>;
  action?: React.ReactNode;
}) {
  return (
    <div className="personal-page-header flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-4 mb-6 border-b border-slate-200">
      <div className="min-w-0">
        {breadcrumbs && breadcrumbs.length > 0 && (
          <nav className="personal-breadcrumb flex items-center gap-1.5 text-xs text-slate-500 mb-1.5" aria-label="Breadcrumb">
            {breadcrumbs.map((crumb, idx) => (
              <span key={crumb.label} className="flex items-center gap-1.5">
                {idx > 0 && <ChevronRight className="w-3 h-3 text-slate-400" />}
                {crumb.to ? (
                  <Link to={crumb.to} className="hover:text-slate-900 transition-colors">
                    {crumb.label}
                  </Link>
                ) : (
                  <span className="font-semibold text-slate-700">{crumb.label}</span>
                )}
              </span>
            ))}
          </nav>
        )}
        <span className="text-[11px] font-bold tracking-wider text-slate-900 uppercase">{eyebrow}</span>
        <h1 className="text-2xl font-extrabold text-slate-900 tracking-tight mt-0.5">{title}</h1>
        <p className="text-xs sm:text-sm text-slate-500 mt-1">{description}</p>
      </div>
      {action && <div className="personal-header-action flex items-center gap-2.5 shrink-0">{action}</div>}
    </div>
  );
}

// ============================================================================
// 1. Dashboard Cá Nhân (/personal/dashboard)
// ============================================================================
export function EmployeeDashboardPage() {
  const now = new Date();
  const dateKey = (date: Date) =>
    `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  const monthStart = new Date(now.getFullYear(), now.getMonth(), 1);
  const monthEnd = new Date(now.getFullYear(), now.getMonth() + 1, 0);

  const attendance = useOwnAttendance(dateKey(monthStart), dateKey(monthEnd));
  const profile = useOwnEmployee();
  const requests = useOwnLeaveRequests();
  const balances = useOwnLeaveBalances();

  const employee = profile.data;
  const today = attendance.data?.items.find((item) => item.businessDate === dateKey(now));
  const workedDays = (attendance.data?.items ?? []).filter((item) => Boolean(item.checkInAt)).length;

  const annualBalance = balances.data?.items.find((item) => item.leaveType === 'Annual')?.availableQuantity;
  const pendingLeaveCount = (requests.data?.items ?? []).filter((r) => r.status === 'Submitted').length;
  const latestRequests = (requests.data?.items ?? []).slice(0, 2);
  const todayStatus = today?.checkInAt ? (today?.checkOutAt ? 'Đã hoàn tất hôm nay' : 'Đang trong ca') : 'Chưa chấm công';
  const todayTimeText = today?.checkInAt
    ? `Vào ${new Date(today.checkInAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}${
        today.checkOutAt ? ` · Ra ${new Date(today.checkOutAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}` : ''
      }`
    : 'Chưa có lượt vào ca';

  return (
    <main className="personal-dashboard-page w-full max-w-[1180px] mx-auto pb-10 space-y-4">
      {/* Welcome Hero Banner */}
      <section className="relative overflow-hidden rounded-2xl bg-gradient-to-r from-slate-900 via-slate-800 to-indigo-950 p-4 sm:p-6 text-white shadow-lg border border-slate-800">
        <div className="flex items-center justify-between gap-4 relative z-10">
          <div className="min-w-0">
            <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-semibold bg-white/10 text-black bold backdrop-blur border border-white/10 mb-2">
              <Calendar className="w-3.5 h-3.5" />
              {now.toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' })}
            </span>
              <h1 className="text-xl sm:text-2xl font-extrabold tracking-tight">
              Chào buổi sáng, {employee?.displayName ?? 'Nhân viên'}
            </h1>
            <p className="text-xs sm:text-sm text-slate-100 mt-1 max-w-xl">
              Tổng quan chấm công, nghỉ phép và hồ sơ của bạn hôm nay.
            </p>
          </div>

          <div className="hidden sm:flex items-center gap-3 bg-white/10 backdrop-blur-md px-3 py-2 rounded-xl border border-white/10 shrink-0">
            <div className="w-9 h-9 rounded-full bg-white text-slate-900 font-extrabold flex items-center justify-center text-sm shadow">
              {(employee?.displayName ?? 'NV').split(' ').slice(-2).map((p) => p[0]).join('')}
            </div>
            <div>
              <div className="font-semibold text-sm text-white">{employee?.displayName ?? 'Chưa cập nhật'}</div>
              <div className="text-xs text-slate-300">{employee?.jobTitle ?? 'Chưa cập nhật chức danh'}</div>
            </div>
          </div>
        </div>
      </section>

      {/* KPI Cards Grid */}
      <section className="grid grid-cols-2 lg:grid-cols-4 gap-3">
        <div className="bg-white rounded-xl p-4 border border-slate-200 shadow-sm hover:border-slate-300 transition-all">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Công tháng</span>
            <div className="p-2 rounded-lg bg-slate-100 text-slate-900 border border-slate-200">
              <Clock3 className="w-4 h-4" />
            </div>
          </div>
          <div className="text-xl font-extrabold text-slate-900 mt-2">{attendance.data ? workedDays : '—'}</div>
          <p className="text-[11px] text-slate-500 mt-1">Ngày có chấm công trong tháng</p>
        </div>

        <div className="bg-white rounded-xl p-4 border border-slate-200 shadow-sm hover:border-slate-300 transition-all">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Phép năm</span>
            <div className="p-2 rounded-lg bg-slate-100 text-slate-900 border border-slate-200">
              <Umbrella className="w-4 h-4" />
            </div>
          </div>
          <div className="text-xl font-extrabold text-slate-900 mt-2">{annualBalance ?? '—'}</div>
          <p className="text-[11px] text-slate-500 mt-1">Ngày còn lại</p>
        </div>

        <div className="bg-white rounded-xl p-4 border border-slate-200 shadow-sm hover:border-slate-300 transition-all">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Chờ duyệt</span>
            <div className="p-2 rounded-lg bg-slate-100 text-slate-900 border border-slate-200">
              <FileText className="w-4 h-4" />
            </div>
          </div>
          <div className="text-xl font-extrabold text-slate-900 mt-2">{pendingLeaveCount}</div>
          <p className="text-[11px] text-slate-500 mt-1">Yêu cầu</p>
        </div>

        <div className="bg-white rounded-xl p-4 border border-slate-200 shadow-sm hover:border-slate-300 transition-all">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Hồ sơ</span>
            <div className="p-2 rounded-lg bg-slate-100 text-slate-900 border border-slate-200">
              <ShieldCheck className="w-4 h-4" />
            </div>
          </div>
          <div className="text-base font-bold text-slate-900 mt-2 truncate">{employee?.employmentStatus ?? '—'}</div>
          <p className="text-[11px] text-slate-500 mt-1">Trạng thái hồ sơ</p>
        </div>
      </section>

      {/* Quick Actions Grid & Recent Activity */}
      <section className="grid grid-cols-1 lg:grid-cols-[minmax(0,1.25fr)_minmax(280px,.75fr)] gap-4">
        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-4">
          <div className="flex items-start justify-between gap-3">
            <div>
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Hôm nay</span>
              <h2 className="text-lg font-extrabold text-slate-900 mt-1">{todayStatus}</h2>
              <p className="text-xs text-slate-500 mt-1">{todayTimeText}</p>
            </div>
            <StatusBadge status={todayStatus} />
          </div>

          <Link
            to="/personal/attendance"
            className="inline-flex w-full items-center justify-center gap-2 px-4 py-3 rounded-xl bg-blue-700 text-white font-bold text-sm hover:bg-blue-800 transition-all shadow"
          >
            <Fingerprint className="w-4 h-4" />
            <span>Chấm công ngay</span>
            <ArrowRight className="w-4 h-4" />
          </Link>

          <div className="grid grid-cols-3 gap-2">
            <Link
              to="/personal/attendance/history"
              className="grid place-items-center gap-1 p-3 rounded-xl border border-slate-200 bg-slate-50 hover:border-blue-300 transition-all text-center"
            >
              <Clock3 className="w-5 h-5 text-blue-700" />
              <strong className="text-[11px] text-slate-900">Lịch sử</strong>
            </Link>

            <Link
              to="/personal/leave/new"
              className="grid place-items-center gap-1 p-3 rounded-xl border border-slate-200 bg-slate-50 hover:border-blue-300 transition-all text-center"
            >
              <Umbrella className="w-5 h-5 text-blue-700" />
              <strong className="text-[11px] text-slate-900">Xin phép</strong>
            </Link>

            <Link
              to="/personal/payslips"
              className="grid place-items-center gap-1 p-3 rounded-xl border border-slate-200 bg-slate-50 hover:border-blue-300 transition-all text-center"
            >
              <FileText className="w-5 h-5 text-blue-700" />
              <strong className="text-[11px] text-slate-900">Lương</strong>
            </Link>
          </div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-3">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-bold text-slate-900">Yêu cầu gần đây</h3>
            <Link to="/personal/leave" className="text-xs font-bold text-slate-900 hover:underline">
              Xem tất cả
            </Link>
          </div>

          {latestRequests.length === 0 ? (
            <div className="rounded-xl bg-slate-50 border border-slate-200 py-6 text-center text-slate-500 text-xs">Chưa có yêu cầu nghỉ phép nào.</div>
          ) : (
            <div className="divide-y divide-slate-100">
              {latestRequests.map((req) => (
                <div key={req.id} className="py-3 first:pt-0 last:pb-0 flex items-center justify-between gap-3">
                  <div className="min-w-0">
                    <strong className="block truncate text-xs font-bold text-slate-900">{labelLeaveType(req.leaveType)} ({req.quantity} ngày)</strong>
                    <span className="text-[11px] text-slate-500">{req.startDate} ➔ {req.endDate}</span>
                  </div>
                  <StatusBadge status={req.status} />
                </div>
              ))}
            </div>
          )}
        </div>
      </section>
    </main>
  );
}

// ============================================================================
// 2. Chấm Công (/personal/attendance)
// ============================================================================
export function EmployeeAttendancePage() {
  const [time, setTime] = useState(new Date());
  const employee = useOwnEmployee();
  const now = new Date();
  const dateKey = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  const [todaySchedule, setTodaySchedule] = useState<Awaited<ReturnType<typeof hrmApi.resolveEmployeeShiftSchedule>> | null>(null);
  const [todayShifts, setTodayShifts] = useState<CalendarShift[]>([]);
  const [shiftLoading, setShiftLoading] = useState(false);
  const [shiftError, setShiftError] = useState('');

  const punches = useOwnAttendancePunches(dateKey, dateKey);
  const attendance = useOwnAttendance(dateKey, dateKey);
  const todayRecord = attendance.data?.items.find((i) => i.businessDate === dateKey);
  const todayPunches = (punches.data?.items ?? [])
    .slice()
    .sort((left, right) => new Date(right.occurredAt).getTime() - new Date(left.occurredAt).getTime());
  const latestPunch = todayPunches[0];
  // Backend attendance state is authoritative. Device punch timestamps can
  // arrive out of order when a phone clock is skewed or a request is delayed.
  const nextAction: 'CheckIn' | 'CheckOut' = todayRecord?.state === 'CheckedIn'
    ? 'CheckOut'
    : todayRecord?.state === 'CheckedOut'
      ? 'CheckIn'
      : latestPunch?.action === 'CheckIn'
        ? 'CheckOut'
        : 'CheckIn';
  const nextActionParam = nextAction === 'CheckIn' ? 'checkin' : 'checkout';
  const nextActionLabel = nextAction === 'CheckIn' ? 'Vào ca' : 'Ra ca';
  const latestPunchText = latestPunch
    ? `${latestPunch.action === 'CheckIn' ? 'Vào ca' : 'Ra ca'} lúc ${new Date(latestPunch.occurredAt).toLocaleTimeString('vi-VN', {
        hour: '2-digit',
        minute: '2-digit',
      })}`
    : 'Chưa có lượt chấm công hôm nay';
  const todayStatus = todayRecord?.state === 'CheckedIn'
    ? 'Đang ở trong ca'
    : todayRecord?.state === 'CheckedOut'
      ? 'Đã ghi nhận ra'
      : latestPunch
        ? (latestPunch.action === 'CheckIn' ? 'Đang ở trong ca' : 'Đã ghi nhận ra')
        : 'Chưa chấm công';

  useEffect(() => {
    let cancelled = false;
    if (!employee.data?.id) return () => { cancelled = true; };
    setShiftLoading(true);
    setShiftError('');
    Promise.all([
      hrmApi.resolveEmployeeShiftSchedule(employee.data.id, dateKey),
      hrmApi.calendarShifts(),
    ])
      .then(([scheduleResult, shiftResult]) => {
        if (cancelled) return;
        setTodaySchedule(scheduleResult);
        setTodayShifts(shiftResult.items);
      })
      .catch((error) => {
        if (cancelled) return;
        setTodaySchedule(null);
        setTodayShifts([]);
        setShiftError(error instanceof Error ? error.message : 'Không tải được lịch ca hôm nay.');
      })
      .finally(() => {
        if (!cancelled) setShiftLoading(false);
      });
    return () => { cancelled = true; };
  }, [employee.data?.id, dateKey]);

  const todayDayOfWeek = new Date(`${dateKey}T00:00:00`).getDay();
  const todayScheduleDay = todaySchedule?.days.find((day) => day.dayOfWeek === todayDayOfWeek);
  const todayShiftVersion = todayScheduleDay?.shiftVersionId
    ? todayShifts.flatMap((shift) => shift.versions.map((version) => ({ shift, version })))
        .find(({ version }) => version.id === todayScheduleDay.shiftVersionId)
    : null;

  useEffect(() => {
    const timer = setInterval(() => setTime(new Date()), 1000);
    return () => clearInterval(timer);
  }, []);

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="CHẤM CÔNG CÁ NHÂN"
        title="Chấm công hôm nay"
        description="Xác minh giờ vào và giờ ra bằng Wi-Fi văn phòng, vị trí GPS và khuôn mặt."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Chấm công' }]}
      />

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Clock & Action Box */}
        <div className="lg:col-span-2 bg-white rounded-2xl border border-slate-200 p-6 shadow-sm flex flex-col justify-between space-y-6">
          <div className="flex items-center justify-between pb-4 border-b border-slate-100">
            <div>
              <span className="text-xs font-bold tracking-wider text-slate-500 uppercase">THỜI GIAN THỰC</span>
              <div className="text-4xl font-extrabold text-slate-900 mt-1 tracking-tight">
                {time.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', second: '2-digit' })}
              </div>
            </div>
            <StatusBadge status={todayStatus} />
          </div>

          {/* Large Action CTA */}
          <div className="bg-slate-50 border border-slate-200 rounded-xl p-6 text-center space-y-4">
            <div className="w-16 h-16 rounded-full bg-slate-900 text-white flex items-center justify-center mx-auto shadow-md">
              <Fingerprint className="w-8 h-8" />
            </div>
            <div>
              <h2 className="text-lg font-bold text-slate-900">
                {`Sẵn sàng chấm công ${nextActionLabel.toLowerCase()}`}
              </h2>
              <p className="text-xs text-slate-500 mt-1">{latestPunchText}. Mỗi lần xác minh thành công sẽ lưu thành một log riêng.</p>
            </div>

            <div className="flex items-center justify-center pt-2">
              <Link
                to={`/personal/attendance/verify?action=${nextActionParam}`}
                className="px-6 py-3 rounded-xl bg-slate-900 text-white font-bold text-sm hover:bg-slate-800 transition-all shadow"
              >
                {`Bắt đầu xác minh ${nextActionLabel.toLowerCase()}`}
              </Link>
            </div>
          </div>

          {/* Verification Methods Grid */}
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 pt-2">
            <div className="p-3 rounded-xl border border-slate-200 text-center space-y-1 bg-white">
              <Wifi className="w-5 h-5 mx-auto text-slate-900" />
              <div className="text-xs font-bold text-slate-900">Wi-Fi</div>
              <span className="text-[10px] text-slate-500 block">Đã kết nối</span>
            </div>

            <div className="p-3 rounded-xl border border-slate-200 text-center space-y-1 bg-white">
              <MapPin className="w-5 h-5 mx-auto text-slate-900" />
              <div className="text-xs font-bold text-slate-900">GPS Vị trí</div>
              <span className="text-[10px] text-slate-500 block">Theo cấu hình HR</span>
            </div>

            <div className="p-3 rounded-xl border border-slate-200 text-center space-y-1 bg-white">
              <ScanFace className="w-5 h-5 mx-auto text-slate-900" />
              <div className="text-xs font-bold text-slate-900">Khuôn mặt</div>
              <span className="text-[10px] text-slate-500 block">Theo cấu hình hệ thống</span>
            </div>
          </div>
        </div>

        {/* Sidebar Shift Info */}
        <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-5">
          <h3 className="text-sm font-bold tracking-wider text-slate-900 uppercase">THÔNG TIN CA HÔM NAY</h3>

          <div className="space-y-3 divide-y divide-slate-100 text-xs">
            <div className="pt-2 flex justify-between">
              <span className="text-slate-500">Ca làm việc:</span>
              <strong className="text-right text-slate-900">
                {shiftLoading ? 'Đang tải…' : todayScheduleDay?.dayType === 'DayOff' ? 'Nghỉ theo lịch' : todayShiftVersion?.shift.name ?? (shiftError ? 'Không tải được' : 'Chưa được phân ca')}
              </strong>
            </div>

            <div className="pt-3 flex justify-between">
              <span className="text-slate-500">Giờ vào chuẩn:</span>
              <strong className="text-slate-900">
                {shiftLoading ? 'Đang tải…' : todayShiftVersion?.version.startLocalTime.slice(0, 5) ?? '—'}
              </strong>
            </div>

            <div className="pt-3 flex justify-between">
              <span className="text-slate-500">Giờ ra chuẩn:</span>
              <strong className="text-slate-900">
                {shiftLoading ? 'Đang tải…' : todayShiftVersion?.version.endLocalTime.slice(0, 5) ?? '—'}
              </strong>
            </div>

            <div className="pt-3 flex justify-between">
              <span className="text-slate-500">Lượt quẹt thẻ:</span>
              <strong className="text-slate-900">{punches.data?.items.length ?? 0} lượt</strong>
            </div>

            <div className="pt-3 flex justify-between">
              <span className="text-slate-500">Vào thực tế:</span>
              <strong className="text-slate-900">
                {todayRecord?.checkInAt ? new Date(todayRecord.checkInAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : '—'}
              </strong>
            </div>

            <div className="pt-3 flex justify-between">
              <span className="text-slate-500">Ra thực tế:</span>
              <strong className="text-slate-900">
                {todayRecord?.checkOutAt ? new Date(todayRecord.checkOutAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : '—'}
              </strong>
            </div>
          </div>

          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-600 flex items-start gap-2">
            <ShieldCheck className="w-4 h-4 text-slate-900 shrink-0 mt-0.5" />
            <span>Mọi lượt chấm công đều được ghi vết bảo mật trên hệ thống HRM API.</span>
          </div>
          <Link
            to={`/personal/attendance/log-processing?date=${dateKey}${todayRecord?.id ? `&recordId=${encodeURIComponent(todayRecord.id)}` : ''}`}
            className="flex w-full items-center justify-center rounded-xl border border-amber-200 bg-amber-50 px-4 py-2.5 text-xs font-bold text-amber-900 transition-colors hover:bg-amber-100"
          >
            Yêu cầu xử lý ngoại lệ
          </Link>
          {shiftError && <p role="alert" className="text-xs text-amber-800">{shiftError}</p>}
        </div>
      </div>
    </main>
  );
}

// ============================================================================
// 3. Lịch Sử Chấm Công (/personal/attendance/history)
// ============================================================================
export function EmployeeAttendanceHistoryPage() {
  const navigate = useNavigate();
  const now = new Date();
  const dateKey = (date: Date) =>
    `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  const [filterMode, setFilterMode] = useState<'day' | 'month' | 'year'>('month');
  const [selectedDay, setSelectedDay] = useState(dateKey(now));
  const [selectedMonth, setSelectedMonth] = useState(`${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`);
  const [selectedYear, setSelectedYear] = useState(String(now.getFullYear()));
  const [status, setStatus] = useState('all');

  const { from, to } = useMemo(() => {
    if (filterMode === 'day') return { from: selectedDay, to: selectedDay };
    if (filterMode === 'year') return { from: `${selectedYear}-01-01`, to: `${selectedYear}-12-31` };
    const [year, month] = selectedMonth.split('-').map(Number);
    const lastDay = new Date(year, month, 0).getDate();
    return {
      from: `${selectedMonth}-01`,
      to: `${selectedMonth}-${String(lastDay).padStart(2, '0')}`,
    };
  }, [filterMode, selectedDay, selectedMonth, selectedYear]);

  const punches = useOwnAttendancePunches(from, to);
  const sourceItems = (punches.data?.items ?? [])
    .slice()
    .sort((left, right) => new Date(right.occurredAt).getTime() - new Date(left.occurredAt).getTime());
  const items = status === 'all' ? sourceItems : sourceItems.filter((item) => item.action === status);
  const statusOptions = Array.from(new Set(sourceItems.map((item) => item.action))).filter(Boolean);
  const formatDate = (value: string) => new Date(value).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' });
  const formatTime = (value: string | null) => value ? new Date(value).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : '—';
  const actionLabel = (action: string) => action === 'CheckIn' ? 'Vào ca' : 'Ra ca';
  const actionTone = (action: string) => action === 'CheckIn' ? 'bg-emerald-50 text-emerald-700 border-emerald-200' : 'bg-blue-50 text-blue-700 border-blue-200';
  const openLogRequest = (recordId: string, occurredAt: string) =>
    navigate(`/personal/attendance/log-processing?recordId=${recordId}&date=${dateKey(new Date(occurredAt))}`);

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="CHẤM CÔNG CÁ NHÂN"
        title="Lịch sử chấm công"
        description="Theo dõi từng lượt chấm công vào/ra thực tế, không gộp đầu cuối theo ngày."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Lịch sử chấm công' }]}
      />

      {/* Date / month / year filter */}
      <section className="bg-white rounded-xl border border-slate-200 p-4 shadow-sm grid grid-cols-1 md:grid-cols-[1fr_auto] gap-4">
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <label className="grid gap-1 text-xs font-bold text-slate-700">
            <span>Xem theo</span>
            <select
              value={filterMode}
              onChange={(e) => setFilterMode(e.target.value as 'day' | 'month' | 'year')}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-900 focus:ring-2 focus:ring-blue-700 outline-none"
            >
              <option value="day">Ngày</option>
              <option value="month">Tháng</option>
              <option value="year">Năm</option>
            </select>
          </label>
          <label className="grid gap-1 text-xs font-bold text-slate-700">
            <span>{filterMode === 'day' ? 'Ngày' : filterMode === 'month' ? 'Tháng' : 'Năm'}</span>
            {filterMode === 'day' && <input type="date" value={selectedDay} onChange={(e) => setSelectedDay(e.target.value)} className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-900 focus:ring-2 focus:ring-blue-700 outline-none" />}
            {filterMode === 'month' && <MonthPicker id="employee-attendance-month" value={selectedMonth} onValueChange={setSelectedMonth} className="w-full" />}
            {filterMode === 'year' && <input type="number" min="2000" max="2100" value={selectedYear} onChange={(e) => setSelectedYear(e.target.value)} className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-900 focus:ring-2 focus:ring-blue-700 outline-none" />}
          </label>
          <label className="grid gap-1 text-xs font-bold text-slate-700">
            <span>Loại lượt</span>
            <select value={status} onChange={(e) => setStatus(e.target.value)} className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-900 focus:ring-2 focus:ring-blue-700 outline-none">
              <option value="all">Tất cả</option>
              {statusOptions.map((item) => <option key={item} value={item}>{actionLabel(item)}</option>)}
            </select>
          </label>
        </div>

        <div className="flex items-center justify-center rounded-lg bg-blue-50 px-4 py-3 text-xs font-extrabold text-blue-800 border border-blue-100">
          {items.length} lượt
        </div>
      </section>

      {/* Data Table View */}
      <section className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
        {punches.isLoading ? (
          <div className="p-12 text-center text-slate-500 text-sm">Đang tải lịch sử chấm công...</div>
        ) : items.length === 0 ? (
          <div className="p-12 text-center text-slate-500 text-sm">Không tìm thấy lượt chấm công trong khoảng thời gian này.</div>
        ) : (
          <>
          <div className="md:hidden divide-y divide-slate-100">
            {items.map((item) => (
              <button
                type="button"
                key={item.id}
                onClick={() => openLogRequest(item.attendanceRecordId, item.occurredAt)}
                className="w-full bg-white p-4 text-left active:bg-blue-50 transition-colors"
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Lượt chấm công</span>
                    <strong className="mt-1 block text-base text-slate-950">{formatDate(item.occurredAt)}</strong>
                    <p className="mt-1 text-xs font-semibold text-slate-500">{labelAttendanceSource(item.sourceType)}</p>
                  </div>
                  <span className={`inline-flex items-center rounded-full border px-2.5 py-1 text-xs font-bold ${actionTone(item.action)}`}>
                    {actionLabel(item.action)}
                  </span>
                </div>

                <div className="mt-4 grid grid-cols-2 gap-2">
                  <div className="rounded-lg bg-slate-50 border border-slate-200 p-3">
                    <span className="block text-[11px] font-bold text-slate-500">Thời gian</span>
                    <strong className="mt-1 block text-sm text-slate-950">{formatTime(item.occurredAt)}</strong>
                  </div>
                  <div className="rounded-lg bg-slate-50 border border-slate-200 p-3">
                    <span className="block text-[11px] font-bold text-slate-500">Mã log</span>
                    <strong className="mt-1 block truncate text-sm text-slate-950">{item.id.slice(0, 8)}</strong>
                  </div>
                </div>

                <div className="mt-3 flex items-center justify-between text-xs font-bold text-blue-700">
                  <span>Yêu cầu xử lý log này</span>
                  <ChevronRight className="w-4 h-4" />
                </div>
              </button>
            ))}
          </div>

          <div className="hidden md:block overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider">
                <tr>
                  <th className="p-4">Ngày</th>
                  <th className="p-4">Thời gian</th>
                  <th className="p-4">Loại lượt</th>
                  <th className="p-4">Nguồn</th>
                  <th className="p-4">Mã log</th>
                  <th className="p-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 font-medium text-slate-900">
                {items.map((item) => (
                  <tr
                    key={item.id}
                    className="hover:bg-slate-50 transition-colors cursor-pointer"
                    onClick={() => openLogRequest(item.attendanceRecordId, item.occurredAt)}
                  >
                    <td className="p-4 font-bold">{formatDate(item.occurredAt)}</td>
                    <td className="p-4 font-bold">{formatTime(item.occurredAt)}</td>
                    <td className="p-4">
                      <span className={`inline-flex items-center rounded-full border px-2.5 py-1 text-xs font-bold ${actionTone(item.action)}`}>
                        {actionLabel(item.action)}
                      </span>
                    </td>
                    <td className="p-4">{labelAttendanceSource(item.sourceType)}</td>
                    <td className="p-4 font-mono text-[11px]">{item.id.slice(0, 8)}</td>
                    <td className="p-4 text-right">
                      <button
                        type="button"
                        className="text-xs font-bold text-blue-700 hover:underline inline-flex items-center gap-1"
                        onClick={(e) => {
                          e.stopPropagation();
                          openLogRequest(item.attendanceRecordId, item.occurredAt);
                        }}
                      >
                        Yêu cầu xử lý <ChevronRight className="w-3.5 h-3.5" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          </>
        )}
      </section>
    </main>
  );
}

// ============================================================================
// 4. Xác Minh Chấm Công 4 Bước (/personal/attendance/verify)
// ============================================================================
export function EmployeeAttendanceVerificationPage() {
  const [step, setStep] = useState(1);
  const [status, setStatus] = useState<'running' | 'success' | 'error'>('running');
  const [errorMessage, setErrorMessage] = useState('');
  const [faceCameraStream, setFaceCameraStream] = useState<MediaStream | null>(null);
  const [faceScanProgress, setFaceScanProgress] = useState(0);
  const [retryNonce, setRetryNonce] = useState(0);
  const [searchParams] = useSearchParams();
  const startedRef = useRef(false);
  const faceVideoRef = useRef<HTMLVideoElement | null>(null);
  const action: 'CheckIn' | 'CheckOut' = searchParams.get('action')?.toLowerCase() === 'checkout' ? 'CheckOut' : 'CheckIn';
  const actionLabel = action === 'CheckIn' ? 'vào ca' : 'ra ca';

  useEffect(() => {
    if (faceVideoRef.current && faceCameraStream) {
      faceVideoRef.current.srcObject = faceCameraStream;
      void faceVideoRef.current.play().catch(() => undefined);
    }
  }, [faceCameraStream, step]);

  useEffect(() => () => {
    faceCameraStream?.getTracks().forEach(track => track.stop());
  }, [faceCameraStream]);

  useEffect(() => {
    if (startedRef.current) return;
    startedRef.current = true;

    const readGps = () => new Promise<{ latitude: number; longitude: number; accuracyMeters: number }>((resolve, reject) => {
      if (!window.isSecureContext) {
        reject(new Error('Chrome đang chặn GPS vì trang được mở bằng HTTP. Trên Android, mở chrome://flags/#unsafely-treat-insecure-origin-as-secure, thêm đúng http://192.168.2.100:5173, chọn Enabled rồi nhấn Relaunch.'));
        return;
      }
      if (!navigator.geolocation) {
        reject(new Error('Thiết bị không hỗ trợ GPS.'));
        return;
      }
      navigator.geolocation.getCurrentPosition(
        position => resolve({ latitude: position.coords.latitude, longitude: position.coords.longitude, accuracyMeters: position.coords.accuracy }),
        error => {
          const message = error.code === error.PERMISSION_DENIED
            ? 'Chrome chưa được cấp quyền vị trí. Vào Cài đặt Android > Ứng dụng > Chrome > Quyền > Vị trí, chọn Cho phép khi dùng ứng dụng và bật Vị trí chính xác.'
            : error.code === error.POSITION_UNAVAILABLE
              ? 'Điện thoại chưa xác định được vị trí. Hãy bật Dịch vụ vị trí/GPS và thử lại ở nơi thoáng.'
              : error.code === error.TIMEOUT
                ? 'Lấy vị trí quá lâu. Hãy bật Vị trí chính xác, thử ở nơi thoáng rồi nhấn Thử lại.'
                : 'Không thể đọc vị trí GPS. Hãy kiểm tra quyền vị trí và thử lại.';
          reject(new Error(message));
        },
        { enableHighAccuracy: true, timeout: 10_000, maximumAge: 0 },
      );
    });

    const captureFace = async () => {
      if (!window.isSecureContext) {
        throw new Error('Trình duyệt chặn camera trên HTTP. Hãy mở trang bằng HTTPS hoặc bật quyền secure-origin cho đúng địa chỉ LAN trong Chrome Android.');
      }
      if (!navigator.mediaDevices?.getUserMedia) throw new Error('Thiết bị không hỗ trợ camera để xác minh khuôn mặt.');
      let stream: MediaStream;
      try {
        stream = await navigator.mediaDevices.getUserMedia({
          audio: false,
          video: { facingMode: 'user', width: { ideal: 640 }, height: { ideal: 480 } },
        });
      } catch (cameraError) {
        const name = cameraError instanceof DOMException ? cameraError.name : '';
        throw new Error(name === 'NotAllowedError'
          ? 'Chrome chưa được cấp quyền camera. Hãy cho phép camera trong cài đặt trang rồi thử lại.'
          : name === 'NotFoundError'
            ? 'Không tìm thấy camera trước trên thiết bị này.'
            : name === 'NotReadableError'
              ? 'Camera đang được ứng dụng khác sử dụng. Hãy đóng ứng dụng đó rồi thử lại.'
              : 'Không mở được camera. Hãy kiểm tra quyền camera và thử lại.');
      }
      setFaceCameraStream(stream);
      try {
        await new Promise<void>(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));
        const video = faceVideoRef.current;
        if (!video) throw new Error('Không hiển thị được camera. Hãy thử lại và cấp quyền camera cho trình duyệt.');
        video.srcObject = stream;
        video.muted = true;
        await video.play();
        await new Promise<void>((resolve, reject) => {
          if (video.readyState >= HTMLMediaElement.HAVE_CURRENT_DATA) resolve();
          else {
            video.onloadeddata = () => resolve();
            window.setTimeout(() => reject(new Error('Camera chưa sẵn sàng. Hãy giữ màn hình mở và thử lại.')), 8000);
          }
        });
        const frames: string[] = [];
        for (let index = 0; index < 5; index += 1) {
          if (index > 0) await new Promise(resolve => window.setTimeout(resolve, 550));
          if (video.videoWidth === 0 || video.videoHeight === 0) throw new Error('Không đọc được hình từ camera. Hãy thử lại.');
          const canvas = document.createElement('canvas');
          const scale = Math.min(1, 720 / Math.max(video.videoWidth, video.videoHeight));
          canvas.width = Math.round(video.videoWidth * scale);
          canvas.height = Math.round(video.videoHeight * scale);
          const context = canvas.getContext('2d');
          if (!context) throw new Error('Không thể xử lý ảnh từ camera.');
          context.drawImage(video, 0, 0, canvas.width, canvas.height);
          frames.push(canvas.toDataURL('image/jpeg', 0.78));
          setFaceScanProgress(index + 1);
        }
        return frames;
      } finally {
        stream.getTracks().forEach(track => track.stop());
        setFaceCameraStream(null);
      }
    };

    const runVerification = async () => {
      try {
        setStatus('running');
        setErrorMessage('');
        setStep(1);
        const session = await hrmApi.startAttendanceVerification(action);
        setStep(2);
        const context = await hrmApi.attendanceVerificationContext();
        await hrmApi.verifyAttendanceWifi(session.id, context.observedNetworkReference);
        setStep(3);
        await hrmApi.verifyAttendanceGps(session.id, await readGps());
        setStep(4);
        setFaceScanProgress(0);
        const probeFrames = await captureFace();
        await hrmApi.verifyAttendanceFace(session.id, probeFrames);
        setStep(5);
        await hrmApi.commitAttendanceVerification(session.id);
        setStatus('success');
        toast.success(`Đã ghi nhận ${actionLabel} thành công.`);
      } catch (err) {
        const message = err instanceof Error ? err.message : 'Không thể lưu lượt chấm công.';
        setStatus('error');
        setErrorMessage(message);
        toast.error(message);
      }
    };

    void runVerification();
  }, [action, actionLabel, retryNonce]);

  const labels = ['Khởi tạo', 'Wi-Fi', 'GPS', 'Quét khuôn mặt', 'Ghi nhận'];
  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader eyebrow="XÁC MINH CHẤM CÔNG" title="Xác minh chấm công" description="Hoàn tất Wi-Fi, GPS và khuôn mặt trước khi ghi nhận giờ công." breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Chấm công', to: '/personal/attendance' }, { label: 'Xác minh' }]} />
      <section className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-6">
        <div className="grid grid-cols-2 md:grid-cols-5 gap-2 text-center text-xs font-bold">
          {labels.map((label, index) => <div key={label} className={`p-3 rounded-xl border ${step >= index + 1 ? 'bg-slate-900 text-white border-slate-900' : 'bg-slate-50 text-slate-400 border-slate-200'}`}>{index + 1}. {label}</div>)}
        </div>
        {status === 'running' && step === 4 && (
          <div className="mx-auto max-w-md overflow-hidden rounded-2xl border border-blue-200 bg-slate-950 shadow-sm">
            <div className="aspect-[4/3] bg-slate-900">
              <video ref={faceVideoRef} autoPlay muted playsInline className="h-full w-full object-cover" aria-label="Camera quét khuôn mặt" />
            </div>
            <div className="space-y-2 p-4 text-center text-white">
              <p className="font-semibold">Đang quét khuôn mặt tự động</p>
              <p className="text-xs text-slate-300">Giữ mặt trong khung hình, đủ sáng; nhìn thẳng rồi quay nhẹ đầu trái/phải khi máy quét.</p>
              <div className="flex justify-center gap-1.5" aria-label={`Đã chụp ${faceScanProgress} trên 5 khung hình`}>
                {Array.from({ length: 5 }, (_, index) => <span key={index} className={`h-2 w-8 rounded-full ${faceScanProgress > index ? 'bg-emerald-400' : 'bg-slate-600'}`} />)}
              </div>
            </div>
          </div>
        )}
        <div className="bg-slate-50 border border-slate-200 rounded-xl p-8 text-center space-y-4 max-w-lg mx-auto">
          {status === 'error' ? (
            <>
              <RefreshCw className="w-12 h-12 text-rose-600 mx-auto" />
              <h2 className="text-lg font-bold text-slate-900">Không lưu được lượt chấm công</h2>
              <p className="text-xs text-slate-500">{errorMessage}</p>
              <div className="flex flex-wrap justify-center gap-3 pt-2"><button type="button" onClick={() => { startedRef.current = false; setStep(1); setRetryNonce(value => value + 1); }} className="px-6 py-3 rounded-xl bg-slate-900 text-white font-bold text-xs shadow">Thử lại</button><Link to="/personal/attendance" className="inline-block px-6 py-3 rounded-xl bg-white border border-slate-300 text-slate-800 font-bold text-xs shadow-sm">Quay về Chấm công</Link></div>
            </>
          ) : status === 'running' ? (
            <>
              <ShieldCheck className="w-12 h-12 text-slate-900 mx-auto" />
              <h2 className="text-lg font-bold text-slate-900">{step === 1 ? 'Đang khởi tạo phiên...' : step === 4 ? 'Đang quét khuôn mặt...' : step < 5 ? `Đang xác minh bước ${step - 1}/3` : `Đang ghi nhận lượt ${actionLabel}...`}</h2>
              <p className="text-xs text-slate-500">{step < 5 ? 'Sau khi GPS hợp lệ, camera sẽ tự bật để quét liên tục khuôn mặt.' : 'Đang lưu dữ liệu chấm công lên hệ thống.'}</p>
              <RefreshCw className="w-6 h-6 animate-spin text-slate-900 mx-auto" />
            </>
          ) : (
            <>
              <CheckCircle2 className="w-12 h-12 text-emerald-600 mx-auto" />
              <h2 className="text-lg font-bold text-slate-900">{status === 'success' ? `Đã ghi nhận ${actionLabel} thành công!` : `Đang lưu lượt ${actionLabel}...`}</h2>
              <p className="text-xs text-slate-500">Lượt chấm công cùng bằng chứng Wi-Fi, GPS và khuôn mặt đã được lưu trên HRM API.</p>
              <Link to="/personal/attendance" className="inline-block px-6 py-3 rounded-xl bg-slate-900 text-white font-bold text-xs shadow">Quay về Chấm công</Link>
            </>
          )}
        </div>
      </section>
    </main>
  );
}

// ============================================================================
// 5. Chi Tiết Bản Ghi Chấm Công (/personal/attendance/:recordId)
// ============================================================================
export function EmployeeAttendanceDetailPage() {
  const { recordId } = useParams();
  const now = new Date();
  const from = `${now.getFullYear()}-01-01`;
  const to = `${now.getFullYear()}-12-31`;
  const attendance = useOwnAttendance(from, to);
  const record = attendance.data?.items.find((item) => item.id === recordId);
  const checkIn = record?.checkInAt ? new Date(record.checkInAt) : null;
  const checkOut = record?.checkOutAt ? new Date(record.checkOutAt) : null;
  const totalHours = checkIn && checkOut ? ((checkOut.getTime() - checkIn.getTime()) / 3600000).toFixed(1) : '—';

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow={`BẢN GHI ${recordId ?? ''}`}
        title="Chi tiết lượt chấm công"
        description="Thông tin chi tiết thời gian, nguồn xác minh và nhật ký sự kiện."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Lịch sử', to: '/personal/attendance/history' }, { label: 'Chi tiết bản ghi' }]}
      />

      <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-6">
        <div className="flex items-center justify-between pb-4 border-b border-slate-100">
          <div>
            <span className="text-xs text-slate-500 font-bold uppercase">MÃ BẢN GHI</span>
            <h2 className="text-lg font-bold text-slate-900">{recordId ?? '—'}</h2>
          </div>
          <StatusBadge status={record?.state ?? (attendance.isLoading ? 'Đang tải' : 'Không tìm thấy')} />
        </div>

        {attendance.isLoading ? (
          <div className="p-10 text-center text-sm text-slate-500">Đang tải chi tiết bản ghi...</div>
        ) : !record ? (
          <div className="p-10 rounded-xl border border-dashed border-slate-300 bg-slate-50 text-center text-sm text-slate-500">
            Không tìm thấy bản ghi này trong dữ liệu chấm công năm hiện tại.
          </div>
        ) : (
          <>
        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-xs">
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
            <span className="text-slate-500 font-medium">Giờ vào thực tế</span>
            <div className="text-base font-bold text-slate-900">
              {checkIn ? checkIn.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', second: '2-digit' }) : '—'}
            </div>
            <span className="text-[11px] text-slate-500 font-semibold">{labelAttendanceSource(record.sourceType)}</span>
          </div>

          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
            <span className="text-slate-500 font-medium">Giờ ra thực tế</span>
            <div className="text-base font-bold text-slate-900">
              {checkOut ? checkOut.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', second: '2-digit' }) : '—'}
            </div>
            <span className="text-[11px] text-slate-500 font-semibold">{checkOut ? 'Đã ghi nhận ra ca' : 'Chưa có lượt ra ca'}</span>
          </div>

          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
            <span className="text-slate-500 font-medium">Tổng thời gian công</span>
            <div className="text-base font-bold text-slate-900">{totalHours} {totalHours !== '—' ? 'giờ' : ''}</div>
            <span className="text-[11px] text-slate-500 font-medium">{record.businessDate}</span>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs">
          <div className="rounded-xl border border-slate-200 bg-white p-4">
            <span className="font-bold uppercase text-slate-500">Phương thức chấm công</span>
            <p className="mt-2 text-sm font-bold text-slate-900">{labelAttendanceSource(record.sourceType)}</p>
            <p className="mt-1 text-slate-500">Nguồn ghi nhận được lưu cùng bản ghi để phục vụ đối soát khi cần xử lý log.</p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-4">
            <span className="font-bold uppercase text-slate-500">Lịch sử chỉnh sửa</span>
            <p className="mt-2 text-sm font-bold text-slate-900">Chưa có chỉnh sửa</p>
            <p className="mt-1 text-slate-500">Nếu có yêu cầu xử lý log, trạng thái sẽ được hiển thị trong hàng đợi xử lý.</p>
          </div>
        </div>

        <div className="pt-4 border-t border-slate-100 flex justify-end">
          <Link
            to="/personal/attendance/log-processing"
            className="px-5 py-2.5 rounded-xl bg-slate-900 text-white font-bold text-xs hover:bg-slate-800 transition-all shadow"
          >
            Yêu cầu xử lý / điều chỉnh log này
          </Link>
        </div>
          </>
        )}
      </div>
    </main>
  );
}

// ============================================================================
// 7. Nghỉ Phép (/personal/leave)
// ============================================================================
export function EmployeeLeavePage() {
  const navigate = useNavigate();
  const requests = useOwnLeaveRequests();
  const balances = useOwnLeaveBalances();

  const items = requests.data?.items ?? [];
  const annualBalance = balances.data?.items.find((b) => b.leaveType === 'Annual')?.availableQuantity;

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="QUẢN LÝ NGHỈ PHÉP"
        title="Danh sách đơn nghỉ phép"
        description="Theo dõi đơn nghỉ theo 2 bước: Quản lý trực tiếp duyệt trước, HR duyệt cuối."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Nghỉ phép' }]}
        action={
          <Link
            to="/personal/leave/new"
            className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-slate-900 text-white font-bold text-xs hover:bg-slate-800 transition-all shadow"
          >
            <Umbrella className="w-4 h-4" />
            <span>Tạo yêu cầu nghỉ phép</span>
          </Link>
        }
      />

      {/* KPI Overview Bar */}
      <section className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div className="bg-white rounded-xl p-5 border border-slate-200 shadow-sm">
          <span className="text-xs font-bold text-slate-500 uppercase">Phép năm còn lại (HR)</span>
          <div className="text-2xl font-extrabold text-slate-900 mt-2">{annualBalance === undefined ? '—' : `${annualBalance} ngày`}</div>
          <p className="mt-1 text-[11px] text-slate-500">Chu kỳ cộng phép do HR thiết lập</p>
        </div>

        <div className="bg-white rounded-xl p-5 border border-slate-200 shadow-sm">
          <span className="text-xs font-bold text-slate-500 uppercase">Đơn đang chờ duyệt</span>
          <div className="text-2xl font-extrabold text-slate-900 mt-2">{items.filter((i) => i.status === 'Submitted').length} đơn</div>
        </div>

        <div className="bg-white rounded-xl p-5 border border-slate-200 shadow-sm">
          <span className="text-xs font-bold text-slate-500 uppercase">Đơn đã phê duyệt</span>
          <div className="text-2xl font-extrabold text-slate-900 mt-2">{items.filter((i) => i.status === 'Approved').length} đơn</div>
        </div>
      </section>

      {/* Leave Requests Cards Grid */}
      <section className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {items.length === 0 ? (
          <div className="col-span-full bg-white rounded-2xl border border-slate-200 p-12 text-center text-slate-500 text-sm">
            Chưa có yêu cầu nghỉ phép nào được khởi tạo.
          </div>
        ) : (
          items.map((item) => (
            <div
              key={item.id}
              onClick={() => navigate(`/personal/leave/${item.id}`)}
              className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm hover:border-slate-900 hover:shadow-md transition-all cursor-pointer space-y-4"
            >
              <div className="flex items-center justify-between">
                <span className="text-xs font-extrabold text-slate-900">{item.id}</span>
                <StatusBadge status={item.status} />
              </div>

              <div>
                <strong className="block text-sm text-slate-900">{labelLeaveType(item.leaveType)} ({item.quantity} ngày)</strong>
                <span className="text-xs text-slate-500 mt-0.5 block">{item.startDate} ➔ {item.endDate}</span>
              </div>

              <p className="text-xs text-slate-600 line-clamp-2 bg-slate-50 p-2.5 rounded-lg border border-slate-100">
                {item.reason || 'Không có ghi chú thêm.'}
              </p>
            </div>
          ))
        )}
      </section>
    </main>
  );
}

// ============================================================================
// 8. Số Dư Phép (/personal/leave/balance)
// ============================================================================
export function EmployeeLeaveBalancePage() {
  const balancesQuery = useOwnLeaveBalances();
  const balances = balancesQuery.data?.items ?? [];

  const items = balances;
  const labels = leaveTypeLabels;

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="SỐ DƯ NGHỈ PHÉP"
        title="Số dư ngày phép"
        description="Chi tiết số ngày phép còn lại theo từng danh mục trong kỳ."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Nghỉ phép', to: '/personal/leave' }, { label: 'Số dư phép' }]}
      />

      <section className="rounded-2xl border border-blue-100 bg-blue-50 p-4 text-sm text-blue-900">
        <strong>Cách cộng phép năm</strong>
        <p className="mt-1 text-xs text-blue-800">
          Số dư và chu kỳ cộng phép do HR thiết lập. Chính sách có thể cộng theo tháng, cộng dồn trong năm hoặc theo quy định riêng; màn hình này không tự áp dụng định mức mặc định.
        </p>
      </section>

      <section className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        {balancesQuery.isLoading ? (
          <div className="col-span-full rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">Đang tải số dư do HR thiết lập...</div>
        ) : items.length === 0 ? (
          <div className="col-span-full rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">HR chưa thiết lập số dư phép cho bạn.</div>
        ) : items.map((item) => (
          <div key={item.id} className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-3">
            <div className="flex items-center justify-between">
              <span className="text-xs font-bold text-slate-500 uppercase">{labels[item.leaveType] ?? item.leaveType}</span>
              <Umbrella className="w-5 h-5 text-slate-900" />
            </div>
            <div className="text-3xl font-extrabold text-slate-900">{item.availableQuantity} <span className="text-xs font-normal text-slate-500">ngày</span></div>
            <p className="text-xs text-slate-500">Số ngày còn lại trong kỳ hiện tại</p>
          </div>
        ))}
      </section>
    </main>
  );
}

// ============================================================================
// 9. Tạo Yêu Cầu Nghỉ Phép (/personal/leave/new)
// ============================================================================
export function EmployeeLeaveFormPage() {
  const [reason, setReason] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [leaveType, setLeaveType] = useState('Annual');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');

  const submit = useSubmitLeave();
  const balancesQuery = useOwnLeaveBalances();

  const leaveTypesMap: Record<string, { label: string; description: string; icon: typeof Umbrella }> = {
    Annual: { label: 'Nghỉ phép năm', description: 'Trừ vào số dư phép năm hiện có', icon: Umbrella },
    Sick: { label: 'Nghỉ ốm đau', description: 'Theo xác nhận y tế', icon: Clock3 },
    Maternity: { label: 'Nghỉ thai sản', description: 'Chế độ thai sản quy định', icon: CalendarDays },
    Unpaid: { label: 'Nghỉ không lương', description: 'Nghỉ việc riêng không hưởng lương', icon: FileText },
  };

  const annualBalance = balancesQuery.data?.items.find((b) => b.leaveType === 'Annual')?.availableQuantity;

  const isValidRange = startDate.length > 0 && endDate.length > 0 && endDate >= startDate;
  const quantity = isValidRange
    ? Math.max(1, Math.round((new Date(`${endDate}T00:00:00`).getTime() - new Date(`${startDate}T00:00:00`).getTime()) / 86_400_000) + 1)
    : 0;

  const isReasonValid = reason.trim().length >= 10;

  const handleSubmit = async () => {
    try {
      await submit.mutateAsync({ leaveType, startDate, endDate, quantity, reason: reason.trim() });
      setSubmitted(true);
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Không thể gửi đơn xin nghỉ.');
    }
  };

  if (submitted) {
    return (
      <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
        <div className="bg-white rounded-2xl border border-slate-200 p-8 shadow-sm text-center max-w-md mx-auto space-y-4">
          <CheckCircle2 className="w-12 h-12 text-emerald-600 mx-auto" />
          <h1 className="text-xl font-bold text-slate-900">Đã gửi đơn xin nghỉ phép thành công!</h1>
          <p className="text-xs text-slate-500">Yêu cầu đã được khởi tạo và chuyển tới Quản lý trực tiếp để xem xét.</p>
          <div className="pt-2 flex justify-center gap-3">
            <button onClick={() => setSubmitted(false)} className="px-5 py-2.5 rounded-xl bg-slate-900 text-white font-bold text-xs">
              Tạo đơn khác
            </button>
            <Link to="/personal/leave" className="px-5 py-2.5 rounded-xl bg-white border border-slate-300 font-bold text-xs text-slate-700">
              Về danh sách đơn
            </Link>
          </div>
        </div>
      </main>
    );
  }

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="YÊU CẦU MỚI"
        title="Đăng ký nghỉ phép"
        description="Số dư ngày phép sẽ tự động cập nhật sau khi đơn được phê duyệt."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Nghỉ phép', to: '/personal/leave' }, { label: 'Tạo đơn mới' }]}
      />

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-6">
          {/* Section 1 */}
          <div className="space-y-3">
            <label className="text-xs font-bold text-slate-900 uppercase">1. Chọn loại nghỉ phép</label>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              {Object.entries(leaveTypesMap).map(([key, config]) => {
                const IconComp = config.icon;
                const isSelected = leaveType === key;
                return (
                  <button
                    key={key}
                    type="button"
                    onClick={() => setLeaveType(key)}
                    className={`flex items-start gap-3 p-4 rounded-xl border text-left transition-all ${
                      isSelected ? 'border-slate-900 bg-slate-50 ring-1 ring-slate-900' : 'border-slate-200 bg-white hover:border-slate-300'
                    }`}
                  >
                    <div className={`p-2 rounded-lg border ${isSelected ? 'bg-slate-900 text-white border-slate-900' : 'bg-slate-100 text-slate-700 border-slate-200'}`}>
                      <IconComp className="w-4 h-4" />
                    </div>
                    <div>
                      <strong className="block text-xs text-slate-900">{config.label}</strong>
                      <span className="text-[11px] text-slate-500">{config.description}</span>
                    </div>
                  </button>
                );
              })}
            </div>
          </div>

          {/* Section 2 */}
          <div className="space-y-3">
            <label className="text-xs font-bold text-slate-900 uppercase">2. Thời gian nghỉ</label>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-[11px] font-medium text-slate-500 mb-1">Từ ngày</label>
                <input
                  type="date"
                  value={startDate}
                  onChange={(e) => setStartDate(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
                />
              </div>
              <div>
                <label className="block text-[11px] font-medium text-slate-500 mb-1">Đến ngày</label>
                <input
                  type="date"
                  value={endDate}
                  onChange={(e) => setEndDate(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
                />
              </div>
            </div>

            {isValidRange && (
              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs font-bold text-slate-900">
                Tổng số ngày đăng ký: {quantity} ngày
              </div>
            )}
          </div>

          {/* Section 3 */}
          <div className="space-y-2">
            <div className="flex justify-between items-center">
              <label className="text-xs font-bold text-slate-900 uppercase">3. Lý do nghỉ phép</label>
              <span className={`text-[10px] font-bold ${isReasonValid ? 'text-emerald-600' : 'text-slate-400'}`}>
                {reason.trim().length}/10 ký tự tối thiểu
              </span>
            </div>
            <textarea
              rows={4}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Nhập lý do cụ thể và kế hoạch bàn giao công việc..."
              className="w-full p-3 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
            />
          </div>

          <div className="pt-2 flex justify-end gap-3">
            <button onClick={handleSubmit} disabled={!isReasonValid || !isValidRange} className="px-6 py-3 rounded-xl bg-slate-900 text-white font-bold text-xs hover:bg-slate-800 disabled:opacity-50 transition-all shadow">
              Gửi yêu cầu
            </button>
          </div>
        </div>

        {/* Sidebar Summary */}
        <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-4">
          <h3 className="text-xs font-bold tracking-wider text-slate-900 uppercase">TÓM TẮT ĐƠN NGHỈ</h3>
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2">
            <div className="text-xs font-bold text-slate-900">{leaveTypesMap[leaveType]?.label}</div>
            <div className="text-2xl font-extrabold text-slate-900">{quantity} ngày</div>
            <div className="text-xs text-slate-500">{startDate} ➔ {endDate}</div>
          </div>
          <div className="text-xs text-slate-500 pt-2 border-t border-slate-100">
            Số dư phép năm còn lại: <strong>{annualBalance === undefined ? 'HR chưa thiết lập' : `${annualBalance} ngày`}</strong>
          </div>
        </div>
      </div>
    </main>
  );
}

// ============================================================================
// 10. Chi Tiết Yêu Cầu Nghỉ Phép (/personal/leave/:requestId)
// ============================================================================
export function EmployeeLeaveDetailPage() {
  const { requestId } = useParams();
  const requests = useOwnLeaveRequests();
  const item = requestId ? requests.data?.items.find((entry) => entry.id === requestId) : undefined;

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow={`MÃ ĐƠN ${requestId ?? '—'}`}
        title="Chi tiết đơn nghỉ phép"
        description="Thông tin tiến trình phê duyệt và lịch sử phản hồi."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Nghỉ phép', to: '/personal/leave' }, { label: 'Chi tiết đơn' }]}
      />

      <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-6">
        <div className="flex items-center justify-between pb-4 border-b border-slate-100">
          <div>
            <h2 className="text-lg font-bold text-slate-900">{item ? labelLeaveType(item.leaveType) : 'Chưa có dữ liệu'}</h2>
            <p className="text-xs text-slate-500">{item ? `${item.startDate} ➔ ${item.endDate} (${item.quantity} ngày)` : 'Đơn nghỉ phép không tồn tại hoặc chưa tải được.'}</p>
          </div>
          {item && <StatusBadge status={item.status} />}
        </div>

        <div className="bg-slate-50 rounded-xl p-4 border border-slate-200 space-y-1">
          <span className="text-xs font-bold text-slate-500 uppercase">Lý do xin nghỉ</span>
          <p className="text-xs text-slate-900 font-medium">{item?.reason || 'Chưa có dữ liệu lý do.'}</p>
        </div>

        {item && (
          <section className="grid grid-cols-1 sm:grid-cols-3 gap-3" aria-label="Tiến trình phê duyệt">
            {[
              ['1', 'Nhân viên gửi đơn', true],
              ['2', 'Quản lý trực tiếp duyệt', ['ManagerApproved', 'Approved'].includes(item.status)],
              ['3', 'HR duyệt cuối', item.status === 'Approved'],
            ].map(([step, label, complete]) => (
              <div key={String(step)} className={`rounded-xl border p-3 ${complete ? 'border-emerald-200 bg-emerald-50' : 'border-slate-200 bg-slate-50'}`}>
                <div className="text-[11px] font-bold uppercase text-slate-500">Bước {step}</div>
                <div className="mt-1 text-xs font-bold text-slate-900">{label}</div>
                <div className={`mt-1 text-[11px] font-semibold ${complete ? 'text-emerald-700' : 'text-slate-500'}`}>
                  {complete ? 'Đã hoàn tất' : 'Đang chờ xử lý'}
                </div>
              </div>
            ))}
          </section>
        )}
      </div>
    </main>
  );
}

// ============================================================================
// 11. Phiếu Lương (/personal/payslips)
// ============================================================================
export function EmployeePayslipsPage() {
  const navigate = useNavigate();
  const [year, setYear] = useState(new Date().getFullYear());
  const apiPayslips = useOwnPayslips(year);

  const payslipsList = (apiPayslips.data?.items ?? []).map((item) => ({
        id: item.id,
        monthYear: `Tháng ${String(item.month).padStart(2, '0')}/${item.year}`,
        period: `${item.periodStart} – ${item.periodEnd}`,
        grossAmount: item.grossAmount,
        deductions: item.deductions,
        netAmount: item.netAmount,
        status: item.status,
      }));

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="TÀI CHÍNH CÁ NHÂN"
        title="Phiếu lương cá nhân"
        description="Nhật ký phiếu lương bảo mật theo từng kỳ thanh toán chính thức."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Phiếu lương' }]}
        action={
          <select
            value={year}
            onChange={(event) => setYear(Number(event.target.value))}
            className="px-3 py-2 rounded-xl border border-slate-300 bg-white text-xs font-bold text-slate-700"
            aria-label="Lọc phiếu lương theo năm"
          >
            {[new Date().getFullYear(), new Date().getFullYear() - 1, new Date().getFullYear() - 2].map((item) => (
              <option value={item} key={item}>Năm {item}</option>
            ))}
          </select>
        }
      />

      <section className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div className="bg-white rounded-xl border border-slate-200 p-5 shadow-sm">
          <span className="text-xs font-bold uppercase text-slate-500">Tổng số kỳ</span>
          <div className="mt-2 text-2xl font-extrabold text-slate-900">{payslipsList.length}</div>
        </div>
        <div className="bg-white rounded-xl border border-slate-200 p-5 shadow-sm">
          <span className="text-xs font-bold uppercase text-slate-500">Kỳ gần nhất</span>
          <div className="mt-2 text-base font-extrabold text-slate-900">{payslipsList[0]?.monthYear ?? 'Chưa có'}</div>
        </div>
        <div className="bg-white rounded-xl border border-slate-200 p-5 shadow-sm">
          <span className="text-xs font-bold uppercase text-slate-500">Trạng thái dữ liệu</span>
          <div className="mt-2"><StatusBadge status={apiPayslips.isLoading ? 'Đang tải' : payslipsList.length ? 'Đã chốt' : 'Không có dữ liệu'} /></div>
        </div>
      </section>

      <section className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
        {apiPayslips.isLoading ? (
          <div className="p-12 text-center text-sm text-slate-500">Đang tải phiếu lương...</div>
        ) : payslipsList.length === 0 ? (
          <div className="p-12 text-center text-sm text-slate-500">Chưa có phiếu lương được phát hành trong năm đã chọn.</div>
        ) : (
          <>
          <div className="md:hidden divide-y divide-slate-100">
            {payslipsList.map((p) => (
              <button
                type="button"
                key={p.id}
                onClick={() => navigate(`/personal/payslips/${p.id}`)}
                className="w-full bg-white p-4 text-left active:bg-blue-50 transition-colors"
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500">Kỳ lương</span>
                    <strong className="mt-1 block text-base text-slate-950">{p.monthYear}</strong>
                    <p className="mt-1 text-xs font-semibold text-slate-500">{p.period}</p>
                  </div>
                  <StatusBadge status={p.status} />
                </div>
                <div className="mt-4 grid grid-cols-2 gap-2">
                  <div className="rounded-lg bg-slate-50 border border-slate-200 p-3">
                    <span className="block text-[11px] font-bold text-slate-500">Tổng thu nhập</span>
                    <strong className="mt-1 block text-sm text-slate-950">{p.grossAmount.toLocaleString('vi-VN')} ₫</strong>
                  </div>
                  <div className="rounded-lg bg-blue-50 border border-blue-100 p-3">
                    <span className="block text-[11px] font-bold text-blue-700">Thực nhận</span>
                    <strong className="mt-1 block text-sm text-blue-900">{p.netAmount.toLocaleString('vi-VN')} ₫</strong>
                  </div>
                </div>
                <div className="mt-3 flex items-center justify-between text-xs font-bold text-blue-700">
                  <span>Xem chi tiết</span>
                  <ChevronRight className="w-4 h-4" />
                </div>
              </button>
            ))}
          </div>
          <div className="hidden md:block overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider">
                <tr>
                  <th className="p-4">Kỳ lương</th>
                  <th className="p-4">Tổng thu nhập</th>
                  <th className="p-4">Khấu trừ</th>
                  <th className="p-4">Thực nhận</th>
                  <th className="p-4">Trạng thái</th>
                  <th className="p-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 font-medium text-slate-900">
                {payslipsList.map((p) => (
                  <tr key={p.id} className="hover:bg-slate-50 cursor-pointer" onClick={() => navigate(`/personal/payslips/${p.id}`)}>
                    <td className="p-4">
                      <strong className="block text-sm text-slate-900">{p.monthYear}</strong>
                      <span className="text-slate-500">{p.period}</span>
                    </td>
                    <td className="p-4 font-bold">{p.grossAmount.toLocaleString('vi-VN')} ₫</td>
                    <td className="p-4">{p.deductions.toLocaleString('vi-VN')} ₫</td>
                    <td className="p-4 font-extrabold">{p.netAmount.toLocaleString('vi-VN')} ₫</td>
                    <td className="p-4"><StatusBadge status={p.status} /></td>
                    <td className="p-4 text-right">
                      <button type="button" className="text-xs font-bold text-slate-900 hover:underline">Xem chi tiết</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          </>
        )}
      </section>
    </main>
  );
}

// ============================================================================
// 12. Chi Tiết Phiếu Lương (/personal/payslips/:payslipId)
// ============================================================================
export function EmployeePayslipDetailPage() {
  const { payslipId } = useParams();
  const apiPayslip = useOwnPayslip(payslipId);
  const profile = useOwnEmployee();
  const employee = profile.data;
  const [showAmount, setShowAmount] = useState(false);

  const payslipMonth = apiPayslip.data ? `Tháng ${String(apiPayslip.data.month).padStart(2, '0')}/${apiPayslip.data.year}` : 'Chưa có dữ liệu';
  const gross = apiPayslip.data?.grossAmount;
  const deductions = apiPayslip.data?.deductions;
  const net = apiPayslip.data?.netAmount;
  const lineItems = apiPayslip.data?.lineItems ?? [];
  const salaryRows = apiPayslip.data ? [
    { label: 'Tổng thu nhập', value: gross, tone: 'income' },
    { label: 'Khấu trừ', value: deductions, tone: 'deduction' },
    { label: 'Thực nhận', value: net, tone: 'income' },
  ] : [];
  const money = (value: number | undefined) => value === undefined
    ? '—'
    : (showAmount ? `${value.toLocaleString('vi-VN')} ₫` : '•••••••• ₫');

  return (
    <main className="personal-payslip-print w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow={`PHIẾU LƯƠNG ${payslipId}`}
        title="Chi tiết phiếu lương điện tử"
        description="Dữ liệu tài chính bảo mật cá nhân theo chu kỳ chốt lương."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Phiếu lương', to: '/personal/payslips' }, { label: 'Chi tiết phiếu lương' }]}
      />

      <div className="bg-white rounded-2xl border border-slate-200 p-8 shadow-sm space-y-6">
        <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-4 border-b border-slate-900">
          <div>
            <h2 className="text-lg font-bold text-slate-900">PHIẾU LƯƠNG {payslipMonth.toUpperCase()}</h2>
            <p className="text-xs text-slate-500">
              {employee?.displayName ?? 'Chưa cập nhật'} · Mã nhân viên: {employee?.employeeNumber ?? '—'}
            </p>
          </div>
          <button
            onClick={() => setShowAmount(!showAmount)}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-xl border border-slate-300 bg-white text-xs font-bold text-slate-900"
          >
            {showAmount ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
            <span>{showAmount ? 'Ẩn số tiền' : 'Hiện số tiền'}</span>
          </button>
          <button
            type="button"
            onClick={() => {
              setShowAmount(true);
              window.setTimeout(() => window.print(), 0);
            }}
            disabled={!apiPayslip.data}
            className="inline-flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2 text-xs font-bold text-white disabled:cursor-not-allowed disabled:opacity-50"
          >
            <FileText className="h-4 w-4" /> In / lưu PDF
          </button>
        </div>

        <section className="grid grid-cols-1 md:grid-cols-3 gap-4">
          <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
            <span className="text-xs font-bold uppercase text-slate-500">Tổng thu nhập</span>
            <div className="mt-2 text-xl font-extrabold text-slate-900">{money(gross)}</div>
          </div>
          <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
            <span className="text-xs font-bold uppercase text-slate-500">Khấu trừ</span>
            <div className="mt-2 text-xl font-extrabold text-slate-900">{money(deductions)}</div>
          </div>
          <div className="rounded-xl border border-slate-900 bg-slate-900 p-4 text-white">
            <span className="text-xs font-bold uppercase text-slate-300">Thực nhận</span>
            <div className="mt-2 text-xl font-extrabold">{money(net)}</div>
          </div>
        </section>

        <section className="rounded-xl border border-slate-200 overflow-hidden">
          <div className="grid grid-cols-12 bg-slate-50 px-4 py-3 text-xs font-bold uppercase text-slate-500">
            <span className="col-span-8">Khoản mục</span>
            <span className="col-span-4 text-right">Số tiền</span>
          </div>
          {salaryRows.length === 0 ? (
            <div className="p-8 text-center text-sm text-slate-500">Chưa có phiếu lương được HR phát hành.</div>
          ) : salaryRows.map((row) => (
            <div key={row.label} className="grid grid-cols-12 px-4 py-3 border-t border-slate-100 text-sm">
              <span className="col-span-8 font-medium text-slate-800">{row.label}</span>
              <span className={`col-span-4 text-right font-bold ${row.tone === 'deduction' ? 'text-rose-700' : 'text-slate-900'}`}>
                {row.tone === 'deduction' && showAmount ? '-' : ''}{money(row.value)}
              </span>
            </div>
          ))}
          <div className="grid grid-cols-12 px-4 py-4 border-t border-slate-900 bg-slate-50 text-sm">
            <span className="col-span-8 font-extrabold text-slate-900">Tổng thực nhận</span>
            <span className="col-span-4 text-right font-extrabold text-slate-900">{money(net)}</span>
          </div>
        </section>

        <section className="rounded-xl border border-slate-200 overflow-hidden">
          <div className="border-b border-slate-200 bg-white px-4 py-4">
            <h3 className="font-bold text-slate-900">Chi tiết các khoản tính lương</h3>
            <p className="mt-1 text-xs leading-5 text-slate-500">
              Gồm lương cơ bản, khoản từ chính sách và các khoản khấu trừ đã được tính vào phiếu này.
            </p>
          </div>
          <div className="grid grid-cols-12 bg-slate-50 px-4 py-3 text-[11px] font-bold uppercase text-slate-500">
            <span className="col-span-7">Khoản lương / chính sách</span>
            <span className="col-span-2 text-center">Loại</span>
            <span className="col-span-3 text-right">Số tiền</span>
          </div>
          {apiPayslip.isLoading ? (
            <div className="p-5 text-center text-sm text-slate-500">Đang tải chi tiết khoản lương…</div>
          ) : !apiPayslip.data ? (
            <div className="p-5 text-center text-sm text-slate-500">Không tải được chi tiết phiếu lương.</div>
          ) : lineItems.length === 0 ? (
            <div className="p-5 text-center text-sm text-slate-500">Phiếu lương này chưa có dòng khoản mục chi tiết.</div>
          ) : lineItems.map((line) => {
            const isDeduction = line.category.toLowerCase() === 'deduction';
            const categoryLabel = isDeduction ? 'Khấu trừ'
              : line.category.toLowerCase() === 'earning' ? 'Thu nhập'
              : line.category.toLowerCase() === 'employercost' ? 'Chi phí công ty'
              : 'Thông tin';
            return (
              <div key={line.id} className="grid grid-cols-12 items-center gap-y-1 border-t border-slate-100 px-4 py-3 text-sm">
                <div className="col-span-7 min-w-0">
                  <div className="truncate font-semibold text-slate-800">{line.displayName}</div>
                  <div className="truncate text-[11px] text-slate-500">
                    {line.policy
                      ? `Chính sách: ${line.policy.name} · v${line.policy.versionNumber}${line.policyBranchCode ? ` · Nhánh ${line.policyBranchCode}` : ''}`
                      : line.componentCode}
                  </div>
                </div>
                <span className={`col-span-2 text-center text-[10px] font-semibold ${isDeduction ? 'text-rose-700' : 'text-slate-500'}`}>
                  {categoryLabel}
                </span>
                <span className={`col-span-3 text-right font-bold ${isDeduction ? 'text-rose-700' : 'text-slate-900'}`}>
                  {isDeduction && showAmount && line.amount > 0 ? '−' : ''}{money(line.amount)}
                </span>
              </div>
            );
          })}
        </section>

        <p className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-xs leading-6 text-slate-600">
          Phiếu lương chỉ hiển thị phiên bản đã phát hành chính thức. Các khoản thu nhập, khấu trừ và thực nhận được tổng hợp từ kỳ lương đã chốt.
        </p>
      </div>
    </main>
  );
}

// ============================================================================
// 13. Thông Báo (/personal/notifications)
// ============================================================================
export function EmployeeNotificationsPage() {
  return <NotificationInbox title="Trung tâm thông báo cá nhân" description="Thông báo nghiệp vụ dành riêng cho bạn trong vai trò nhân viên." audienceActor="Employee"/>;
}

// ============================================================================
// 14. Hồ Sơ Cá Nhân (/personal/profile)
// ============================================================================
export function EmployeeProfilePage() {
  const profile = useOwnEmployee();
  const employee = profile.data;
  const faceVideoRef = useRef<HTMLVideoElement>(null);
  const [faceDialogOpen, setFaceDialogOpen] = useState(false);
  const [faceCameraStream, setFaceCameraStream] = useState<MediaStream | null>(null);
  const [faceImageDataUrl, setFaceImageDataUrl] = useState('');
  const [faceCameraError, setFaceCameraError] = useState('');
  const [faceConsentConfirmed, setFaceConsentConfirmed] = useState(false);
  const [faceEnrollmentSaving, setFaceEnrollmentSaving] = useState(false);
  const [faceResetRequestSaving, setFaceResetRequestSaving] = useState(false);
  const [profileRequestOpen, setProfileRequestOpen] = useState(false);
  const [faceResetRequestOpen, setFaceResetRequestOpen] = useState(false);
  const [requestPersonalEmail, setRequestPersonalEmail] = useState('');
  const [requestPersonalPhone, setRequestPersonalPhone] = useState('');
  const [requestNote, setRequestNote] = useState('');

  useEffect(() => {
    if (faceVideoRef.current && faceCameraStream)
      faceVideoRef.current.srcObject = faceCameraStream;
  }, [faceCameraStream]);

  useEffect(() => () => {
    faceCameraStream?.getTracks().forEach((track) => track.stop());
  }, [faceCameraStream]);

  const closeFaceDialog = () => {
    faceCameraStream?.getTracks().forEach((track) => track.stop());
    setFaceCameraStream(null);
    setFaceDialogOpen(false);
    setFaceImageDataUrl('');
    setFaceCameraError('');
    setFaceConsentConfirmed(false);
  };

  const openFaceDialog = () => {
    setFaceImageDataUrl('');
    setFaceCameraError('');
    setFaceConsentConfirmed(false);
    setFaceDialogOpen(true);
  };

  const openProfileRequest = () => {
    setRequestPersonalEmail(employee?.personalEmail ?? '');
    setRequestPersonalPhone(employee?.personalPhone ?? '');
    setRequestNote('');
    setProfileRequestOpen(true);
  };

  const showPrototypeNotice = () => {
    toast.info('Đây mới là giao diện mẫu. Yêu cầu chưa được gửi và thông tin chưa được lưu.');
    setProfileRequestOpen(false);
    setFaceResetRequestOpen(false);
  };

  const startFaceCamera = async () => {
    if (!window.isSecureContext || !navigator.mediaDevices?.getUserMedia) {
      setFaceCameraError('Trình duyệt chỉ cho phép dùng camera qua HTTPS hoặc localhost. Hãy mở hệ thống bằng HTTPS rồi thử lại.');
      return;
    }
    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: false,
        video: { facingMode: 'user', width: { ideal: 1280 }, height: { ideal: 960 } },
      });
      setFaceCameraError('');
      setFaceCameraStream(stream);
    } catch {
      setFaceCameraError('Không mở được camera. Hãy cấp quyền camera cho trình duyệt và thử lại.');
    }
  };

  const captureFaceImage = () => {
    const video = faceVideoRef.current;
    if (!video || video.videoWidth === 0 || video.videoHeight === 0) {
      setFaceCameraError('Camera chưa sẵn sàng. Vui lòng đợi hình ảnh hiện lên rồi thử lại.');
      return;
    }
    const canvas = document.createElement('canvas');
    const maxSide = 1280;
    const scale = Math.min(1, maxSide / Math.max(video.videoWidth, video.videoHeight));
    canvas.width = Math.round(video.videoWidth * scale);
    canvas.height = Math.round(video.videoHeight * scale);
    const context = canvas.getContext('2d');
    if (!context) {
      setFaceCameraError('Không xử lý được ảnh từ camera. Vui lòng thử lại.');
      return;
    }
    context.drawImage(video, 0, 0, canvas.width, canvas.height);
    setFaceImageDataUrl(canvas.toDataURL('image/jpeg', 0.86));
    faceCameraStream?.getTracks().forEach((track) => track.stop());
    setFaceCameraStream(null);
    setFaceCameraError('');
  };

  const submitFaceEnrollment = async () => {
    if (!faceImageDataUrl || !faceConsentConfirmed || faceEnrollmentSaving) return;
    setFaceEnrollmentSaving(true);
    try {
      await hrmApi.enrollOwnFace(faceImageDataUrl, true);
      await profile.refetch();
      closeFaceDialog();
      toast.success('Đăng ký khuôn mặt lần đầu thành công. Bạn không thể tự sửa hoặc đăng ký lại.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể đăng ký khuôn mặt. Vui lòng thử lại.');
    } finally {
      setFaceEnrollmentSaving(false);
    }
  };

  const submitFaceResetRequest = async () => {
    const note = requestNote.trim();
    if (note.length < 5 || faceResetRequestSaving || !employee) return;
    setFaceResetRequestSaving(true);
    try {
      await hrmApi.createFaceResetRequest({ employeeName: employee.displayName, note });
      setFaceResetRequestOpen(false);
      setRequestNote('');
      toast.success('Đã gửi yêu cầu đến HR. HR sẽ xử lý đồng bộ khuôn mặt và phản hồi cho bạn.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể gửi yêu cầu đến HR.');
    } finally {
      setFaceResetRequestSaving(false);
    }
  };

  if (profile.isLoading) return <main className="mx-auto w-full max-w-5xl p-6" aria-live="polite">Đang tải hồ sơ của bạn...</main>;
  if (profile.isError || !employee) return (
    <main className="mx-auto w-full max-w-2xl p-6">
      <section className="rounded-2xl border border-rose-200 bg-white p-6 text-center shadow-sm">
        <h1 className="text-lg font-bold text-slate-900">Chưa tải được hồ sơ</h1>
        <p className="mt-2 text-sm text-slate-600">Kiểm tra kết nối rồi thử tải lại. Nếu vẫn gặp lỗi, vui lòng liên hệ HR.</p>
        <button type="button" className="btn-primary-action mt-4" onClick={() => void profile.refetch()}>Thử lại</button>
      </section>
    </main>
  );
  const initials = (employee?.displayName ?? 'NV').split(' ').slice(-2).map((p) => p[0]).join('');
  const formatDate = (value?: string | null) => value
    ? new Intl.DateTimeFormat('vi-VN', { dateStyle: 'long' }).format(new Date(`${value.slice(0, 10)}T00:00:00`))
    : 'Chưa cập nhật';
  const infoGroups = [
    {
      title: 'Thông tin cơ bản',
      rows: [
        ['Họ và tên', employee?.displayName ?? 'Chưa cập nhật'],
        ['Tên ưu tiên', employee?.preferredName ?? 'Chưa cập nhật'],
        ['Mã nhân viên', employee?.employeeNumber ?? '—'],
        ['Ngày sinh', formatDate(employee?.dateOfBirth)],
        ['Giới tính', employee?.gender || 'Chưa cập nhật'],
        ['Dân tộc', employee?.ethnicity || 'Chưa cập nhật'],
      ],
    },
    {
      title: 'Thông tin liên hệ',
      rows: [
        ['Email công việc', employee?.workEmail ?? 'Chưa cập nhật'],
        ['Điện thoại công việc', employee?.workPhone ?? 'Chưa cập nhật'],
        ['Email cá nhân', employee?.personalEmail ?? 'Chưa cập nhật'],
        ['Điện thoại cá nhân', employee?.personalPhone ?? 'Chưa cập nhật'],
        ['Địa điểm làm việc', employee?.workLocation ?? 'Chưa cập nhật'],
      ],
    },
    {
      title: 'Thông tin công việc',
      rows: [
        ['Chức vụ', employee?.jobTitle ?? 'Chưa cập nhật'],
        ['Đơn vị tổ chức', employee?.organizationName ?? 'Chưa cập nhật'],
        ['Cấp tổ chức', employee?.organizationLevel ?? 'Chưa cập nhật'],
        ['Quản lý trực tiếp', employee?.directManagerName ?? 'Chưa phân công'],
        ['Loại hình làm việc', employee?.employmentType ?? 'Chưa cập nhật'],
        ['Ngày vào làm', formatDate(employee?.employmentStartDate)],
        ['Trạng thái', employee?.employmentStatus === 'Active' ? 'Đang làm việc' : 'Ngừng hoạt động'],
        ...(employee?.employmentEndDate ? [['Ngày ngừng làm việc', formatDate(employee.employmentEndDate)] as [string, string]] : []),
        ...(employee?.inactiveReason ? [['Lý do ngừng hoạt động', employee.inactiveReason] as [string, string]] : []),
      ],
    },
  ];

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      <PageHeader
        eyebrow="HỒ SƠ NHÂN VIÊN"
        title="Thông tin cá nhân"
        description="Thông tin hồ sơ, liên hệ, đơn vị công tác và trạng thái đăng ký khuôn mặt của bạn."
        breadcrumbs={[{ label: 'Trang chủ', to: '/personal/dashboard' }, { label: 'Hồ sơ cá nhân' }]}
      />

      <section className="grid grid-cols-1 lg:grid-cols-[340px_minmax(0,1fr)] gap-6">
        <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm">
          <div className="flex flex-col items-center text-center">
            {employee?.profileImageUrl
              ? <img src={employee.profileImageUrl} alt={`Ảnh hồ sơ ${employee.displayName}`} className="w-24 h-24 rounded-full object-cover shadow" />
              : <div className="w-24 h-24 rounded-full bg-slate-900 text-white font-extrabold text-2xl flex items-center justify-center shadow">{initials}</div>}
            <h2 className="mt-4 text-xl font-bold text-slate-900">{employee?.displayName ?? 'Chưa cập nhật'}</h2>
            <p className="text-xs text-slate-500">{employee?.jobTitle ?? 'Chưa cập nhật chức danh'}</p>
            <div className="flex flex-wrap items-center justify-center gap-2 mt-3">
              <span className="px-2.5 py-1 rounded-full text-xs font-semibold bg-slate-100 text-slate-900 border border-slate-200">
                {employee?.employeeNumber ?? '—'}
              </span>
              <StatusBadge status={employee?.employmentStatus ?? 'Chưa cập nhật'} />
            </div>
          </div>

          <div className="mt-6 rounded-xl border border-slate-200 bg-slate-50 p-4 text-xs leading-6 text-slate-600">
            Hồ sơ được đọc từ dữ liệu nhân sự hiện hành. Thông tin khuôn mặt chỉ hiển thị trạng thái đăng ký, không hiển thị mã tham chiếu hay dữ liệu sinh trắc học.
          </div>
          <div className="mt-4 grid gap-2">
            <button type="button" className="btn-secondary-action w-full justify-center" onClick={openProfileRequest}>Đề nghị cập nhật thông tin</button>
            {employee?.faceEnrolled && (
              <button type="button" className="w-full rounded-xl border border-amber-200 bg-amber-50 px-4 py-2.5 text-sm font-bold text-amber-900 hover:bg-amber-100" onClick={() => { setRequestNote(''); setFaceResetRequestOpen(true); }}>
                Yêu cầu đăng ký lại khuôn mặt
              </button>
            )}
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {infoGroups.map((group) => (
            <section key={group.title} className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm">
              <div className="flex items-center justify-between pb-3 border-b border-slate-100">
                <h2 className="text-sm font-extrabold text-slate-900">{group.title}</h2>
                <span className="text-[11px] font-bold text-slate-500">Read-only</span>
              </div>
              <dl className="mt-3 space-y-3">
                {group.rows.map(([label, value]) => (
                  <div key={label} className="grid gap-1">
                    <dt className="text-[11px] font-bold uppercase text-slate-500">{label}</dt>
                    <dd className="text-sm font-semibold text-slate-900 break-words">{value}</dd>
                  </div>
                ))}
              </dl>
            </section>
          ))}

          <section className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100">
              <h2 className="text-sm font-extrabold text-slate-900">Đăng ký khuôn mặt</h2>
              <StatusBadge status={employee?.faceEnrollmentNeedsSync ? 'Cần đồng bộ' : employee?.faceEnrolled ? 'Đã đăng ký' : 'Chưa đăng ký'} />
            </div>
            <p className="mt-4 text-sm text-slate-600">
              {employee?.faceEnrollmentNeedsSync
                ? 'Hồ sơ có dấu vết đăng ký cũ nhưng dịch vụ nhận diện chưa có embedding tương ứng. Vui lòng liên hệ HR để đồng bộ lại trước khi chấm công bằng khuôn mặt.'
                : employee?.faceEnrolled
                ? `Đã đăng ký lần đầu${employee.faceEnrolledAtUtc ? ` ngày ${formatDate(employee.faceEnrolledAtUtc)}` : ''}. Bạn không thể tự sửa hoặc đăng ký lại; chức năng gửi yêu cầu HR sẽ được bổ sung sau.`
                : 'Chưa đăng ký. Bạn có thể tự đăng ký khuôn mặt một lần bằng camera của thiết bị này.'}
            </p>
            {employee?.faceEnrollmentNeedsSync && (
              <p role="alert" className="mt-3 rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs leading-5 text-amber-900">
                Trạng thái này không cho phép tự đăng ký lại để tránh tạo nhiều mẫu khuôn mặt. HR cần xử lý hồ sơ cũ và ghi nhận lý do trước khi đăng ký mới.
              </p>
            )}
            {employee?.faceEnrollmentIsSimulated && (
              <p role="status" className="mt-3 rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs leading-5 text-amber-900">
                Đăng ký trước chỉ là dữ liệu mô phỏng, chưa có mẫu để so sánh. Bạn cần chuyển đổi một lần bằng camera để dùng xác minh khuôn mặt thật.
              </p>
            )}
            {!employee?.faceEnrolled && employee?.faceEnrollmentSimulationAvailable && (
              <p role="status" className="mt-3 rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs leading-5 text-amber-900">
                Môi trường hiện tại đang mô phỏng đăng ký để kiểm thử. Muốn xác minh khuôn mặt thật, quản trị viên cần cấu hình dịch vụ nhận diện.
              </p>
            )}
            {(!employee?.faceEnrolled || employee?.faceEnrollmentIsSimulated) && employee?.employmentStatus === 'Active' && (
              <button type="button" className="btn-primary-action mt-4" onClick={openFaceDialog}>
                <ScanFace className="h-4 w-4" /> {employee?.faceEnrollmentIsSimulated ? 'Chuyển sang nhận diện thật' : 'Đăng ký khuôn mặt lần đầu'}
              </button>
            )}
            {!employee?.faceEnrolled && employee?.employmentStatus !== 'Active' && (
              <p className="mt-4 text-xs text-amber-800">Chỉ nhân viên đang làm việc mới được đăng ký.</p>
            )}
          </section>
        </div>
      </section>

      {faceDialogOpen && (
        <div className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-950/60 p-4" role="presentation">
          <section role="dialog" aria-modal="true" aria-labelledby="personal-face-enrollment-title" className="w-full max-w-xl rounded-2xl bg-white p-5 shadow-2xl sm:p-7">
            <div className="flex items-start justify-between gap-4">
              <div>
                <h2 id="personal-face-enrollment-title" className="text-lg font-extrabold text-slate-900">{employee.faceEnrollmentIsSimulated ? 'Chuyển dữ liệu mô phỏng sang nhận diện thật' : 'Đăng ký khuôn mặt lần đầu'}</h2>
                <p className="mt-1 text-sm text-slate-600">Chụp rõ mặt, nhìn thẳng camera và chọn nơi đủ sáng.</p>
              </div>
              <button type="button" className="rounded-lg px-3 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100" disabled={faceEnrollmentSaving} onClick={closeFaceDialog}>Đóng</button>
            </div>

            <div className="mt-5 overflow-hidden rounded-xl border border-slate-200 bg-slate-950">
              {faceImageDataUrl ? (
                <img src={faceImageDataUrl} alt="Ảnh xem trước đăng ký khuôn mặt" className="mx-auto max-h-[55vh] w-full object-contain" />
              ) : faceCameraStream ? (
                <video ref={faceVideoRef} autoPlay playsInline muted className="mx-auto max-h-[55vh] w-full object-contain" />
              ) : (
                <div className="flex min-h-56 flex-col items-center justify-center gap-3 px-6 text-center text-white">
                  <ScanFace className="h-10 w-10 text-blue-300" />
                  <p className="text-sm text-slate-200">Camera sẽ chỉ chụp một ảnh để gửi đăng ký; HRM không lưu ảnh gốc trong hồ sơ.</p>
                </div>
              )}
            </div>

            {faceCameraError && <p role="alert" className="mt-3 rounded-lg border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">{faceCameraError}</p>}

            <div className="mt-4 flex flex-wrap gap-2">
              {!faceCameraStream && !faceImageDataUrl && (
                <button type="button" className="btn-secondary-action" onClick={() => void startFaceCamera()}>Mở camera</button>
              )}
              {faceCameraStream && (
                <button type="button" className="btn-primary-action" onClick={captureFaceImage}>Chụp ảnh</button>
              )}
              {faceImageDataUrl && (
                <button type="button" className="btn-secondary-action" onClick={() => { setFaceImageDataUrl(''); void startFaceCamera(); }}>Chụp lại</button>
              )}
            </div>

            <label className="mt-5 flex items-start gap-3 rounded-xl border border-slate-200 bg-slate-50 p-3 text-sm text-slate-700">
              <input type="checkbox" className="mt-1" checked={faceConsentConfirmed} onChange={(event) => setFaceConsentConfirmed(event.target.checked)} />
              <span>Tôi đồng ý gửi ảnh vừa chụp tới dịch vụ nhận diện khuôn mặt đã cấu hình để tạo đăng ký chấm công. Tôi hiểu rằng sau khi đăng ký, mình không thể tự sửa hoặc đăng ký lại.</span>
            </label>

            <div className="mt-5 flex flex-col-reverse justify-end gap-2 sm:flex-row">
              <button type="button" className="filter-pill" disabled={faceEnrollmentSaving} onClick={closeFaceDialog}>Hủy</button>
              <button type="button" className="btn-primary-action" disabled={!faceImageDataUrl || !faceConsentConfirmed || faceEnrollmentSaving} onClick={() => void submitFaceEnrollment()}>
                {faceEnrollmentSaving ? 'Đang đăng ký...' : employee.faceEnrollmentIsSimulated ? 'Tạo embedding khuôn mặt' : 'Xác nhận đăng ký một lần'}
              </button>
            </div>
          </section>
        </div>
      )}

      {profileRequestOpen && (
        <div className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-950/60 p-4">
          <section role="dialog" aria-modal="true" aria-labelledby="profile-change-request-title" className="w-full max-w-lg rounded-2xl bg-white p-5 shadow-2xl sm:p-7">
            <h2 id="profile-change-request-title" className="text-lg font-extrabold text-slate-900">Đề nghị cập nhật hồ sơ</h2>
            <p className="mt-1 text-sm text-slate-600">Điền thông tin muốn HR kiểm tra. Đây là bản xem trước giao diện, chưa gửi yêu cầu.</p>
            <form className="mt-5 space-y-4" onSubmit={(event) => { event.preventDefault(); void submitFaceResetRequest(); }}>
              <label className="block text-sm font-semibold text-slate-700">Email cá nhân
                <input type="email" value={requestPersonalEmail} onChange={(event) => setRequestPersonalEmail(event.target.value)} className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2.5" />
              </label>
              <label className="block text-sm font-semibold text-slate-700">Điện thoại cá nhân
                <input type="tel" value={requestPersonalPhone} onChange={(event) => setRequestPersonalPhone(event.target.value)} className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2.5" />
              </label>
              <label className="block text-sm font-semibold text-slate-700">Thông tin cần HR cập nhật / ghi chú
                <textarea value={requestNote} onChange={(event) => setRequestNote(event.target.value)} rows={3} className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2.5" placeholder="Ví dụ: số điện thoại mới…" />
              </label>
              <p className="rounded-xl border border-blue-100 bg-blue-50 p-3 text-xs leading-5 text-blue-900">Bản mẫu chỉ minh họa biểu mẫu. Chưa gọi API, chưa lưu dữ liệu và HR chưa nhận được yêu cầu.</p>
              <div className="flex justify-end gap-2">
                <button type="button" className="filter-pill" onClick={() => setProfileRequestOpen(false)}>Đóng</button>
                <button type="submit" className="btn-primary-action">Xem thông báo mẫu</button>
              </div>
            </form>
          </section>
        </div>
      )}

      {faceResetRequestOpen && (
        <div className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-950/60 p-4">
          <section role="dialog" aria-modal="true" aria-labelledby="face-reset-request-title" className="w-full max-w-lg rounded-2xl bg-white p-5 shadow-2xl sm:p-7">
            <h2 id="face-reset-request-title" className="text-lg font-extrabold text-slate-900">Yêu cầu đăng ký lại khuôn mặt</h2>
            <p className="mt-1 text-sm text-slate-600">Theo quy định, nhân viên không tự thay mẫu khuôn mặt đã đăng ký; HR cần tiếp nhận và xử lý.</p>
            <form className="mt-5 space-y-4" onSubmit={(event) => { event.preventDefault(); showPrototypeNotice(); }}>
              <label className="block text-sm font-semibold text-slate-700">Lý do yêu cầu
                <textarea required minLength={5} value={requestNote} onChange={(event) => setRequestNote(event.target.value)} rows={4} className="mt-1 w-full rounded-xl border border-slate-300 px-3 py-2.5" placeholder="Nhập lý do cần đăng ký lại…" />
              </label>
              <p className="rounded-xl border border-amber-200 bg-amber-50 p-3 text-xs leading-5 text-amber-900">Bản mẫu chưa gửi yêu cầu lên HR và không thay đổi đăng ký hiện tại.</p>
              <div className="flex justify-end gap-2">
                <button type="button" className="filter-pill" onClick={() => setFaceResetRequestOpen(false)} disabled={faceResetRequestSaving}>Đóng</button>
                <button type="submit" className="btn-primary-action" disabled={faceResetRequestSaving || requestNote.trim().length < 5}>
                  {faceResetRequestSaving ? 'Đang gửi…' : 'Gửi yêu cầu HR'}
                </button>
              </div>
            </form>
          </section>
        </div>
      )}
    </main>
  );
}
