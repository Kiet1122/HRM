import { useState } from "react";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import {
  CalendarDays,
  CheckCircle2,
  ChevronRight,
  Clock,
  FileCheck2,
  Info,
  RefreshCw,
  Search,
  ShieldCheck,
  Sparkles,
  UserRound,
  X,
  XCircle,
} from "lucide-react";
import { toast } from "sonner";
import { StatusBadge } from "@/shared/components/ui/StatusBadge";
import {
  useLeaveBalances,
  useLeaveDecision,
  useScopedEmployees,
  useScopedLeaveRequest,
  useScopedLeaveRequests,
} from "@/core/api/hooks";
import { EmptyState, LoadingState } from "@/shared/components/feedback/FeedbackStates";

const leaveTypeLabels: Record<string, string> = {
  Annual: "Phép năm",
  Marriage: "Kết hôn",
  ChildMarriage: "Con kết hôn",
  Bereavement: "Tang chế",
  Sick: "Ốm đau",
  Maternity: "Thai sản",
  WorkInjury: "Tai nạn lao động",
  Unpaid: "Nghỉ không hưởng lương",
};

const labelLeaveType = (value: string) => leaveTypeLabels[value] ?? value;

function LeaveHeader({
  title,
  description,
  onRefresh,
}: {
  title: string;
  description: string;
  onRefresh?: () => void;
}) {
  const location = useLocation();
  const currentPath = location.pathname;

  return (
    <div className="space-y-4">
      {/* Executive Hero Header Banner */}
      <section className="leave-hero-banner">
        <div className="leave-hero-title-group">
          <div className="leave-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            QUẢN TRỊ NGHỈ PHÉP · LEAVE MANAGEMENT SUITE
          </div>
          <h1>{title}</h1>
          <p>{description}</p>
        </div>

        {onRefresh && (
          <button className="cal-btn secondary text-xs" onClick={onRefresh}>
            <RefreshCw className="w-4 h-4 text-slate-600" />
            Làm mới dữ liệu
          </button>
        )}
      </section>

      {/* Sub-Navigation Tabs */}
      <nav className="leave-nav-tabs" aria-label="Leave navigation">
        <Link
          to="/manage/hr/leave"
          className={`leave-tab-btn ${currentPath === "/manage/hr/leave" ? "active" : ""}`}
        >
          <CalendarDays className="w-4 h-4" />
          Tổng quan
        </Link>
        <Link
          to="/manage/hr/leave/approvals"
          className={`leave-tab-btn ${currentPath.startsWith("/manage/hr/leave/approvals") ? "active" : ""}`}
        >
          <FileCheck2 className="w-4 h-4" />
          Duyệt cuối (HR)
        </Link>
        <Link
          to="/manage/hr/leave/balances"
          className={`leave-tab-btn ${currentPath === "/manage/hr/leave/balances" ? "active" : ""}`}
        >
          <ShieldCheck className="w-4 h-4" />
          Số dư phép
        </Link>
        <Link
          to="/manage/hr/leave/calendar"
          className={`leave-tab-btn ${currentPath === "/manage/hr/leave/calendar" ? "active" : ""}`}
        >
          <Clock className="w-4 h-4" />
          Lịch nghỉ công ty
        </Link>
      </nav>
    </div>
  );
}

const employeeNames = (items: Array<{ id: string; displayName: string }>) =>
  new Map(items.map((item) => [item.id, item.displayName]));

