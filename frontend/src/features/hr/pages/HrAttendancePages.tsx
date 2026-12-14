import { useState, useMemo, useEffect, useRef } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { toast } from "sonner";
import {
  Clock3,
  AlertTriangle,
  LockKeyhole,
  ChevronRight,
  Search,
  Filter,
  ShieldCheck,
  Check,
  Sparkles,
  Users,
  Clock,
  ArrowRight,
  History,
  X,
  Download,
  CheckCircle2,
  Calendar,
  RefreshCw,
  ArrowLeft,
} from "lucide-react";
import { StatusBadge } from "@/shared/components/ui/StatusBadge";
import { MonthPicker } from "@/shared/components/ui/MonthPicker";
import { HrAttendanceClosingPanel } from "./HrAttendanceClosingPanel";
import { isApiMode } from "@/core/api/config";
import { ApiProblem } from "@/core/api/http-client";
import {
  useAttendanceRecord,
  useAttendanceRecordHistory,
  useAttendanceVerificationEvidence,
  useAttendanceExceptions,
  useAttendancePeriods,
  useEnsureAttendancePeriod,
  useExportAttendance,
  useScopedAttendance,
  useScopedOvertimeRequests,
  useScopedEmployees,
} from "@/core/api/hooks";

/* ---- View Tabs Configuration ---- */
const VIEW_TABS = [
  {
    key: "dashboard",
    label: "Trung tâm điều hành",
    path: "/manage/hr/attendance",
    icon: Clock3,
    badge: "Overview",
  },
  {
    key: "records",
    label: "Bản ghi chấm công",
    path: "/manage/hr/attendance/records",
    icon: Clock,
    badge: "Dữ liệu",
  },
  {
    key: "exceptions",
    label: "Xử lý ngoại lệ",
    path: "/manage/hr/attendance/exceptions",
    icon: AlertTriangle,
    badge: "Khẩn cấp",
  },
  {
    key: "adjustments",
    label: "Lịch sử điều chỉnh",
    path: "/manage/hr/attendance/adjustments",
    icon: History,
    badge: "Nhật ký",
  },
  {
    key: "audit",
    label: "Audit chấm công",
    path: "/manage/hr/attendance/audit",
    icon: History,
    badge: "Audit",
  },
  {
    key: "period",
    label: "Chốt / Đóng kỳ công",
    path: "/manage/hr/attendance/periods",
    icon: LockKeyhole,
    badge: "Payroll",
  },
];
const PRIMARY_VIEW_TABS = VIEW_TABS.filter(
  (tab) => tab.key === "records" || tab.key === "exceptions",
);

const monthRange = (month: string) => {
  const fallback = new Date().toISOString().slice(0, 7);
  const safeMonth = /^\d{4}-(0[1-9]|1[0-2])$/.test(month) ? month : fallback;
  const [year, value] = safeMonth.split("-").map(Number);
  const end = new Date(Date.UTC(year, value, 0)).toISOString().slice(0, 10);
  return { from: `${safeMonth}-01`, to: end };
};

export function AttendanceNavTabs({ currentKey }: { currentKey: string }) {
  const navigate = useNavigate();
  return (
    <nav className="att-nav-tabs">
      {PRIMARY_VIEW_TABS.map((tab) => {
        const Icon = tab.icon;
        const isActive = currentKey === tab.key;
        return (
          <button
            key={tab.key}
            type="button"
            className={`att-tab-btn ${isActive ? "active" : ""}`}
            onClick={() => navigate(tab.path)}
          >
            <Icon className="w-4 h-4" />
            <span>{tab.label}</span>
            <span className="att-tab-badge">{tab.badge}</span>
          </button>
        );
      })}
    </nav>
  );
}

function avatarBgColor(name: string) {
  let hash = 0;
  for (let i = 0; i < name.length; i++)
    hash = name.charCodeAt(i) + ((hash << 5) - hash);
  const colors = [
    "#1e3a8a",
    "#059669",
    "#6d28d9",
    "#0369a1",
    "#d97706",
    "#dc2626",
  ];
  return colors[Math.abs(hash) % colors.length];
}

const attendanceDayResultLabels: Record<string, string> = {
  Present: "Có mặt",
  ExceptionPending: "Chờ giải trình",
  MissingAttendance: "Thiếu công",
  Absent: "Vắng mặt",
  Leave: "Nghỉ phép",
  Holiday: "Ngày lễ",
  DayOff: "Ngày nghỉ",
  Adjusted: "Đã điều chỉnh",
};

/* ==========================================================================
   1. MAIN ATTENDANCE DASHBOARD PAGE (/manage/hr/attendance)
   ========================================================================== */