export function HrLeaveDashboardPage() {
  const requests = useScopedLeaveRequests();
  const balances = useLeaveBalances();
  const employees = useScopedEmployees();
  const navigate = useNavigate();
  const names = employeeNames(employees.data?.items ?? []);
  const rows = requests.data?.items ?? [];
  const managerApproved = rows.filter((x) => x.status === "ManagerApproved");
  const needInfo = rows.filter((x) => x.status === "InformationRequired");

  return (
    <main className="leave-page">
      <LeaveHeader
        title="Vận Hành & Quản Trị Nghỉ Phép"
        description="Phê duyệt cuối cùng, kiểm soát số dư phép và theo dõi lịch nghỉ phép toàn công ty trong phạm vi HR."
        onRefresh={() => {
          void requests.refetch();
          void balances.refetch();
          void employees.refetch();
        }}
      />

      {/* KPI Stat Ribbon */}
      <section className="leave-metrics-grid">
        <article className="leave-metric-card">
          <div className="leave-metric-icon">
            <CalendarDays className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{managerApproved.length}</span>
          <span className="leave-metric-label">Chờ HR duyệt cuối</span>
          <span className="leave-metric-sub">Đã qua bước Quản lý trực tiếp</span>
        </article>

        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: "#fffbeb", color: "#d97706" }}>
            <UserRound className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{needInfo.length}</span>
          <span className="leave-metric-label">Cần bổ sung thông tin</span>
          <span className="leave-metric-sub">Đã trả về người tạo yêu cầu</span>
        </article>

        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: "#f0fdf4", color: "#16a34a" }}>
            <ShieldCheck className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">
            {balances.data?.items.length ?? "—"}
          </span>
          <span className="leave-metric-label">Hồ sơ số dư đang quản lý</span>
          <span className="leave-metric-sub">Bản ghi số dư trong database</span>
        </article>
      </section>

      {/* Priority Queue Card */}
      <section className="leave-card">
        <div className="leave-card-head">
          <div className="leave-card-title">
            <h2>Hàng đợi ưu tiên xử lý</h2>
            <p>Các yêu cầu nghỉ phép đã được Quản lý trực tiếp phê duyệt và đang chờ HR quyết định.</p>
          </div>
        </div>

        {managerApproved.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="space-y-2.5">
            {managerApproved.slice(0, 10).map((item, index) => (
              <button
                key={item.id}
                className="leave-priority-item"
                onClick={() => navigate(`/manage/hr/leave/approvals/${item.id}`)}
              >
                <div className="flex items-center gap-3.5 min-w-0">
                  <span className="leave-index-badge">{index + 1}</span>
                  <div className="text-left min-w-0">
                    <strong className="text-sm text-slate-900 font-bold block truncate">
                      {names.get(item.employeeId) ?? item.employeeId} · {item.startDate} – {item.endDate}
                    </strong>
                    <span className="text-xs text-slate-500 font-medium">
                      {labelLeaveType(item.leaveType)} · <strong>{item.quantity} ngày</strong>
                    </span>
                  </div>
                </div>

                <div className="flex items-center gap-3 flex-shrink-0">
                  <StatusBadge status={item.status} />
                  <ChevronRight className="w-4 h-4 text-slate-400" />
                </div>
              </button>
            ))}
          </div>
        )}
      </section>
    </main>
  );
}