export function HrAttendanceDashboardPage() {
  const navigate = useNavigate();
  const periods = useAttendancePeriods();
  const period = periods.data?.items?.[0];
  const currentRange = monthRange(new Date().toISOString().slice(0, 7));
  const dashboardFrom = period?.startDate ?? currentRange.from;
  const dashboardTo = period?.endDate ?? currentRange.to;
  const attendance = useScopedAttendance(dashboardFrom, dashboardTo);
  const exceptions = useAttendanceExceptions();
  const records = attendance.data?.items ?? [];
  const exceptionItems = exceptions.data?.items ?? [];
  const checkedIn = records.filter((item) => Boolean(item.checkInAt)).length;
  const onTime = records.filter(
    (item) => item.state === "Worked" && Boolean(item.checkInAt),
  ).length;
  const attendanceRate = records.length
    ? Math.round((checkedIn / records.length) * 1000) / 10
    : 0;
  const onTimeRate = checkedIn
    ? Math.round((onTime / checkedIn) * 1000) / 10
    : 0;
  const lateCount = records.filter((item) => item.lateMinutes > 0).length;
  const openExceptionCount = exceptionItems.filter(
    (item) => item.reviewState !== "Resolved",
  ).length;
  const refreshing =
    attendance.isFetching || exceptions.isFetching || periods.isFetching;
  const refreshDashboard = async () => {
    await Promise.all([
      attendance.refetch(),
      exceptions.refetch(),
      periods.refetch(),
    ]);
  };

  return (
    <main className="att-page">
      {/* Executive Hero Banner */}
      <section className="att-hero-banner">
        <div>
          <div className="att-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            ATTENDANCE OPERATIONAL CENTER
          </div>
          <h1>Trung Tâm Điều Hành &amp; Giám Sát Chấm Công</h1>
          <p>
            Theo dõi hiện diện thời gian thực, rà soát ngoại lệ, phê duyệt điều
            chỉnh công và chuẩn bị dữ liệu chốt kỳ công.
          </p>
        </div>
        <button
          className="att-btn-action secondary text-xs"
          type="button"
          disabled={refreshing}
          onClick={() => void refreshDashboard()}
          title="Tải lại tổng quan chấm công"
        >
          <RefreshCw
            className={`w-4 h-4 ${refreshing ? "animate-spin" : ""}`}
          />
          {refreshing ? "Đang tải…" : "Tải lại"}
        </button>
      </section>

      {/* Navigation Tabs */}
      <AttendanceNavTabs currentKey="dashboard" />

      {(attendance.isError || exceptions.isError || periods.isError) && (
        <section className="att-card border-rose-200 bg-rose-50 text-rose-700 flex items-center justify-between gap-3">
          <span>Không thể tải đầy đủ dữ liệu tổng quan chấm công.</span>
          <button
            className="att-btn-action secondary text-xs"
            type="button"
            onClick={() => void refreshDashboard()}
          >
            Thử lại
          </button>
        </section>
      )}

      {/* Metrics Row */}
      <section className="att-metrics-grid">
        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#16a34a",
              "--att-icon-bg": "#f0fdf4",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Tỷ lệ có giờ vào trong kỳ</span>
            <div className="att-metric-icon">
              <Users className="w-5 h-5 text-emerald-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {attendance.isLoading ? "—" : `${attendanceRate}%`}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-emerald-700">
              {checkedIn} / {records.length}
            </span>{" "}
            bản ghi có giờ vào
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#1e3a8a",
              "--att-icon-bg": "#eef2ff",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Vào ca đúng giờ</span>
            <div className="att-metric-icon">
              <Clock3 className="w-5 h-5 text-blue-800" />
            </div>
          </div>
          <div className="att-metric-value">
            {attendance.isLoading ? "—" : `${onTimeRate}%`}
          </div>
          <div className="att-metric-footer">
            Đi muộn: {lateCount} trường hợp trong kỳ
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#d97706",
              "--att-icon-bg": "#fffbeb",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Ngoại lệ chấm công</span>
            <div className="att-metric-icon">
              <AlertTriangle className="w-5 h-5 text-amber-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {exceptions.isLoading ? "—" : `${exceptionItems.length} mở`}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-amber-700">
              {openExceptionCount} đang mở
            </span>{" "}
            cần HR xử lý
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#0369a1",
              "--att-icon-bg": "#f0f9ff",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>
              Trạng thái kỳ {period?.startDate.slice(0, 7) ?? "chưa có"}
            </span>
            <div className="att-metric-icon">
              <LockKeyhole className="w-5 h-5 text-sky-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {periods.isLoading ? "—" : (period?.status ?? "Chưa có kỳ")}
          </div>
          <div className="att-metric-footer">
            Kỳ công:{" "}
            {period
              ? `${period.startDate} – ${period.endDate}`
              : "Chưa có dữ liệu"}
          </div>
        </article>
      </section>

      {/* Main Grid */}
      {!isApiMode && (
        <section className="att-dashboard-grid">
          <div className="space-y-6">
            <article className="att-card">
              <div className="att-card-header">
                <div className="att-card-title">
                  <h3>Phân bổ trạng thái hiện diện ca hôm nay</h3>
                  <p>
                    Cập nhật thời gian thực từ các phương thức chấm công (GPS,
                    Wi-Fi, GPS, FaceID)
                  </p>
                </div>
                <button
                  className="att-btn-action secondary text-xs"
                  onClick={() => navigate("/manage/hr/attendance/records")}
                >
                  Xem chi tiết bản ghi <ArrowRight className="w-3.5 h-3.5" />
                </button>
              </div>

              <div className="space-y-2">
                <div className="att-progress-bar-wrap">
                  <div
                    className="att-progress-segment bg-emerald-500"
                    style={{ width: "82%" }}
                    title="Đang làm việc: 82%"
                  />
                  <div
                    className="att-progress-segment bg-blue-500"
                    style={{ width: "9.5%" }}
                    title="Nghỉ phép: 9.5%"
                  />
                  <div
                    className="att-progress-segment bg-amber-500"
                    style={{ width: "5.5%" }}
                    title="Đi muộn: 5.5%"
                  />
                  <div
                    className="att-progress-segment bg-red-400"
                    style={{ width: "3%" }}
                    title="Chưa vào ca: 3%"
                  />
                </div>

                <div className="flex items-center justify-between text-xs text-slate-600 pt-1">
                  <div className="flex items-center gap-1.5">
                    <span className="w-2.5 h-2.5 rounded-full bg-emerald-500" />
                    <span>Đang làm việc (215)</span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <span className="w-2.5 h-2.5 rounded-full bg-blue-500" />
                    <span>Nghỉ phép năm (25)</span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <span className="w-2.5 h-2.5 rounded-full bg-amber-500" />
                    <span>Đi muộn (14)</span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <span className="w-2.5 h-2.5 rounded-full bg-red-400" />
                    <span>Chưa xác nhận (9)</span>
                  </div>
                </div>
              </div>
            </article>

            <article className="att-card">
              <div className="att-card-header">
                <div className="att-card-title">
                  <h3>Danh sách ngoại lệ ưu tiên xử lý</h3>
                  <p>
                    Ngoại lệ phải được giải quyết trước khi kỳ công đủ điều kiện
                    chốt
                  </p>
                </div>
                <button
                  className="att-btn-action secondary text-xs"
                  onClick={() => navigate("/manage/hr/attendance/exceptions")}
                >
                  Mở trung tâm ngoại lệ
                </button>
              </div>

              <div className="att-worklist">
                {[
                  {
                    id: "EX-0718",
                    name: "Huy Nguyễn",
                    code: "NV-1042",
                    issue: "Đi muộn 26 phút · Vào lúc 08:31 (Ca 08:00)",
                    time: "Hôm nay · 08:31",
                    status: "Cần giải trình",
                    avatarBg: "#d97706",
                  },
                  {
                    id: "EX-0719",
                    name: "Minh Trần",
                    code: "NV-2018",
                    issue: "Thiếu giờ ra (No Check-out) · Ngày 24/07",
                    time: "24/07/2026",
                    status: "Chờ HR xác minh",
                    avatarBg: "#1e3a8a",
                  },
                  {
                    id: "EX-0720",
                    name: "Lan Phạm",
                    code: "NV-3091",
                    issue: "Chồng lấn phân loại đơn nghỉ phép & chấm công",
                    time: "24/07/2026",
                    status: "Cần phân loại",
                    avatarBg: "#059669",
                  },
                ].map((item) => (
                  <div key={item.id} className="att-worklist-item">
                    <div className="att-item-left">
                      <div
                        className="att-item-avatar"
                        style={{ background: item.avatarBg }}
                      >
                        {item.name.split(" ").slice(-1)[0][0]}
                      </div>
                      <div className="att-item-info">
                        <strong>
                          {item.name} ({item.code}) ·{" "}
                          <span className="font-mono text-slate-500">
                            {item.id}
                          </span>
                        </strong>
                        <span>{item.issue}</span>
                      </div>
                    </div>

                    <div className="flex items-center gap-3">
                      <StatusBadge status={item.status} />
                      <button
                        className="att-btn-action secondary text-xs h-9 px-3"
                        onClick={() =>
                          navigate("/manage/hr/attendance/exceptions")
                        }
                      >
                        Xử lý ngay
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            </article>
          </div>

          <aside className="att-period-shield-card">
            <div className="space-y-2">
              <div className="flex items-center gap-2 text-sky-300 text-xs font-bold uppercase tracking-wider">
                <ShieldCheck className="w-4 h-4 text-sky-400" />
                Điều kiện sẵn sàng đóng kỳ công
              </div>
              <h2 className="text-2xl font-extrabold text-white">
                Kỳ Tháng 07/2026
              </h2>
              <p className="text-slate-300 text-xs leading-relaxed">
                Mỗi ngày làm việc phải được chuẩn hóa đúng một loại duy nhất
                trước khi chuyển dữ liệu sang Payroll.
              </p>
            </div>

            <div className="att-shield-checklist">
              <div className="att-shield-check-row">
                <span>Phân loại ngày công duy nhất</span>
                <span className="text-emerald-400 font-bold flex items-center gap-1">
                  <Check className="w-4 h-4" /> Đạt
                </span>
              </div>

              <div className="att-shield-check-row">
                <span>Ngoại lệ chấm công chưa xử lý</span>
                <span className="text-amber-300 font-bold">12 ngoại lệ</span>
              </div>

              <div className="att-shield-check-row">
                <span>Phiên bản policy bao phủ kỳ</span>
                <span className="text-emerald-400 font-bold flex items-center gap-1">
                  <Check className="w-4 h-4" /> v3.2 Active
                </span>
              </div>

              <div className="att-shield-check-row">
                <span>Đồng bộ nguồn dữ liệu phép</span>
                <span className="text-emerald-400 font-bold flex items-center gap-1">
                  <Check className="w-4 h-4" /> Hoàn tất
                </span>
              </div>
            </div>

            <button
              className="att-btn-action primary w-full justify-center mt-2"
              onClick={() => navigate("/manage/hr/attendance/periods")}
            >
              <LockKeyhole className="w-4 h-4" />
              Tiến hành chốt kỳ công tháng 07
            </button>
          </aside>
        </section>
      )}

      {isApiMode && (
        <section className="att-dashboard-grid">
          <div className="space-y-6">
            <article className="att-card">
              <div className="att-card-header">
                <div className="att-card-title">
                  <h3>Phân bổ bản ghi trong kỳ</h3>
                  <p>
                    Chỉ số được tính trực tiếp từ các bản ghi chấm công đã tải.
                  </p>
                </div>
                <button
                  className="att-btn-action secondary text-xs"
                  onClick={() => navigate("/manage/hr/attendance/records")}
                >
                  Xem bản ghi <ArrowRight className="w-3.5 h-3.5" />
                </button>
              </div>
              {attendance.isLoading ? (
                <p>Đang tải dữ liệu bản ghi...</p>
              ) : records.length === 0 ? (
                <p>Chưa có bản ghi trong kỳ công đang chọn.</p>
              ) : (
                <div className="att-worklist">
                  {records.slice(0, 5).map((record) => (
                    <div key={record.id} className="att-worklist-item">
                      <div className="att-item-left">
                        <div
                          className="att-item-avatar"
                          style={{
                            background: avatarBgColor(
                              record.employeeName ?? record.employeeId,
                            ),
                          }}
                        >
                          {(record.employeeName ?? record.employeeId).slice(
                            0,
                            1,
                          )}
                        </div>
                        <div className="att-item-info">
                          <strong>
                            {record.employeeName ?? record.employeeId} ·{" "}
                            {record.businessDate}
                          </strong>
                          <span>
                            {record.shiftName ?? "Chưa gán ca"} · vào{" "}
                            {record.checkInAt
                              ? new Date(record.checkInAt).toLocaleTimeString(
                                  "vi-VN",
                                  { hour: "2-digit", minute: "2-digit" },
                                )
                              : "—"}{" "}
                            · ra{" "}
                            {record.checkOutAt
                              ? new Date(record.checkOutAt).toLocaleTimeString(
                                  "vi-VN",
                                  { hour: "2-digit", minute: "2-digit" },
                                )
                              : "—"}
                          </span>
                        </div>
                      </div>
                      <StatusBadge status={record.dayResult || record.state} />
                    </div>
                  ))}
                </div>
              )}
            </article>
            <article className="att-card">
              <div className="att-card-header">
                <div className="att-card-title">
                  <h3>Ngoại lệ cần xử lý</h3>
                  <p>
                    Không hiển thị danh sách minh họa khi không có dữ liệu thật.
                  </p>
                </div>
                <button
                  className="att-btn-action secondary text-xs"
                  onClick={() => navigate("/manage/hr/attendance/exceptions")}
                >
                  Mở ngoại lệ <ArrowRight className="w-3.5 h-3.5" />
                </button>
              </div>
              {exceptions.isLoading ? (
                <p>Đang tải ngoại lệ...</p>
              ) : exceptionItems.length === 0 ? (
                <p>Không có ngoại lệ trong phạm vi hiện tại.</p>
              ) : (
                <div className="att-worklist">
                  {exceptionItems.slice(0, 5).map((item) => (
                    <div key={item.id} className="att-worklist-item">
                      <div className="att-item-left">
                        <AlertTriangle className="w-5 h-5 text-amber-600" />
                        <div className="att-item-info">
                          <strong>{item.exceptionType}</strong>
                          <span>
                            {item.explanation ?? "Chưa có giải trình"} ·{" "}
                            {item.id}
                          </span>
                        </div>
                      </div>
                      <StatusBadge status={item.reviewState} />
                    </div>
                  ))}
                </div>
              )}
            </article>
          </div>
          <aside className="att-period-shield-card">
            <div className="space-y-2">
              <div className="flex items-center gap-2 text-sky-300 text-xs font-bold uppercase tracking-wider">
                <ShieldCheck className="w-4 h-4 text-sky-400" />
                Kỳ công hiện hành
              </div>
              <h2 className="text-2xl font-extrabold text-white">
                {period
                  ? `${period.startDate} – ${period.endDate}`
                  : "Chưa có kỳ công"}
              </h2>
              <p className="text-slate-300 text-xs leading-relaxed">
                Trạng thái: {period?.status ?? "Chưa tạo"}.
              </p>
            </div>
            <button
              className="att-btn-action primary w-full justify-center mt-6"
              onClick={() => navigate("/manage/hr/attendance/periods")}
            >
              <LockKeyhole className="w-4 h-4" />
              Quản lý kỳ công
            </button>
          </aside>
        </section>
      )}
    </main>
  );
}

export function HrAttendanceEntryPage() {
  return <HrAttendanceRecordsPage />;
}

/* ==========================================================================
   2. ATTENDANCE RECORDS PAGE (/manage/hr/attendance/records) — Brand New UI Pattern
   ========================================================================== */
export function HrAttendanceRecordsPage() {
  const [query, setQuery] = useState("");
  const [selectedMonth, setSelectedMonth] = useState(() =>
    new Date().toISOString().slice(0, 7),
  );
  const [selectedDay, setSelectedDay] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 25;
  const [advancedOpen, setAdvancedOpen] = useState(false);
  const [employeeFilter, setEmployeeFilter] = useState("");
  const [stateFilter, setStateFilter] = useState("");
  const [dayResultFilter, setDayResultFilter] = useState("");
  const [draftEmployeeFilter, setDraftEmployeeFilter] = useState("");
  const [draftStateFilter, setDraftStateFilter] = useState("");
  const navigate = useNavigate();
  const range = monthRange(selectedMonth);
  const selectedRange = selectedDay.startsWith(`${selectedMonth}-`)
    ? { from: selectedDay, to: selectedDay }
    : range;
  const attendance = useScopedAttendance(
    selectedRange.from,
    selectedRange.to,
    employeeFilter || undefined,
    stateFilter || undefined,
    dayResultFilter || undefined,
    page,
    pageSize,
  );
  const overtime = useScopedOvertimeRequests(selectedRange.from, selectedRange.to);
  const periods = useAttendancePeriods();
  const ensurePeriod = useEnsureAttendancePeriod();
  const employees = useScopedEmployees();
  const exportMutation = useExportAttendance();
  const autoProvisioned = useRef(new Set<string>());
  const [autoPeriodMessage, setAutoPeriodMessage] = useState<string | null>(null);

  const names = new Map(
    (employees.data?.items ?? []).map((item) => [item.id, item.displayName]),
  );

  const source = attendance.data?.items ?? [];
  const overtimeByEmployeeDay = useMemo(() => {
    const values = new Map<string, number>();
    for (const request of overtime.data?.items ?? []) {
      if (request.status !== "Approved") continue;
      const key = `${request.requesterId}|${request.date}`;
      values.set(key, (values.get(key) ?? 0) + request.hours * 60);
    }
    return values;
  }, [overtime.data]);
  const hasFilters = Boolean(query.trim() || selectedDay || employeeFilter || stateFilter || dayResultFilter);
  const refreshing =
    attendance.isFetching || periods.isFetching || employees.isFetching || overtime.isFetching;

  useEffect(() => {
    const currentMonth = new Date().toISOString().slice(0, 7);
    if (!isApiMode || selectedMonth !== currentMonth || periods.isLoading || periods.isError) return;
    if (source.some((item) => item.businessDate.startsWith(selectedMonth)) || periods.data?.items.some((item) => item.startDate.startsWith(selectedMonth))) return;
    if (autoProvisioned.current.has(selectedMonth) || ensurePeriod.isPending) return;
    autoProvisioned.current.add(selectedMonth);
    const [year, month] = selectedMonth.split("-").map(Number);
    ensurePeriod.mutateAsync({ year, month })
      .then(() => { setAutoPeriodMessage(null); return periods.refetch(); })
      .catch((error) => {
        setAutoPeriodMessage(error instanceof ApiProblem ? (error.problem.detail ?? error.message) : error instanceof Error ? error.message : "Chưa thể tự sinh kỳ công tháng này.");
      });
  }, [ensurePeriod, periods, selectedMonth, source]);

  const refreshRecords = async () => {
    await Promise.all([
      attendance.refetch(),
      periods.refetch(),
      employees.refetch(),
      overtime.refetch(),
    ]);
  };

  const resetFilters = () => {
    setQuery("");
    setSelectedDay("");
    setPage(1);
    setEmployeeFilter("");
    setStateFilter("");
    setDayResultFilter("");
    setDraftEmployeeFilter("");
    setDraftStateFilter("");
  };

  const updateSelectedDay = (value: string) => {
    setSelectedDay(value);
    setPage(1);
  };

  const rows = source.filter((item) => {
    const searchable = [
      item.id,
      item.employeeNumber,
      item.employeeName,
      names.get(item.employeeId),
      item.organizationCode,
      item.organizationName,
      item.managerName,
      item.managerEmployeeNumber,
      item.state,
      item.dayResult,
    ]
      .filter(Boolean)
      .join(" ")
      .toLowerCase();
    return searchable.includes(query.toLowerCase())
      && (!dayResultFilter || item.dayResult === dayResultFilter);
  });

  const saveBlob = (blob: Blob, fileName: string) => {
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.click();
    URL.revokeObjectURL(url);
  };

  const exportRecords = async () => {
    try {
      const blob = await exportMutation.mutateAsync([
        range.from,
        range.to,
        employeeFilter || undefined,
        stateFilter || undefined,
      ]);
      saveBlob(blob, `HRM_Attendance_${selectedMonth}.xlsx`);
      toast.success("Đã xuất dữ liệu chấm công theo phạm vi đang lọc.");
    } catch (error) {
      toast.error(
        error instanceof Error
          ? error.message
          : "Không thể xuất dữ liệu chấm công.",
      );
    }
  };

  const formattedMonthLabel = useMemo(() => {
    try {
      const [year, m] = selectedMonth.split("-");
      return `Tháng ${m}/${year}`;
    } catch {
      return selectedMonth;
    }
  }, [selectedMonth]);

  const validCheckedInCount = rows.filter((r) =>
    Boolean(r.checkInAt && r.checkOutAt),
  ).length;
  const totalRecordCount = attendance.data?.totalCount ?? rows.length;
  const hasMoreRecords = Boolean(attendance.data?.hasMore);
  const exceptionCount = rows.filter(
    (r) => r.state !== "Worked" && r.dayResult !== "Present",
  ).length;

  return (
    <main className="att-page">
      {/* Brand-New Hero Header Banner */}
      <section className="att-hero-banner">
        <div className="att-hero-title-group">
          <div className="att-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            DỮ LIỆU CHẤM CÔNG HỆ THỐNG
          </div>
          <h1>Bản Ghi &amp; Báo Cáo Chấm Công</h1>
          <p>
            Nhật ký thời gian vào/ra ca chính xác, đối soát Face và ít nhất một
            phương thức xác minh (Wi-Fi / GPS / khuôn mặt), đồng thời hỗ trợ chốt công tháng.
          </p>
        </div>

        <div className="flex items-center gap-3 flex-wrap">
          <button
            className="att-btn-action secondary text-xs"
            onClick={() => {
              setDraftEmployeeFilter(employeeFilter);
              setDraftStateFilter(stateFilter);
              setAdvancedOpen(true);
            }}
          >
            <Filter className="w-4 h-4" /> Bộ lọc nâng cao
          </button>
          <button
            className="att-btn-action secondary text-xs"
            disabled={refreshing}
            onClick={() => void refreshRecords()}
            title="Tải lại dữ liệu chấm công"
          >
            <RefreshCw
              className={`w-4 h-4 ${refreshing ? "animate-spin" : ""}`}
            />
            {refreshing ? "Đang tải…" : "Tải lại"}
          </button>
          <button
            className="att-btn-action primary text-xs"
            disabled={exportMutation.isPending}
            onClick={() => void exportRecords()}
          >
            <Download className="w-4 h-4" />{" "}
            {exportMutation.isPending ? "Đang xuất…" : "Xuất dữ liệu Excel"}
          </button>
        </div>
      </section>

      {/* Navigation Tabs */}
      <AttendanceNavTabs currentKey="records" />

      {/* KPI Stat Ribbon */}
      <section className="att-metrics-grid">
        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#1e3a8a",
              "--att-icon-bg": "#eef2ff",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Tổng số bản ghi</span>
            <div className="att-metric-icon">
              <Clock className="w-5 h-5 text-blue-900" />
            </div>
          </div>
          <div className="att-metric-value">
            {attendance.isLoading ? "—" : totalRecordCount}
          </div>
          <div className="att-metric-footer">Trong {formattedMonthLabel}</div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#16a34a",
              "--att-icon-bg": "#f0fdf4",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Vào &amp; Ra hoàn tất (trang đang xem)</span>
            <div className="att-metric-icon">
              <CheckCircle2 className="w-5 h-5 text-emerald-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {attendance.isLoading ? "—" : validCheckedInCount}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-emerald-700">
              {hasMoreRecords ? `Đủ 2 mốc trong ${rows.length} dòng đang hiển thị` : "Đủ 2 mốc check-in/out"}
            </span>
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#d97706",
              "--att-icon-bg": "#fffbeb",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Ngoại lệ phát hiện</span>
            <div className="att-metric-icon">
              <AlertTriangle className="w-5 h-5 text-amber-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {attendance.isLoading ? "—" : exceptionCount}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-amber-700">
              Yêu cầu xử lý rà soát
            </span>
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#0369a1",
              "--att-icon-bg": "#f0f9ff",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Phạm vi kỳ công</span>
            <div className="att-metric-icon">
              <Calendar className="w-5 h-5 text-sky-600" />
            </div>
          </div>
          <div className="att-metric-value text-xl font-bold text-sky-900">
            {formattedMonthLabel}
          </div>
          <div className="att-metric-footer">
            {range.from} → {range.to}
          </div>
        </article>
      </section>

      {/* Integrated Control Toolbar */}
      <section className="att-toolbar">
        <div className="emp-field min-w-[170px]">
          <label htmlFor="attendance-month">THÁNG CÔNG</label>
            <MonthPicker
            id="attendance-month"
            value={selectedMonth}
            onValueChange={(value) => {
              setSelectedMonth(value);
              setSelectedDay("");
              setPage(1);
            }}
          />
        </div>

        <div className="emp-field min-w-[170px]">
          <label htmlFor="attendance-day">NGÀY LÀM VIỆC</label>
          <input
            id="attendance-day"
            type="date"
            min={range.from}
            max={range.to}
            value={selectedDay}
            onChange={(event) => updateSelectedDay(event.target.value)}
            onInput={(event) => updateSelectedDay(event.currentTarget.value)}
            className="att-date-input"
          />
        </div>

        <div className="emp-field flex-1 min-w-[280px]">
          <label htmlFor="attendance-search">TÌM KIẾM</label>
          <div className="att-search-input w-full">
            <Search className="att-search-icon w-4 h-4" />
            <input
              id="attendance-search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Tìm theo tên nhân viên, mã NV, phòng ban..."
            />
          </div>
        </div>

        <div className="emp-field min-w-[170px]">
          <label htmlFor="attendance-state-filter">TRẠNG THÁI</label>
          <select
            id="attendance-state-filter"
            value={stateFilter}
            onChange={(event) => {
              setStateFilter(event.target.value);
              setPage(1);
            }}
            className="att-date-input"
          >
            <option value="">Tất cả trạng thái</option>
            <option value="CheckedIn">Đang trong ca</option>
            <option value="CheckedOut">Đã ra ca</option>
            <option value="Adjusted">Đã điều chỉnh</option>
            <option value="MissingAttendance">Thiếu công</option>
          </select>
        </div>

        <div className="emp-field min-w-[170px]">
          <label htmlFor="attendance-result-filter">KẾT QUẢ NGÀY</label>
          <select
            id="attendance-result-filter"
            value={dayResultFilter}
            onChange={(event) => {
              setDayResultFilter(event.target.value);
              setPage(1);
            }}
            className="att-date-input"
          >
            <option value="">Tất cả kết quả</option>
            {Object.entries(attendanceDayResultLabels).map(([value, label]) => (
              <option key={value} value={value}>{label}</option>
            ))}
          </select>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          {hasFilters && (
            <button
              className="filter-pill h-[44px]"
              type="button"
              onClick={resetFilters}
            >
              Xóa bộ lọc
            </button>
          )}
          <button
            className="att-btn-action secondary text-xs h-[44px]"
            type="button"
            disabled={refreshing}
            onClick={() => void refreshRecords()}
            title="Tải lại bản ghi chấm công"
          >
            <RefreshCw
              className={`w-3.5 h-3.5 ${refreshing ? "animate-spin" : ""}`}
            />
            {refreshing ? "Đang tải…" : "Tải lại"}
          </button>
          <button
            className="att-btn-action secondary text-xs h-[44px]"
            onClick={() => navigate("/manage/hr/attendance/audit")}
          >
            <History className="w-3.5 h-3.5 text-slate-600" /> Lịch sử thao tác
          </button>
        </div>

      </section>

      <HrAttendanceClosingPanel selectedMonth={selectedMonth} autoMessage={autoPeriodMessage} />

      {periods.data?.items.find((item) => item.startDate.startsWith(selectedMonth)) && (
        <div className="flex items-center gap-1.5 px-3 py-2 rounded-xl bg-emerald-50 border border-emerald-200 text-xs font-bold text-emerald-800">
          <CheckCircle2 className="w-3.5 h-3.5 text-emerald-600" />
          Kỳ {selectedMonth} đã có dữ liệu chốt công
        </div>
      )}

      {/* Ultra-Modern Data Table Container */}
      <section className="att-table-container">
        <div className="att-table-head">
          <h2>
            Danh sách bản ghi chấm công{" "}
            <span className="text-slate-400 font-normal text-sm">
              ({rows.length}/{totalRecordCount})
            </span>
          </h2>
        </div>

        <div className="att-table-scroll">
        <table className="att-table att-records-table">
          <thead>
            <tr>
              <th>Nhân viên</th>
              <th>Đơn vị &amp; Quản lý</th>
              <th>Ca/kíp &amp; Chính sách</th>
              <th>Ngày làm việc</th>
              <th>Tăng ca</th>
              <th>Khung giờ Vào/Ra</th>
              <th>Kết quả ngày</th>
              <th>Trạng thái</th>
              <th className="text-right">Chi tiết</th>
            </tr>
          </thead>
          <tbody>
            {attendance.isError && (
              <tr>
                <td colSpan={9} className="text-center py-8 text-rose-600">
                  <div className="flex flex-col items-center gap-3">
                    <span>Không thể tải dữ liệu chấm công.</span>
                    <button
                      className="att-btn-action secondary text-xs"
                      onClick={() => void refreshRecords()}
                    >
                      Thử lại
                    </button>
                  </div>
                </td>
              </tr>
            )}
            {attendance.isLoading && (
              <tr>
                <td
                  colSpan={9}
                  className="text-center py-8 text-slate-500 font-medium"
                >
                  Đang tải dữ liệu chấm công...
                </td>
              </tr>
            )}
            {!attendance.isLoading &&
              !attendance.isError &&
              rows.length === 0 && (
                <tr>
                  <td
                    colSpan={9}
                    className="text-center py-10 text-slate-500 font-medium"
                  >
                    Không có bản ghi chấm công nào trong tháng {selectedMonth}.
                  </td>
                </tr>
              )}
            {!attendance.isError &&
              rows.map((item) => {
                const displayName =
                  names.get(item.employeeId) ??
                  item.employeeName ??
                  item.employeeId;
                const dateStr = new Date(
                  `${item.businessDate}T00:00:00`,
                ).toLocaleDateString("vi-VN");
                const inTime = item.checkInAt
                  ? new Date(item.checkInAt).toLocaleTimeString("vi-VN", {
                      hour: "2-digit",
                      minute: "2-digit",
                    })
                  : "—";
                const outTime = item.checkOutAt
                  ? new Date(item.checkOutAt).toLocaleTimeString("vi-VN", {
                      hour: "2-digit",
                      minute: "2-digit",
                    })
                  : "—";
                const overtimeMinutes =
                  item.overtimeMinutes && item.overtimeMinutes > 0
                    ? item.overtimeMinutes
                    : overtimeByEmployeeDay.get(`${item.employeeId}|${item.businessDate}`) ?? 0;

                return (
                  <tr key={item.id}>
                    <td>
                      <div className="flex items-center gap-3">
                        <div
                          className="w-10 h-10 rounded-full text-white font-extrabold flex items-center justify-center text-xs shadow-xs"
                          style={{ background: avatarBgColor(displayName) }}
                        >
                          {displayName.split(" ").slice(-1)[0]?.[0] ??
                            displayName[0]}
                        </div>
                        <div>
                          <strong className="block text-slate-900 font-extrabold text-sm">
                            {displayName}
                          </strong>
                          <span className="att-record-code">
                            {item.employeeNumber || item.id.slice(0, 8)}
                          </span>
                        </div>
                      </div>
                    </td>
                    <td>
                      <div className="att-record-context">
                        <strong>{item.organizationName || "Toàn công ty"}</strong>
                        <span>
                          Quản lý: {item.managerName || "Chưa phân công"}
                          {item.managerEmployeeNumber ? ` · ${item.managerEmployeeNumber}` : ""}
                        </span>
                      </div>
                    </td>
                    <td>
                      <div className="att-record-context">
                        <strong>{item.shiftName || item.shiftCode || "Chưa có ca"}</strong>
                        <span>{item.policyName || item.policyCode || "Chưa có chính sách"}</span>
                      </div>
                    </td>
                    <td>
                      <strong className="text-slate-800 font-bold text-sm">
                        {dateStr}
                      </strong>
                    </td>
                    <td>
                      {overtimeMinutes > 0 ? (
                        <span className="att-overtime-badge">
                          {overtimeMinutes} phút
                        </span>
                      ) : (
                        <span className="text-slate-400">—</span>
                      )}
                    </td>
                    <td>
                      <div className="att-time-pill-group">
                        <span className="att-time-in">
                          <Clock className="w-3 h-3 text-emerald-600" />{" "}
                          {inTime}
                        </span>
                        <span className="text-slate-300 font-mono text-xs">
                          →
                        </span>
                        <span className="att-time-out">
                          <Clock className="w-3 h-3 text-blue-600" /> {outTime}
                        </span>
                      </div>
                    </td>
                    <td>
                      <span className="inline-flex items-center gap-1 text-xs font-bold text-slate-700 bg-slate-100 border border-slate-200 px-2.5 py-1 rounded-lg">
                        {attendanceDayResultLabels[item.dayResult ?? ""] ?? item.dayResult ?? "Chưa kết xuất"}
                      </span>
                    </td>
                    <td>
                      <StatusBadge status={item.state} />
                    </td>
                    <td className="text-right">
                      <button
                        className="att-detail-button"
                        title="Xem chi tiết bản ghi"
                        onClick={() =>
                          navigate(`/manage/hr/attendance/records/${item.id}`)
                        }
                      >
                        Xem <ChevronRight className="w-4 h-4 text-slate-600" />
                      </button>
                    </td>
                  </tr>
                );
              })}
          </tbody>
        </table>
        </div>
        <div className="att-table-pagination" aria-label="Phân trang bản ghi chấm công">
          <span>
            Trang {page} · Hiển thị {rows.length}/{totalRecordCount} bản ghi
            {selectedDay ? ` ngày ${new Date(`${selectedDay}T00:00:00`).toLocaleDateString("vi-VN")}` : ""}
          </span>
          <div className="flex items-center gap-2">
            <button
              type="button"
              className="att-btn-action secondary text-xs"
              disabled={attendance.isLoading || page <= 1}
              onClick={() => setPage((value) => Math.max(1, value - 1))}
            >
              Trang trước
            </button>
            <button
              type="button"
              className="att-btn-action secondary text-xs"
              disabled={attendance.isLoading || !hasMoreRecords}
              onClick={() => setPage((value) => value + 1)}
            >
              Trang sau
            </button>
          </div>
        </div>
      </section>

      {/* Advanced Filter Modal */}
      {advancedOpen && (
        <div
          className="shift-modal-overlay"
          role="presentation"
          onClick={() => setAdvancedOpen(false)}
        >
          <div
            className="shift-modal-card"
            role="dialog"
            aria-modal="true"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="shift-modal-header">
              <div>
                <h3>Bộ lọc nâng cao</h3>
                <p>
                  Lọc dữ liệu theo nhân viên và trạng thái chấm công trong tháng
                  đã chọn.
                </p>
              </div>
              <button
                className="text-slate-300 hover:text-white p-1 rounded-lg"
                aria-label="Đóng bộ lọc"
                onClick={() => setAdvancedOpen(false)}
              >
                <X className="w-5 h-5" />
              </button>
            </div>
            <div className="shift-modal-body space-y-4">
              <div className="emp-field">
                <label htmlFor="attendance-filter-employee">Nhân viên</label>
                <select
                  id="attendance-filter-employee"
                  value={draftEmployeeFilter}
                  onChange={(event) =>
                    setDraftEmployeeFilter(event.target.value)
                  }
                >
                  <option value="">Tất cả nhân viên</option>
                  {(employees.data?.items ?? []).map((employee) => (
                    <option key={employee.id} value={employee.id}>
                      {employee.displayName} · {employee.employeeNumber}
                    </option>
                  ))}
                </select>
              </div>
              <div className="emp-field">
                <label htmlFor="attendance-filter-state">
                  Trạng thái chấm công
                </label>
                <select
                  id="attendance-filter-state"
                  value={draftStateFilter}
                  onChange={(event) => setDraftStateFilter(event.target.value)}
                >
                  <option value="">Tất cả trạng thái</option>
                  <option value="CheckedIn">Đang làm việc</option>
                  <option value="CheckedOut">Đã hoàn tất</option>
                  <option value="Adjusted">Đã điều chỉnh</option>
                  <option value="MissingAttendance">Thiếu công</option>
                </select>
              </div>
            </div>
            <div className="shift-modal-footer">
              <button
                className="filter-pill"
                onClick={() => {
                  resetFilters();
                  setAdvancedOpen(false);
                }}
              >
                Xóa bộ lọc
              </button>
              <button
                className="att-btn-action primary"
                onClick={() => {
                  setEmployeeFilter(draftEmployeeFilter);
                  setStateFilter(draftStateFilter);
                  setAdvancedOpen(false);
                }}
              >
                Áp dụng bộ lọc
              </button>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}

/* ==========================================================================
   3. ATTENDANCE RECORD DETAIL PAGE (/manage/hr/attendance/records/:recordId)
   ========================================================================== */
export function HrAttendanceRecordDetailPage() {
  const { recordId = "ATT-2407-003" } = useParams();
  const navigate = useNavigate();

  const exceptionRange = monthRange(new Date().toISOString().slice(0, 7));
  const attendance = useScopedAttendance(exceptionRange.from, exceptionRange.to);
  const recordQuery = useAttendanceRecord(recordId);
  const historyQuery = useAttendanceRecordHistory(recordId);
  const evidenceQuery = useAttendanceVerificationEvidence(recordId);
  const employees = useScopedEmployees();

  const record =
    recordQuery.data ??
    attendance.data?.items.find((item) => item.id === recordId);
  const employee = employees.data?.items.find(
    (item) => item.id === record?.employeeId,
  );

  const start = record?.checkInAt
    ? new Date(record.checkInAt).toLocaleTimeString("vi-VN", {
        hour: "2-digit",
        minute: "2-digit",
      })
    : "—";
  const end = record?.checkOutAt
    ? new Date(record.checkOutAt).toLocaleTimeString("vi-VN", {
        hour: "2-digit",
        minute: "2-digit",
      })
    : "—";
  const employeeName =
    record?.employeeName ??
    employee?.displayName ??
    record?.employeeNumber ??
    "Chưa xác định nhân viên";
  const businessDate = record?.businessDate ?? "Chưa có ngày công";

  if (recordQuery.isError && !record) {
    return (
      <main className="att-page">
        <section className="att-card text-center space-y-4">
          <h1>Không thể tải bản ghi chấm công</h1>
          <p className="text-sm text-rose-600">
            Vui lòng thử lại hoặc quay về danh sách.
          </p>
          <div className="flex justify-center gap-2">
            <button
              className="att-btn-action secondary"
              onClick={() => navigate("/manage/hr/attendance/records")}
            >
              <ArrowLeft className="w-4 h-4" /> Quay lại
            </button>
            <button
              className="att-btn-action primary"
              onClick={() => void recordQuery.refetch()}
            >
              Thử lại
            </button>
          </div>
        </section>
      </main>
    );
  }

  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            CHI TIẾT BẢN GHI · {recordId}
          </div>
          <h1>Hồ Sơ Bản Ghi Chấm Công</h1>
          <p>
            Lịch sử xác minh phương thức, nhật ký điều chỉnh và bằng chứng đối
            soát.
          </p>
        </div>
        <button
          className="att-btn-action secondary text-xs"
          onClick={() => navigate("/manage/hr/attendance/records")}
        >
          <ArrowLeft className="w-4 h-4" /> Quay lại danh sách
        </button>
      </header>

      <AttendanceNavTabs currentKey="records" />

      <div className="att-dashboard-grid">
        <article className="att-card">
          <div className="att-card-header">
            <div className="att-card-title">
              <h2>
                {employeeName} · Ngày {businessDate}
              </h2>
              <p>Phương thức: {record?.sourceType ?? "Chưa có dữ liệu"}</p>
            </div>
            <StatusBadge status={record?.state ?? "Chưa có dữ liệu"} />
          </div>

          <div className="grid grid-cols-2 gap-4 p-4 rounded-xl bg-slate-50 border border-slate-200">
            <div>
              <span className="text-xs text-slate-500 block">
                Giờ vào thực tế
              </span>
              <strong className="text-lg text-emerald-700 font-mono">
                {start}
              </strong>
            </div>
            <div>
              <span className="text-xs text-slate-500 block">
                Giờ ra thực tế
              </span>
              <strong className="text-lg text-blue-700 font-mono">{end}</strong>
            </div>
          </div>

          <button
            className="att-btn-action secondary"
            onClick={() => navigate("/manage/hr/attendance/exceptions")}
          >
            Mở xử lý ngoại lệ
          </button>
        </article>

        <aside className="att-card">
          <span className="eyebrow">LỊCH SỬ DỮ LIỆU</span>
          <h3>Nhật ký ghi nhận bất biến</h3>
          <div className="space-y-3 pt-2">
            {historyQuery.isLoading && (
              <p className="text-sm text-slate-500">Đang tải lịch sử...</p>
            )}
            {historyQuery.isError && (
              <div className="space-y-2">
                <p className="text-sm text-rose-600">
                  Không thể tải lịch sử bản ghi.
                </p>
                <button
                  className="att-btn-action secondary text-xs"
                  onClick={() => void historyQuery.refetch()}
                >
                  Thử lại
                </button>
              </div>
            )}
            {!historyQuery.isLoading &&
              !historyQuery.isError &&
              (historyQuery.data?.items ?? []).length === 0 && (
                <p className="text-sm text-slate-500">
                  Chưa có lịch sử xử lý cho bản ghi này.
                </p>
              )}
            {(historyQuery.data?.items ?? []).map((item) => (
              <div
                key={item.id}
                className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs space-y-1"
              >
                <strong className="block text-slate-900">
                  {item.transition}
                </strong>
                <span className="text-slate-500">
                  {new Date(item.occurredAtUtc).toLocaleString("vi-VN")} ·{" "}
                  {item.actor}
                </span>
              </div>
            ))}
          </div>
        </aside>
      </div>

      <section className="att-card mt-4">
        <div className="att-card-header">
          <div className="att-card-title">
            <span className="eyebrow">BẰNG CHỨNG XÁC MINH</span>
            <h3>Chi tiết phương thức chấm công</h3>
            <p>
              Hiển thị kết quả an toàn của từng bước; không hiển thị QR token
              hoặc dữ liệu sinh trắc học thô.
            </p>
          </div>
        </div>
        {evidenceQuery.isLoading && (
          <p className="text-sm text-slate-500">
            Đang tải bằng chứng xác minh...
          </p>
        )}
        {evidenceQuery.isError && (
          <div className="space-y-2">
            <p className="text-sm text-rose-600">
              Không thể tải bằng chứng xác minh.
            </p>
            <button
              className="att-btn-action secondary text-xs"
              onClick={() => void evidenceQuery.refetch()}
            >
              Thử lại
            </button>
          </div>
        )}
        {!evidenceQuery.isLoading &&
          !evidenceQuery.isError &&
          (evidenceQuery.data?.items ?? []).length === 0 && (
            <p className="text-sm text-slate-500">
              Chưa có phiên xác minh được liên kết với bản ghi này.
            </p>
          )}
        <div className="space-y-4">
          {(evidenceQuery.data?.items ?? []).map((session) => {
            const steps = [
              ["Wi-Fi", session.wifi],
              ["GPS", session.gps],
              ...(session.qr.status === "Verified" ? [["Mã QR · lượt cũ", session.qr] as const] : []),
              ["Khuôn mặt", session.face],
            ] as const;
            return (
              <div
                key={session.sessionId}
                className="rounded-xl border border-slate-200 p-4"
              >
                <div className="flex flex-wrap items-center justify-between gap-2 mb-3">
                  <strong>
                    {session.action === "CheckIn"
                      ? "Xác minh giờ vào"
                      : "Xác minh giờ ra"}
                  </strong>
                  <span className="text-xs text-slate-500">
                    {new Date(session.createdAtUtc).toLocaleString("vi-VN")}
                  </span>
                </div>
                <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-3">
                  {steps.map(([label, step]) => (
                    <div
                      key={label}
                      className="rounded-lg bg-slate-50 border border-slate-200 p-3 text-sm"
                    >
                      <div className="flex items-center justify-between gap-2">
                        <strong>{label}</strong>
                        <StatusBadge
                          status={
                            step.status === "Verified"
                              ? "Đã xác minh"
                              : "Chưa xác minh"
                          }
                        />
                      </div>
                      {step.verifiedAtUtc && (
                        <p className="text-xs text-slate-500 mt-2">
                          {new Date(step.verifiedAtUtc).toLocaleString("vi-VN")}
                        </p>
                      )}
                      {step.safeReference && (
                        <p className="text-xs text-slate-600 mt-1">
                          {step.safeReference}
                        </p>
                      )}
                      {step.distanceMeters != null && (
                        <p className="text-xs text-slate-600 mt-1">
                          Khoảng cách: {step.distanceMeters} m
                        </p>
                      )}
                      {step.accuracyMeters != null && (
                        <p className="text-xs text-slate-600 mt-1">
                          Độ chính xác: {step.accuracyMeters} m
                        </p>
                      )}
                      {step.matchScore != null && (
                        <p className="text-xs text-slate-600 mt-1">
                          Face match: {(step.matchScore * 100).toFixed(1)}%
                        </p>
                      )}
                      {step.livenessScore != null && (
                        <p className="text-xs text-slate-600 mt-1">
                          Liveness: {(step.livenessScore * 100).toFixed(1)}%
                        </p>
                      )}
                      {step.decisionThreshold != null && (
                        <p className="text-xs text-slate-600 mt-1">
                          Ngưỡng: {(step.decisionThreshold * 100).toFixed(1)}%
                        </p>
                      )}
                      {step.providerVersion && (
                        <p className="text-xs text-slate-500 mt-1">
                          Provider: {step.providerVersion}
                        </p>
                      )}
                      {label === "Khuôn mặt" && (
                        <p className="text-xs text-slate-500 mt-1">
                          Ảnh:{" "}
                          {step.evidenceImageAvailable
                            ? "Có reference bảo mật"
                            : "Không có"}
                        </p>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            );
          })}
        </div>
      </section>
    </main>
  );
}

/* ==========================================================================
   4. ATTENDANCE EXCEPTIONS PAGE (/manage/hr/attendance/exceptions) — Brand New UI Pattern
   ========================================================================== */
export function HrAttendanceExceptionsPage() {
  const navigate = useNavigate();
  const [selected, setSelected] = useState<string | null>(null);
  const [exceptionSearch, setExceptionSearch] = useState("");
  const [statusTab, setStatusTab] = useState<"all" | "pending" | "resolved">(
    "all",
  );

  const exceptions = useAttendanceExceptions();
  const exceptionRange = monthRange(new Date().toISOString().slice(0, 7));
  const attendance = useScopedAttendance(exceptionRange.from, exceptionRange.to);
  const employees = useScopedEmployees();

  const recordById = new Map(
    (attendance.data?.items ?? []).map((item) => [item.id, item]),
  );
  const names = new Map(
    (employees.data?.items ?? []).map((item) => [item.id, item.displayName]),
  );

  const apiRows = (exceptions.data?.items ?? []).map((item) => {
    const record = recordById.get(item.recordId);
    return [
      item.id,
      record ? (names.get(record.employeeId) ?? record.employeeId) : "—",
      item.exceptionType,
      item.reviewState,
      record ? record.businessDate : "—",
    ];
  });

  const rows = apiRows;

  const filteredRows = useMemo(() => {
    return rows.filter(([id, name, issue, status]) => {
      const term = exceptionSearch.trim().toLowerCase();
      const matchSearch =
        !term ||
        id.toLowerCase().includes(term) ||
        name.toLowerCase().includes(term) ||
        issue.toLowerCase().includes(term);
      const isPending =
        status === "Cần xử lý" ||
        status === "Chờ HR xác minh" ||
        status === "Pending";
      const matchStatus =
        statusTab === "all" ||
        (statusTab === "pending" ? isPending : !isPending);
      return matchSearch && matchStatus;
    });
  }, [rows, exceptionSearch, statusTab]);

  const activeExceptionItem = useMemo(() => {
    if (!selected) return null;
    return rows.find((r) => r[0] === selected);
  }, [rows, selected]);

  const pendingCount = rows.filter(
    (r) =>
      r[3] === "Cần xử lý" || r[3] === "Chờ HR xác minh" || r[3] === "Pending",
  ).length;
  const resolvedCount = rows.length - pendingCount;

  return (
    <main className="att-page">
      {/* Brand-New Hero Header Banner */}
      <section className="att-hero-banner">
        <div className="att-hero-title-group">
          <div className="att-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            ATTENDANCE EXCEPTIONS CENTER
          </div>
          <h1>Trung Tâm Rà Soát &amp; Xử Lý Ngoại Lệ</h1>
          <p>
            Mọi trường hợp bất thường (đi muộn, về sớm, thiếu dập thẻ, chồng lấn
            phép) cần được giải quyết dứt điểm trước khi đóng kỳ.
          </p>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          {(["all", "pending", "resolved"] as const).map((tabKey) => (
            <button
              key={tabKey}
              className={`filter-pill ${statusTab === tabKey ? "active" : ""}`}
              onClick={() => setStatusTab(tabKey)}
            >
              {tabKey === "all"
                ? "Tất cả"
                : tabKey === "pending"
                  ? "Cần xử lý"
                  : "Đã xử lý"}
              <span className="filter-count">
                {tabKey === "all"
                  ? rows.length
                  : tabKey === "pending"
                    ? pendingCount
                    : resolvedCount}
              </span>
            </button>
          ))}
        </div>
      </section>

      {/* Navigation Tabs */}
      <AttendanceNavTabs currentKey="exceptions" />

      {/* KPI Metrics Ribbon */}
      <section className="att-metrics-grid">
        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#d97706",
              "--att-icon-bg": "#fffbeb",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Tổng ngoại lệ ghi nhận</span>
            <div className="att-metric-icon">
              <AlertTriangle className="w-5 h-5 text-amber-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {exceptions.isLoading ? "—" : rows.length}
          </div>
          <div className="att-metric-footer">
            Phát hiện tự động bởi thuật toán chấm công
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#dc2626",
              "--att-icon-bg": "#fef2f2",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Cần HR xử lý khẩn</span>
            <div className="att-metric-icon">
              <Clock3 className="w-5 h-5 text-rose-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {exceptions.isLoading ? "—" : pendingCount}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-rose-700">
              Blocker không thể chốt lương
            </span>
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#16a34a",
              "--att-icon-bg": "#f0fdf4",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Đã giải trình / Đã duyệt</span>
            <div className="att-metric-icon">
              <CheckCircle2 className="w-5 h-5 text-emerald-600" />
            </div>
          </div>
          <div className="att-metric-value">
            {exceptions.isLoading ? "—" : resolvedCount}
          </div>
          <div className="att-metric-footer">
            <span className="font-bold text-emerald-700">
              Đã có bằng chứng xác minh
            </span>
          </div>
        </article>

        <article
          className="att-metric-card"
          style={
            {
              "--att-accent": "#1e3a8a",
              "--att-icon-bg": "#eef2ff",
            } as React.CSSProperties
          }
        >
          <div className="att-metric-header">
            <span>Chuẩn hóa kỳ công</span>
            <div className="att-metric-icon">
              <ShieldCheck className="w-5 h-5 text-blue-800" />
            </div>
          </div>
          <div className="att-metric-value text-xl font-bold text-blue-900">
            Chuẩn 100%
          </div>
          <div className="att-metric-footer">Đủ điều kiện chuyển Payroll</div>
        </article>
      </section>

      {/* Control Toolbar */}
      <section className="att-toolbar">
        <div className="att-search-input">
          <Search className="att-search-icon w-4 h-4" />
          <input
            value={exceptionSearch}
            onChange={(e) => setExceptionSearch(e.target.value)}
            placeholder="Tìm theo tên nhân viên, mã ngoại lệ (EX-), loại lỗi..."
          />
        </div>

        <div className="flex items-center gap-2">
          <button
            className="att-btn-action secondary text-xs"
            onClick={() => navigate("/manage/hr/attendance/records")}
          >
            <Clock className="w-3.5 h-3.5 text-slate-600" /> Mở bản ghi
          </button>
          <button
            className="att-btn-action secondary text-xs"
            onClick={() => navigate("/manage/hr/attendance/periods")}
          >
            <LockKeyhole className="w-3.5 h-3.5 text-slate-600" /> Mở chốt kỳ
          </button>
        </div>
      </section>

      {/* Ultra-Modern Data Table Container */}
      <section className="att-table-container">
        <div className="att-table-head">
          <h2>
            Danh sách ngoại lệ chấm công{" "}
            <span className="text-slate-400 font-normal text-sm">
              ({filteredRows.length})
            </span>
          </h2>
        </div>

        <table className="att-table">
          <thead>
            <tr>
              <th>Ngoại lệ &amp; Nhân viên</th>
              <th>Ngày công</th>
              <th>Loại ngoại lệ phát hiện</th>
              <th>Trạng thái rà soát</th>
              <th className="text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {exceptions.isLoading && (
              <tr>
                <td
                  colSpan={5}
                  className="text-center py-8 text-slate-500 font-medium"
                >
                  Đang tải danh sách ngoại lệ...
                </td>
              </tr>
            )}
            {!exceptions.isLoading && filteredRows.length === 0 && (
              <tr>
                <td
                  colSpan={5}
                  className="text-center py-10 text-slate-500 font-medium"
                >
                  Không tìm thấy ngoại lệ phù hợp với điều kiện lọc.
                </td>
              </tr>
            )}
            {filteredRows.map(([id, name, issue, status, date]) => (
              <tr key={id}>
                <td>
                  <div className="flex items-center gap-3">
                    <div
                      className="w-10 h-10 rounded-full text-white font-extrabold flex items-center justify-center text-xs shadow-xs"
                      style={{ background: avatarBgColor(name) }}
                    >
                      {name.split(" ").slice(-1)[0]?.[0] ?? name[0]}
                    </div>
                    <div>
                      <strong className="block text-slate-900 font-extrabold text-sm">
                        {name}
                      </strong>
                      <span className="font-mono text-indigo-700 bg-indigo-50 border border-indigo-100 px-1.5 py-0.2 rounded text-xs font-bold">
                        {id}
                      </span>
                    </div>
                  </div>
                </td>
                <td>
                  <strong className="text-slate-800 font-bold text-sm">
                    {date}
                  </strong>
                </td>
                <td>
                  <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-lg bg-amber-50 text-amber-900 border border-amber-200 text-xs font-bold">
                    <AlertTriangle className="w-3.5 h-3.5 text-amber-600 flex-shrink-0" />
                    {issue}
                  </span>
                </td>
                <td>
                  <StatusBadge status={status} />
                </td>
                <td className="text-right">
                  <button
                    className="att-btn-action primary text-xs h-9 px-3.5"
                    onClick={() => setSelected(id)}
                  >
                    <Search className="w-3.5 h-3.5" /> Rà soát chi tiết
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>

      {/* Upgraded Inspection Side Drawer */}
      {selected && (
        <div className="drawer-backdrop" onMouseDown={() => setSelected(null)}>
          <aside
            className="drawer"
            role="dialog"
            aria-modal="true"
            onMouseDown={(e) => e.stopPropagation()}
          >
            <div className="flex items-center justify-between border-b border-slate-200 pb-4 mb-4">
              <div>
                <span className="px-2.5 py-0.5 rounded-md bg-indigo-100 text-indigo-900 font-mono text-xs font-extrabold">
                  {selected}
                </span>
                <h2 className="text-lg font-extrabold text-slate-900 mt-1 mb-0">
                  Rà soát ngoại lệ chấm công
                </h2>
              </div>
              <button
                className="text-slate-400 hover:text-slate-700 p-1.5 rounded-lg hover:bg-slate-100 transition-colors"
                onClick={() => setSelected(null)}
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {activeExceptionItem && (
              <div className="space-y-4">
                <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2">
                  <div className="flex justify-between items-center">
                    <span className="text-xs font-bold text-slate-500 uppercase">
                      Nhân viên
                    </span>
                    <strong className="text-slate-900 text-sm font-bold">
                      {activeExceptionItem[1]}
                    </strong>
                  </div>
                  <div className="flex justify-between items-center">
                    <span className="text-xs font-bold text-slate-500 uppercase">
                      Loại ngoại lệ
                    </span>
                    <span className="text-amber-800 font-bold text-xs">
                      {activeExceptionItem[2]}
                    </span>
                  </div>
                  <div className="flex justify-between items-center">
                    <span className="text-xs font-bold text-slate-500 uppercase">
                      Trạng thái hiện tại
                    </span>
                    <StatusBadge status={activeExceptionItem[3]} />
                  </div>
                </div>

                <div className="p-4 rounded-xl bg-amber-50 border border-amber-200 text-xs space-y-1.5">
                  <strong className="text-amber-900 font-bold block flex items-center gap-1.5">
                    <AlertTriangle className="w-4 h-4 text-amber-600" /> Yêu cầu
                    chuẩn hóa phân loại
                  </strong>
                  <p className="text-amber-800 leading-relaxed">
                    Đối soát bằng chứng dập thẻ, vị trí GPS/Wi-Fi hoặc đơn giải
                    trình từ nhân viên trước khi xác nhận tính đúng đắn cho kỳ
                    chốt lương.
                  </p>
                </div>

                <div className="space-y-2 pt-2">
                  <span className="text-xs font-bold text-slate-500 uppercase tracking-wider block">
                    Danh mục kiểm tra tuân thủ
                  </span>
                  {[
                    "Kiểm tra thời điểm dập thẻ thực tế",
                    "Đối soát với lịch làm việc phân công",
                    "Đã có giải trình chấp thuận từ Quản lý",
                  ].map((checkText, idx) => (
                    <div
                      key={idx}
                      className="flex items-center gap-2.5 p-2.5 rounded-lg bg-white border border-slate-200 text-xs font-medium text-slate-700"
                    >
                      <div className="w-4 h-4 rounded-full bg-emerald-100 text-emerald-700 flex items-center justify-center flex-shrink-0">
                        <Check className="w-3 h-3" />
                      </div>
                      <span>{checkText}</span>
                    </div>
                  ))}
                </div>

                <div className="pt-4 border-t border-slate-200 flex flex-col gap-2">
                  <button
                    className="att-btn-action primary w-full justify-center"
                    onClick={() => {
                      toast.success(`Đã hoàn tất rà soát ngoại lệ ${selected}`);
                      setSelected(null);
                    }}
                  >
                    <Check className="w-4 h-4" /> Hoàn tất rà soát ngoại lệ
                  </button>
                  <button
                    className="att-btn-action secondary w-full justify-center text-xs"
                    onClick={() => setSelected(null)}
                  >
                    Đóng cửa sổ
                  </button>
                </div>
              </div>
            )}
          </aside>
        </div>
      )}
    </main>
  );
}

/* ==========================================================================
   5. ATTENDANCE ADJUSTMENTS PAGE (/manage/hr/attendance/adjustments)
   ========================================================================== */
export function HrAttendanceAdjustmentsPage() {
  const attendance = useScopedAttendance("2026-07-01", "2026-07-31");
  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">LỊCH SỬ ĐIỀU CHỈNH</div>
          <h1>Nhật Ký Điều Chỉnh Chấm Công</h1>
          <p>
            Theo dõi dấu vết thao tác điều chỉnh công, kiểm tra stale version và
            lý do đi kèm.
          </p>
        </div>
      </header>

      <AttendanceNavTabs currentKey="adjustments" />

      <section className="att-table-container">
        <table className="att-table">
          <thead>
            <tr>
              <th>Mã điều chỉnh</th>
              <th>Nhân viên</th>
              <th>Nội dung thay đổi</th>
              <th>Trạng thái ghi nhận</th>
            </tr>
          </thead>
          <tbody>
            {!isApiMode &&
              [
                [
                  "ADJ-071",
                  "Minh Trần",
                  "Bổ sung giờ ra 17:35 (Quên dập thẻ)",
                  "Chờ xác minh",
                ],
                [
                  "ADJ-070",
                  "Huy Nguyễn",
                  "Điều chỉnh giờ vào 08:31 → 08:05",
                  "Đã commit",
                ],
              ].map((row) => (
                <tr key={row[0]}>
                  <td>
                    <strong className="font-mono text-slate-900">
                      {row[0]}
                    </strong>
                  </td>
                  <td>
                    <strong className="text-slate-800">{row[1]}</strong>
                  </td>
                  <td>{row[2]}</td>
                  <td>
                    <StatusBadge status={row[3]} />
                  </td>
                </tr>
              ))}
            {isApiMode && (
              <tr>
                <td colSpan={4}>
                  {attendance.isLoading
                    ? "Đang tải dữ liệu từ API…"
                    : "Chưa có API truy vấn lịch sử điều chỉnh được cấu hình."}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </section>
    </main>
  );
}

/* ==========================================================================
   6. ATTENDANCE AUDIT PAGE (/manage/hr/attendance/audit)
   ========================================================================== */
export function HrAttendanceAuditPage() {
  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">AUDIT LOG CHẤM CÔNG</div>
          <h1>Nhật Ký Audit Tra Cứu Chấm Công</h1>
          <p>
            Kiểm tra dấu vết xác thực, phương thức dập thẻ và lịch sử đối soát
            hệ thống.
          </p>
        </div>
      </header>

      <AttendanceNavTabs currentKey="audit" />

      <section className="att-table-container">
        <table className="att-table">
          <thead>
            <tr>
              <th>Mã Audit</th>
              <th>Thao tác</th>
              <th>Người thực hiện</th>
              <th>Thời gian</th>
            </tr>
          </thead>
          <tbody>
            {[
              [
                "AUD-901",
                "Xác thực GPS / Wi-Fi Check-in",
                "Minh Trần",
                "08:03 · 25/07/2026",
              ],
              [
                "AUD-900",
                "Giải trình đi muộn EX-0718",
                "Huy Nguyễn",
                "10:15 · 24/07/2026",
              ],
            ].map(([id, action, user, time]) => (
              <tr key={id}>
                <td>
                  <strong className="font-mono text-slate-900">{id}</strong>
                </td>
                <td>
                  <strong className="text-slate-800">{action}</strong>
                </td>
                <td>{user}</td>
                <td>
                  <span className="font-mono text-xs text-slate-500">
                    {time}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </main>
  );
}

/* ==========================================================================
   7. ATTENDANCE PERIOD CLOSING PAGE (/manage/hr/attendance/periods/:periodId/closing)
   ========================================================================== */
export function HrAttendancePeriodPage() {
  return <HrAttendanceRecordsPage />;
}