export function HrLeaveApprovalsPage() {
  const [query, setQuery] = useState("");
  const navigate = useNavigate();
  const queue = useScopedLeaveRequests("ManagerApproved");
  const employees = useScopedEmployees();
  const names = employeeNames(employees.data?.items ?? []);
  const rows = (queue.data?.items ?? []).filter((item) =>
    `${item.id} ${names.get(item.employeeId) ?? item.employeeId} ${item.leaveType}`
      .toLowerCase()
      .includes(query.toLowerCase()),
  );

  return (
    <main className="leave-page">
      <LeaveHeader
        title="Hàng Đợi Phê Duyệt Cuối (HR)"
        description="HR chỉ xử lý và ra quyết định chính thức đối với các yêu cầu đã được Quản lý trực tiếp phê duyệt."
        onRefresh={() => {
          void queue.refetch();
          void employees.refetch();
        }}
      />

      <section className="leave-card">
        {/* Search & Filter Toolbar */}
        <div className="leave-toolbar">
          <div className="leave-search-input">
            <Search className="leave-search-icon w-4 h-4" />
            <input
              aria-label="Tìm yêu cầu nghỉ phép"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Tìm theo mã yêu cầu, nhân viên, loại phép..."
            />
          </div>

          <div className="text-xs font-semibold text-slate-500">
            Tìm thấy <strong>{rows.length}</strong> yêu cầu chờ duyệt
          </div>
        </div>

        {queue.isLoading ? (
          <LoadingState />
        ) : rows.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="att-table-container">
            <table className="att-table">
              <thead>
                <tr>
                  <th>Mã yêu cầu</th>
                  <th>Nhân viên</th>
                  <th>Khoảng thời gian</th>
                  <th>Loại phép</th>
                  <th>Số ngày</th>
                  <th>Trạng thái</th>
                  <th className="text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((item) => (
                  <tr key={item.id}>
                    <td>
                      <strong className="font-mono font-bold text-slate-900 text-xs">
                        {item.id}
                      </strong>
                    </td>
                    <td>
                      <strong className="text-slate-900 text-xs">
                        {names.get(item.employeeId) ?? item.employeeId}
                      </strong>
                    </td>
                    <td>
                      <span className="text-xs font-semibold text-slate-700">
                        {item.startDate} → {item.endDate}
                      </span>
                    </td>
                    <td>
                      <span className="text-xs font-medium text-slate-700">
                        {labelLeaveType(item.leaveType)}
                      </span>
                    </td>
                    <td>
                      <span className="text-xs font-bold text-indigo-700">
                        {item.quantity} ngày
                      </span>
                    </td>
                    <td>
                      <StatusBadge status={item.status} />
                    </td>
                    <td className="text-right">
                      <button
                        className="cal-btn secondary text-xs h-8 px-3"
                        onClick={() =>
                          navigate(`/manage/hr/leave/approvals/${item.id}`)
                        }
                      >
                        Xử lý <ChevronRight className="w-3.5 h-3.5 ml-1" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </main>
  );
}

export function HrLeaveApprovalDetailPage() {
  const { requestId = "" } = useParams();
  const request = useScopedLeaveRequest(requestId);
  const employees = useScopedEmployees();
  const mutation = useLeaveDecision("hr");
  const navigate = useNavigate();
  const item = request.data;
  const [dialog, setDialog] = useState<"approve" | "reject" | "info" | null>(
    null,
  );
  const [comment, setComment] = useState("");
  const managerApproved = item?.status === "ManagerApproved";
  const employeeName = item
    ? employeeNames(employees.data?.items ?? []).get(item.employeeId) ?? item.employeeId
    : "";

  const commit = async () => {
    if (!dialog || !item) return;
    try {
      await mutation.mutateAsync({
        requestId: item.id,
        version: item.version,
        action:
          dialog === "approve"
            ? "Approve"
            : dialog === "reject"
              ? "Reject"
              : "RequestInformation",
        comment,
      });
      toast.success("Đã lưu quyết định nghỉ phép và audit log.");
      setDialog(null);
      setComment("");
      void request.refetch();
    } catch (error) {
      toast.error(
        error instanceof Error ? error.message : "Không thể lưu quyết định",
      );
    }
  };

  if (request.isLoading) {
    return (
      <main className="leave-page">
        <LoadingState />
      </main>
    );
  }

  if (!item) {
    return (
      <main className="leave-page">
        <LeaveHeader
          title="Chi Tiết Nghỉ Phép"
          description="Không tìm thấy yêu cầu hoặc bạn không có quyền xem."
        />
        <EmptyState />
      </main>
    );
  }

  return (
    <main className="leave-page">
      <LeaveHeader
        title={`Phê Duyệt Nghỉ Phép · ${item.id}`}
        description="Kiểm tra trình tự phê duyệt của Quản lý trực tiếp và số dư phép trước khi ra quyết định."
      />

      <section className="leave-detail-grid">
        {/* Main Request Detail Card */}
        <article className="leave-card">
          <div className="leave-card-head">
            <div>
              <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
                MÃ YÊU CẦU: {item.id}
              </span>
              <h2 className="text-lg font-extrabold text-slate-900 mt-0.5">
                Nhân viên: {employeeName}
              </h2>
              <p className="text-xs text-slate-500">
                Thời gian: <strong>{item.startDate}</strong> đến <strong>{item.endDate}</strong> ({item.quantity} ngày)
              </p>
            </div>
            <StatusBadge status={item.status} />
          </div>

          {!managerApproved && (
            <div className="p-3.5 rounded-2xl bg-amber-50 border border-amber-200 text-amber-900 text-xs font-semibold flex items-center gap-2.5">
              <Info className="w-4 h-4 flex-shrink-0 text-amber-700" />
              <span>
                Chưa đến bước HR: Yêu cầu cần được Quản lý trực tiếp phê duyệt trước khi HR xử lý.
              </span>
            </div>
          )}

          {/* Key Facts Summary */}
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 p-4 rounded-2xl bg-slate-50 border border-slate-200 text-xs">
            <div>
              <span className="text-slate-500 block text-[11px] font-bold uppercase">Loại phép</span>
              <strong className="text-slate-900 text-sm">{labelLeaveType(item.leaveType)}</strong>
            </div>
            <div>
              <span className="text-slate-500 block text-[11px] font-bold uppercase">Số lượng</span>
              <strong className="text-indigo-700 text-sm">{item.quantity} ngày</strong>
            </div>
            <div>
              <span className="text-slate-500 block text-[11px] font-bold uppercase">Bước duyệt quản lý</span>
              <strong className={managerApproved ? "text-emerald-700 text-sm" : "text-amber-700 text-sm"}>
                {managerApproved ? "Đã duyệt" : "Chưa hoàn tất"}
              </strong>
            </div>
          </div>

          {/* Action Button Row */}
          <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-100 flex-wrap">
            <button
              className="cal-btn secondary text-xs"
              onClick={() => navigate("/manage/hr/leave/approvals")}
            >
              Quay lại danh sách
            </button>
            <button
              className="cal-btn secondary text-xs"
              disabled={!managerApproved || mutation.isPending}
              onClick={() => setDialog("info")}
            >
              <Info className="w-4 h-4 text-amber-600" /> Yêu cầu bổ sung
            </button>
            <button
              className="cal-btn secondary text-xs"
              style={{ color: "#e11d48", borderColor: "#fecdd3" }}
              disabled={!managerApproved || mutation.isPending}
              onClick={() => setDialog("reject")}
            >
              <XCircle className="w-4 h-4 text-rose-600" /> Từ chối
            </button>
            <button
              className="cal-btn primary text-xs"
              disabled={!managerApproved || mutation.isPending}
              onClick={() => setDialog("approve")}
            >
              <CheckCircle2 className="w-4 h-4 text-white" /> Phê duyệt cuối
            </button>
          </div>
        </article>

        {/* Timeline Decision History Aside */}
        <aside className="leave-card">
          <div className="leave-card-head">
            <div className="leave-card-title">
              <span className="text-[11px] font-bold text-indigo-700 uppercase tracking-wider block">
                AUDIT LOG
              </span>
              <h3>Lịch sử quyết định</h3>
            </div>
          </div>

          {item.decisions.length === 0 ? (
            <p className="text-xs text-slate-500 text-center py-4">Chưa có quyết định nào.</p>
          ) : (
            <div className="leave-timeline-list">
              {item.decisions.map((decision, index) => (
                <div key={`${decision.stage}-${decision.decidedAt}-${index}`} className="leave-timeline-item">
                  <strong className="text-xs font-bold text-slate-900">
                    {decision.stage} · {decision.action}
                  </strong>
                  <span className="text-[11px] text-slate-500 font-mono">
                    {new Date(decision.decidedAt).toLocaleString("vi-VN")}
                  </span>
                  {decision.comment && (
                    <p className="text-xs text-slate-700 bg-slate-50 p-2 rounded-lg border border-slate-200 mt-1">
                      {decision.comment}
                    </p>
                  )}
                </div>
              ))}
            </div>
          )}
        </aside>
      </section>

      {/* Confirmation Decision Modal */}
      {dialog && (
        <div className="cal-modal-backdrop" role="presentation" onClick={() => setDialog(null)}>
          <div
            className="cal-modal-card"
            role="dialog"
            aria-modal="true"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="cal-modal-header">
              <h3>
                {dialog === "approve"
                  ? "Xác nhận phê duyệt cuối"
                  : dialog === "reject"
                  ? "Từ chối yêu cầu nghỉ phép"
                  : "Yêu cầu bổ sung thông tin"}
              </h3>
              <button
                className="w-8 h-8 rounded-full hover:bg-slate-100 flex items-center justify-center text-slate-500 transition"
                aria-label="Đóng"
                onClick={() => setDialog(null)}
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-4">
              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Ghi chú / Lý do quyết định <span className="text-rose-500">*</span>
                </label>
                <textarea
                  rows={3}
                  className="w-full p-3 border border-slate-300 rounded-xl bg-slate-50 font-medium text-slate-900 focus:bg-white focus:border-indigo-600 outline-none transition text-sm"
                  value={comment}
                  onChange={(event) => setComment(event.target.value)}
                  placeholder="Nhập ghi chú hoặc lý do xử lý..."
                  autoFocus
                />
              </div>

              <div className="flex items-center justify-end gap-2 pt-3 border-t border-slate-100">
                <button
                  className="cal-btn secondary text-xs"
                  onClick={() => setDialog(null)}
                >
                  Hủy
                </button>
                <button
                  className="cal-btn primary text-xs"
                  disabled={mutation.isPending || !comment.trim()}
                  onClick={() => void commit()}
                >
                  {mutation.isPending ? "Đang lưu..." : "Xác nhận quyết định"}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}

export function HrLeaveBalancesPage() {
  const [query, setQuery] = useState("");
  const balances = useLeaveBalances();
  const employees = useScopedEmployees();
  const names = employeeNames(employees.data?.items ?? []);

  const items = (balances.data?.items ?? []).filter((item) =>
    `${names.get(item.employeeId) ?? item.employeeId} ${item.leaveType}`
      .toLowerCase()
      .includes(query.toLowerCase()),
  );

  return (
    <main className="leave-page">
      <LeaveHeader
        title="Quản Trị Số Dư Phép"
        description="Theo dõi số ngày phép khả dụng theo từng loại phép của nhân viên theo dữ liệu trực tiếp từ database."
        onRefresh={() => {
          void balances.refetch();
          void employees.refetch();
        }}
      />

      <section className="leave-card">
        {/* Search Toolbar */}
        <div className="leave-toolbar">
          <div className="leave-search-input">
            <Search className="leave-search-icon w-4 h-4" />
            <input
              aria-label="Tìm nhân viên"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Tìm theo tên nhân viên hoặc loại phép..."
            />
          </div>

          <div className="text-xs font-semibold text-slate-500">
            Tổng cộng: <strong>{items.length}</strong> bản ghi số dư
          </div>
        </div>

        {balances.isLoading ? (
          <LoadingState />
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="att-table-container">
            <table className="att-table">
              <thead>
                <tr>
                  <th>Nhân viên</th>
                  <th>Loại phép</th>
                  <th>Số ngày khả dụng</th>
                  <th>Phiên bản (Token)</th>
                </tr>
              </thead>
              <tbody>
                {items.map((item) => (
                  <tr key={item.id}>
                    <td>
                      <strong className="text-slate-900 font-bold text-xs">
                        {names.get(item.employeeId) ?? item.employeeId}
                      </strong>
                    </td>
                    <td>
                      <span className="text-xs font-semibold text-slate-700">
                        {labelLeaveType(item.leaveType)}
                      </span>
                    </td>
                    <td>
                      <span className="inline-flex items-center px-2.5 py-1 rounded-lg bg-emerald-50 text-emerald-800 border border-emerald-200 text-xs font-extrabold font-mono">
                        {item.availableQuantity} ngày
                      </span>
                    </td>
                    <td>
                      <span className="text-xs font-mono text-slate-500 font-medium">
                        v{item.version}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </main>
  );
}

export function HrLeaveCalendarPage() {
  const requests = useScopedLeaveRequests();
  const employees = useScopedEmployees();
  const names = employeeNames(employees.data?.items ?? []);
  const approved = (requests.data?.items ?? []).filter(
    (item) => item.status === "Approved",
  );

  return (
    <main className="leave-page">
      <LeaveHeader
        title="Lịch Nghỉ Phép Doanh Nghiệp"
        description="Tổng hợp các lịch nghỉ phép đã được phê duyệt chính thức toàn công ty trong phạm vi quyền HR."
        onRefresh={() => {
          void requests.refetch();
          void employees.refetch();
        }}
      />

      <section className="leave-card">
        <div className="leave-card-head">
          <div className="leave-card-title">
            <h2>Danh sách nghỉ phép đã duyệt ({approved.length})</h2>
            <p>Dữ liệu lịch nghỉ thực tế từ các workflow đã hoàn tất.</p>
          </div>
        </div>

        {approved.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="att-table-container">
            <table className="att-table">
              <thead>
                <tr>
                  <th>Nhân viên</th>
                  <th>Loại phép</th>
                  <th>Từ ngày</th>
                  <th>Đến ngày</th>
                  <th>Số ngày nghỉ</th>
                </tr>
              </thead>
              <tbody>
                {approved.map((item) => (
                  <tr key={item.id}>
                    <td>
                      <strong className="text-slate-900 font-bold text-xs">
                        {names.get(item.employeeId) ?? item.employeeId}
                      </strong>
                    </td>
                    <td>
                      <span className="text-xs font-semibold text-slate-700">
                        {labelLeaveType(item.leaveType)}
                      </span>
                    </td>
                    <td>
                      <span className="font-mono text-xs text-slate-800 font-bold">
                        {item.startDate}
                      </span>
                    </td>
                    <td>
                      <span className="font-mono text-xs text-slate-800 font-bold">
                        {item.endDate}
                      </span>
                    </td>
                    <td>
                      <span className="inline-flex items-center px-2 py-0.5 rounded-md bg-blue-50 text-blue-800 border border-blue-200 text-xs font-extrabold">
                        {item.quantity} ngày
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </main>
  );
}
