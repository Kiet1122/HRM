import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { toast } from "sonner";
import {
  AlertTriangle,
  ArrowLeft,
  ArrowDownToLine,
  ArrowUpFromLine,
  Check,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Database,
  Download,
  FileSpreadsheet,
  FilterX,
  GitBranch,
  Play,
  RefreshCw,
  Search,
  ShieldCheck,
  Upload,
  UsersRound,
  X,
} from "lucide-react";
import { StatusBadge } from "@/shared/components/ui/StatusBadge";
import {
  hrmApi,
  type ApprovalTask,
  type WorkflowDefinition,
  type WorkflowInstance,
  type HrActivityEntry,
} from "@/core/api/hrm-api";
import { NotificationInbox } from "@/shared/components/notifications/NotificationInbox";
import { ReportCenter } from "@/shared/components/reporting/ReportCenter";
import { AiAnalyticsCenter } from "@/shared/components/analytics/AiAnalyticsCenter";

function Heading({
  area,
  title,
  description,
}: {
  area: string;
  title: string;
  description: string;
}) {
  return (
    <header className="page-header">
      <div>
        <span className="eyebrow">{area}</span>
        <h1>{title}</h1>
        <p>{description}</p>
      </div>
    </header>
  );
}

export function HrWorkflowsPage() {
  const [items, setItems] = useState<WorkflowDefinition[]>([]);
  const [selected, setSelected] = useState<WorkflowDefinition | null>(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [createOpen, setCreateOpen] = useState(false);
  const [source, setSource] = useState("Leave");
  const [requester, setRequester] = useState("");
  const [searchQuery, setSearchQuery] = useState("");
  const [simulation, setSimulation] = useState<{
    steps: Array<{
      stepCode: string;
      actorResolverType: string;
      slaMinutes: number;
    }>;
    warnings: string[];
  } | null>(null);

  const load = async () => {
    setLoading(true);
    try {
      const result = await hrmApi.workflows();
      setItems(result.items);
      if (selected) {
        setSelected(result.items.find((x) => x.id === selected.id) ?? null);
      } else if (result.items.length > 0) {
        setSelected(result.items[0]);
      }
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không tải được workflow");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const template =
    source === "Leave"
      ? "LEAVE_MANAGER_HR"
      : source === "AttendanceAdjustment"
        ? "ATTENDANCE_MANAGER_HR"
        : "OVERTIME_HR";

  const create = async () => {
    try {
      setBusy(true);
      await hrmApi.createWorkflow({
        code: `WF-${source.toUpperCase()}-${Date.now().toString().slice(-4)}`,
        name: `Quy trình ${source === "Leave" ? "Nghỉ phép" : source === "AttendanceAdjustment" ? "Điều chỉnh công" : "Tăng ca"}`,
        sourceType: source,
        description: "Template cố định toàn công ty",
        routeTemplateCode: template,
        effectiveFrom: new Date().toISOString().slice(0, 10),
        effectiveTo: null,
        managerSlaMinutes: source === "Overtime" ? 0 : 480,
        hrSlaMinutes: 480,
        reminderBeforeMinutes: 60,
        allowRequestInformation: true,
        changeReason: "Tạo cấu hình workflow nghiệp vụ",
      });
      toast.success("Đã tạo Workflow Draft thành công.");
      setCreateOpen(false);
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không tạo được workflow");
    } finally {
      setBusy(false);
    }
  };

  const action = async (
    kind: "validate" | "approve" | "activate" | "inactivate",
  ) => {
    if (!selected) return;
    const v = selected.versions[0];
    try {
      setBusy(true);
      if (kind === "validate") await hrmApi.validateWorkflow(v.id, v.version);
      if (kind === "approve")
        await hrmApi.approveWorkflow(
          v.id,
          v.version,
          "Phê duyệt cấu hình workflow.",
        );
      if (kind === "activate")
        await hrmApi.activateWorkflow(
          v.id,
          v.version,
          "Kích hoạt workflow đã duyệt.",
        );
      if (kind === "inactivate")
        await hrmApi.inactivateWorkflow(
          v.id,
          v.version,
          "Ngừng workflow theo yêu cầu HR.",
        );
      toast.success("Đã cập nhật trạng thái workflow thành công.");
      await load();
    } catch (e) {
      toast.error(
        e instanceof Error ? e.message : "Không cập nhật được workflow",
      );
    } finally {
      setBusy(false);
    }
  };

  const simulate = async () => {
    if (!selected || !requester.trim()) return;
    try {
      setSimulation(
        await hrmApi.simulateWorkflow(
          selected.versions[0].id,
          requester.trim(),
          new Date().toISOString().slice(0, 10),
        ),
      );
      toast.success("Đã mô phỏng tuyến phê duyệt.");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không mô phỏng được tuyến");
    }
  };

  const filteredItems = items.filter(
    (item) =>
      item.code.toLowerCase().includes(searchQuery.toLowerCase()) ||
      item.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
      item.sourceType.toLowerCase().includes(searchQuery.toLowerCase()),
  );

  const activeCount = items.filter(
    (x) => x.versions[0]?.status === "Active",
  ).length;
  const draftCount = items.filter(
    (x) =>
      x.versions[0]?.status === "Draft" ||
      x.versions[0]?.status === "Validated",
  ).length;

  return (
    <main className="leave-page">
      {/* Executive Hero Banner */}
      <section className="leave-hero-banner">
        <div className="leave-hero-title-group">
          <div className="leave-hero-badge">
            <GitBranch className="w-3.5 h-3.5" />
            QUY TRÌNH PHÊ DUYỆT DOANH NGHIỆP · WORKFLOW CONTROL
          </div>
          <h1>Thư Viện Quy Trình &amp; Tuyến Phê Duyệt</h1>
          <p>
            Cấu hình vòng đời phê duyệt đa cấp cho Nghỉ phép, Tăng ca và Chấm công; kiểm soát SLA xử lý, nhắc việc tự động và mô phỏng định tuyến nhân viên.
          </p>
        </div>

        <div className="flex items-center gap-2.5 flex-wrap">
          <button
            className="cal-btn secondary text-xs"
            onClick={() => void load()}
            disabled={loading || busy}
          >
            <RefreshCw
              className={`w-4 h-4 text-slate-600 ${loading ? "animate-spin" : ""}`}
            />
            Làm mới
          </button>
          <button
            className="cal-btn primary-glass text-xs"
            onClick={() => setCreateOpen(true)}
          >
            <GitBranch className="w-4 h-4" /> Tạo quy trình mới
          </button>
        </div>
      </section>

      {/* KPI Metric Ribbons */}
      <section className="leave-metrics-grid">
        <article className="leave-metric-card">
          <div
            className="leave-metric-icon"
            style={{ background: "#eff6ff", color: "#2563eb" }}
          >
            <GitBranch className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{items.length}</span>
          <span className="leave-metric-label">Tổng số quy trình</span>
          <span className="leave-metric-sub">Đã định nghĩa trong hệ thống</span>
        </article>

        <article className="leave-metric-card">
          <div
            className="leave-metric-icon"
            style={{ background: "#f0fdf4", color: "#16a34a" }}
          >
            <Check className="w-5 h-5" />
          </div>
          <span className="leave-metric-value" style={{ color: "#16a34a" }}>
            {activeCount}
          </span>
          <span className="leave-metric-label">Đang kích hoạt (Active)</span>
          <span className="leave-metric-sub">Đang áp dụng thực tế</span>
        </article>

        <article className="leave-metric-card">
          <div
            className="leave-metric-icon"
            style={{ background: "#fffbeb", color: "#d97706" }}
          >
            <AlertTriangle className="w-5 h-5" />
          </div>
          <span className="leave-metric-value" style={{ color: "#d97706" }}>
            {draftCount}
          </span>
          <span className="leave-metric-label">Bản nháp / Chờ duyệt</span>
          <span className="leave-metric-sub">Draft &amp; Validated</span>
        </article>
      </section>

      {/* Main 2-Column Split Workspace */}
      <div className="grid gap-6 lg:grid-cols-[360px_minmax(0,1fr)] items-start">
        {/* Left Column: Workflow Definitions List */}
        <section className="leave-card">
          <div className="leave-card-head">
            <div className="leave-card-title">
              <h2>Danh mục quy trình ({filteredItems.length})</h2>
              <p>Chọn quy trình để xem các bước và lifecycle.</p>
            </div>
          </div>

          <div className="leave-search-input w-full">
            <input
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="Tìm theo mã, tên quy trình..."
            />
          </div>

          {loading ? (
            <p className="text-center text-xs text-slate-500 py-6">
              Đang tải danh sách...
            </p>
          ) : filteredItems.length === 0 ? (
            <p className="text-center text-xs text-slate-500 py-6">
              Không tìm thấy quy trình nào.
            </p>
          ) : (
            <div className="space-y-2.5 max-h-[640px] overflow-y-auto pr-1">
              {filteredItems.map((item) => {
                const isSelected = selected?.id === item.id;
                const status = item.versions[0]?.status ?? "Draft";
                return (
                  <button
                    key={item.id}
                    className={`leave-priority-item ${isSelected ? "border-indigo-600 bg-indigo-50/50 shadow-sm" : ""}`}
                    onClick={() => {
                      setSelected(item);
                      setSimulation(null);
                    }}
                  >
                    <div className="text-left min-w-0 flex-1">
                      <div className="flex items-center gap-1.5 flex-wrap mb-0.5">
                        <span className="font-mono text-[11px] font-extrabold text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded border border-indigo-200">
                          {item.code}
                        </span>
                        <span className="text-[11px] text-slate-500 font-medium">
                          {item.sourceType}
                        </span>
                      </div>
                      <strong className="text-xs text-slate-900 font-bold block truncate">
                        {item.name}
                      </strong>
                      <span className="text-[11px] text-slate-400 block mt-0.5">
                        {item.versions.length} phiên bản cấu hình
                      </span>
                    </div>

                    <div className="flex items-center gap-2 flex-shrink-0">
                      <StatusBadge status={status} />
                      <ChevronRight className="w-4 h-4 text-slate-400" />
                    </div>
                  </button>
                );
              })}
            </div>
          )}
        </section>

        {/* Right Column: Workflow Inspector & Simulation */}
        <section className="leave-card">
          {!selected ? (
            <div className="text-center py-16 space-y-2">
              <GitBranch className="w-10 h-10 text-slate-300 mx-auto" />
              <h3 className="text-sm font-bold text-slate-700">
                Chọn một quy trình
              </h3>
              <p className="text-xs text-slate-400">
                Xem chi tiết các bước định tuyến, trạng thái và mô phỏng.
              </p>
            </div>
          ) : (
            <div className="space-y-6">
              {/* Header Info & Lifecycle Actions */}
              <div className="leave-card-head">
                <div>
                  <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
                    MÃ: {selected.code} · LOẠI: {selected.sourceType}
                  </span>
                  <h2 className="text-lg font-extrabold text-slate-900 mt-0.5">
                    {selected.name}
                  </h2>
                  <p className="text-xs text-slate-500">
                    {selected.description} · Token phiên bản: v
                    {selected.versions[0]?.version}
                  </p>
                </div>
                <StatusBadge
                  status={selected.versions[0]?.status ?? "Draft"}
                />
              </div>

              {/* Lifecycle Actions Bar */}
              <div className="p-3.5 rounded-2xl bg-slate-50 border border-slate-200 flex items-center justify-between gap-3 flex-wrap">
                <span className="text-xs font-bold text-slate-700">
                  Thao tác vòng đời quy trình:
                </span>
                <div className="flex items-center gap-2 flex-wrap">
                  <button
                    className="cal-btn secondary text-xs h-8 px-3"
                    disabled={
                      busy || selected.versions[0]?.status !== "Draft"
                    }
                    onClick={() => void action("validate")}
                  >
                    Kiểm tra (Validate)
                  </button>
                  <button
                    className="cal-btn secondary text-xs h-8 px-3"
                    disabled={
                      busy || selected.versions[0]?.status !== "Validated"
                    }
                    onClick={() => void action("approve")}
                  >
                    Duyệt cấu hình
                  </button>
                  <button
                    className="cal-btn primary text-xs h-8 px-3"
                    disabled={
                      busy || selected.versions[0]?.status !== "Approved"
                    }
                    onClick={() => void action("activate")}
                  >
                    <Check className="w-3.5 h-3.5" /> Kích hoạt
                  </button>
                  <button
                    className="cal-btn secondary text-xs h-8 px-3"
                    style={{ color: "#e11d48", borderColor: "#fecdd3" }}
                    disabled={
                      busy || selected.versions[0]?.status !== "Active"
                    }
                    onClick={() => void action("inactivate")}
                  >
                    Ngừng kích hoạt
                  </button>
                </div>
              </div>

              {/* Step Routing Cards */}
              <div className="space-y-3">
                <h3 className="text-xs font-extrabold text-slate-900 uppercase tracking-wider">
                  Trình tự các bước duyệt (Steps Route)
                </h3>
                <div className="space-y-2.5">
                  {selected.versions[0]?.steps.map((step, idx) => (
                    <div
                      key={step.id}
                      className="p-3.5 rounded-xl border border-slate-200 bg-white flex items-center justify-between gap-3"
                    >
                      <div className="flex items-center gap-3">
                        <div className="w-7 h-7 rounded-lg bg-blue-50 text-blue-700 font-extrabold text-xs flex items-center justify-center border border-blue-200">
                          {idx + 1}
                        </div>
                        <div>
                          <strong className="text-xs font-bold text-slate-900 block">
                            {step.stepCode}
                          </strong>
                          <span className="text-[11px] text-slate-500">
                            Người xử lý: <strong>{step.actorResolverType}</strong>
                          </span>
                        </div>
                      </div>

                      <div className="text-right">
                        <span className="inline-flex items-center px-2 py-0.5 rounded-md bg-purple-50 text-purple-800 border border-purple-200 text-xs font-extrabold font-mono">
                          SLA {step.slaMinutes} phút ({Math.round(step.slaMinutes / 60)}h)
                        </span>
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Route Simulation Sandbox */}
              <div className="p-4 rounded-2xl bg-slate-50 border border-slate-200 space-y-3.5">
                <div className="flex items-center justify-between gap-2">
                  <h3 className="text-xs font-extrabold text-slate-900 uppercase tracking-wider flex items-center gap-1.5">
                    <Play className="w-3.5 h-3.5 text-indigo-700" />
                    Mô phỏng định tuyến người duyệt
                  </h3>
                </div>

                <div className="flex items-center gap-2 flex-wrap">
                  <input
                    className="flex-1 min-w-[240px] h-10 px-3.5 border border-slate-300 rounded-xl bg-white font-medium text-slate-900 text-xs outline-none focus:border-indigo-600 transition"
                    value={requester}
                    onChange={(e) => setRequester(e.target.value)}
                    placeholder="Nhập Employee ID / UUID nhân viên..."
                  />
                  <button
                    className="cal-btn primary text-xs h-10 px-4"
                    disabled={!requester.trim()}
                    onClick={() => void simulate()}
                  >
                    <Play className="w-3.5 h-3.5" /> Mô phỏng
                  </button>
                </div>

                {simulation && (
                  <div className="p-3.5 rounded-xl border border-indigo-200 bg-white space-y-2 text-xs">
                    <div className="flex items-center justify-between">
                      <strong className="text-slate-900 font-bold">
                        Kết quả mô phỏng:
                      </strong>
                      <span
                        className={`text-[11px] font-bold px-2 py-0.5 rounded ${
                          simulation.warnings.length === 0
                            ? "bg-emerald-50 text-emerald-800 border border-emerald-200"
                            : "bg-amber-50 text-amber-800 border border-amber-200"
                        }`}
                      >
                        {simulation.warnings.length === 0
                          ? "✓ Tuyến hợp lệ"
                          : `⚠ ${simulation.warnings.length} cảnh báo`}
                      </span>
                    </div>

                    {simulation.warnings.map((w, i) => (
                      <p key={i} className="text-amber-800 text-[11px]">
                        • {w}
                      </p>
                    ))}

                    <div className="space-y-1 pt-1 border-t border-slate-100">
                      {simulation.steps.map((s, idx) => (
                        <div
                          key={idx}
                          className="flex items-center justify-between text-[11px] text-slate-700 py-1"
                        >
                          <span>
                            Bước {idx + 1}: <strong>{s.stepCode}</strong> (
                            {s.actorResolverType})
                          </span>
                          <span className="font-mono text-slate-500">
                            SLA: {s.slaMinutes}p
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            </div>
          )}
        </section>
      </div>

      {/* Modal: Create Workflow */}
      {createOpen && (
        <div
          className="cal-modal-backdrop"
          role="presentation"
          onClick={() => setCreateOpen(false)}
        >
          <div
            className="cal-modal-card"
            role="dialog"
            aria-modal="true"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="cal-modal-header">
              <h3>Tạo Workflow Draft</h3>
              <button
                className="w-8 h-8 rounded-full hover:bg-slate-100 flex items-center justify-center text-slate-500 transition"
                aria-label="Đóng"
                onClick={() => setCreateOpen(false)}
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-4">
              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Loại nghiệp vụ <span className="text-rose-500">*</span>
                </label>
                <select
                  className="w-full h-10 px-3 border border-slate-300 rounded-xl bg-slate-50 font-bold text-slate-900 text-xs outline-none focus:bg-white focus:border-indigo-600 transition"
                  value={source}
                  onChange={(e) => setSource(e.target.value)}
                >
                  <option value="Leave">Nghỉ phép (Leave)</option>
                  <option value="AttendanceAdjustment">
                    Điều chỉnh chấm công (Attendance Adjustment)
                  </option>
                  <option value="Overtime">Tăng ca (Overtime)</option>
                </select>
              </div>

              <div className="p-3 rounded-xl bg-blue-50 border border-blue-200 text-xs text-blue-900 space-y-1">
                <span className="font-bold block">Template định tuyến mặc định:</span>
                <code className="font-mono font-bold text-indigo-700 bg-white px-2 py-0.5 rounded border border-blue-200 block">
                  {template}
                </code>
              </div>

              <div className="flex items-center justify-end gap-2 pt-3 border-t border-slate-100">
                <button
                  className="cal-btn secondary text-xs"
                  onClick={() => setCreateOpen(false)}
                >
                  Hủy
                </button>
                <button
                  className="cal-btn primary text-xs"
                  disabled={busy}
                  onClick={() => void create()}
                >
                  {busy ? "Đang tạo..." : "Tạo bản nháp"}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}

const workflowSourceLabel: Record<string, string> = {
  Leave: "Nghỉ phép",
  AttendanceAdjustment: "Điều chỉnh chấm công",
  Overtime: "Tăng ca",
};

const workflowRuntimeLabel: Record<string, string> = {
  Running: "Đang chạy",
  Completed: "Hoàn tất",
  Blocked: "Đang bị chặn",
  Cancelled: "Đã hủy",
};

const workflowDate = (value: string | null) =>
  value ? new Date(value).toLocaleString("vi-VN") : "—";

export function HrWorkflowInstancesPage() {
  const navigate = useNavigate();
  const [items, setItems] = useState<WorkflowInstance[]>([]);
  const [selected, setSelected] = useState<{
    instance: WorkflowInstance;
    tasks: ApprovalTask[];
    transitions: Array<Record<string, unknown>>;
    blockers: Array<Record<string, unknown>>;
  } | null>(null);
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState("all");
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState("");

  const load = async () => {
    setLoading(true);
    try {
      setError("");
      setItems((await hrmApi.workflowInstances()).items);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Không tải được instance workflow.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const openDetail = async (item: WorkflowInstance) => {
    setSelected(null);
    setDetailLoading(true);
    try {
      setSelected(await hrmApi.workflowInstance(item.id));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Không tải được chi tiết instance.");
    } finally {
      setDetailLoading(false);
    }
  };

  const rows = items.filter((item) => {
    const text = `${workflowSourceLabel[item.sourceType] ?? ""} ${item.sourceType} ${item.sourceId} ${item.currentStepCode} ${item.workflowVersionId}`.toLowerCase();
    return (status === "all" || item.runtimeStatus === status) && text.includes(query.toLowerCase());
  });
  const running = items.filter((item) => item.runtimeStatus === "Running").length;
  const completed = items.filter((item) => item.runtimeStatus === "Completed").length;
  const blocked = items.filter((item) => item.runtimeStatus === "Blocked").length;

  return (
    <main className="page">
      <Heading
        area="WORKFLOW RUNTIME"
        title="Theo dõi instance quy trình"
        description="Kiểm tra các luồng đang chạy, bước hiện tại và lịch sử chuyển bước từ dữ liệu thật."
      />
      <div className="workflow-actions">
        <button className="btn secondary" onClick={() => navigate("/manage/hr/workflows")}>
          <ArrowLeft />
          Thư viện quy trình
        </button>
        <button className="btn secondary" onClick={() => void load()} disabled={loading}>
          <RefreshCw className={loading ? "spin" : undefined} />
          Làm mới
        </button>
      </div>

      <section className="metric-grid compact-metrics workflow-instance-metrics">
        <article className="metric-card"><div><span>Tổng instance</span><GitBranch /></div><strong>{items.length}</strong><small>Đọc từ database</small></article>
        <article className="metric-card"><div><span>Đang chạy</span><Play /></div><strong>{running}</strong><small>Đang chờ xử lý</small></article>
        <article className="metric-card"><div><span>Hoàn tất</span><Check /></div><strong>{completed}</strong><small>Đã kết thúc</small></article>
        <article className="metric-card"><div><span>Bị chặn</span><AlertTriangle /></div><strong>{blocked}</strong><small>Cần HR đối soát</small></article>
      </section>

      {error && <div className="inline-alert danger"><AlertTriangle /><div><strong>Không tải được dữ liệu</strong><p>{error}</p><button className="btn secondary" onClick={() => void load()}>Thử lại</button></div></div>}

      <section className="card data-card workflow-instance-list">
        <div className="card-head">
          <div><span className="eyebrow">WORKFLOW INSTANCES</span><h2>Danh sách luồng đang theo dõi</h2><p>Mỗi instance giữ nguyên version workflow tại thời điểm yêu cầu được khởi tạo.</p></div>
          <span className="table-caption">{rows.length}/{items.length} instance</span>
        </div>
        <div className="toolbar workflow-instance-toolbar">
          <label className="search-input"><Search /><input value={query} onChange={(e) => setQuery(e.target.value)} placeholder="Tìm theo nguồn, mã yêu cầu hoặc bước..." /></label>
          <label className="filter"><span>Trạng thái</span><select value={status} onChange={(e) => setStatus(e.target.value)}><option value="all">Tất cả</option><option value="Running">Đang chạy</option><option value="Completed">Hoàn tất</option><option value="Blocked">Bị chặn</option><option value="Cancelled">Đã hủy</option></select></label>
        </div>
        {loading ? <div className="payroll-table-empty"><RefreshCw className="spin" /><span>Đang tải instance...</span></div> : rows.length === 0 ? <div className="payroll-table-empty"><GitBranch /><strong>Chưa có instance phù hợp</strong><span>Instance sẽ xuất hiện khi module nguồn khởi tạo yêu cầu và workflow được resolve thành công.</span></div> : <div className="table-wrap"><table><thead><tr><th>Nguồn nghiệp vụ</th><th>Workflow version</th><th>Bước hiện tại</th><th>Trạng thái</th><th>Bắt đầu</th><th>Đồng bộ nguồn</th><th>Thao tác</th></tr></thead><tbody>{rows.map((item) => <tr key={item.id}><td><strong>{workflowSourceLabel[item.sourceType] ?? item.sourceType}</strong><small>{item.sourceId}</small></td><td><code>{item.workflowVersionId.slice(0, 8)}…</code><small>v{item.sourceVersionAtStart} · instance v{item.version}</small></td><td><strong>{item.currentStepCode || "—"}</strong><small>Source v{item.sourceVersionLastSync}</small></td><td><StatusBadge status={workflowRuntimeLabel[item.runtimeStatus] ?? item.runtimeStatus} /></td><td>{workflowDate(item.startedAtUtc)}</td><td>{item.sourceVersionAtStart === item.sourceVersionLastSync ? "Đồng bộ" : "Lệch phiên bản"}</td><td><button className="btn secondary compact" onClick={() => void openDetail(item)}>Xem chi tiết</button></td></tr>)}</tbody></table></div>}
      </section>

      {detailLoading && <section className="card"><p>Đang tải chi tiết instance...</p></section>}
      {selected && <section className="detail-grid workflow-instance-detail"><article className="card"><div className="card-head"><div><span className="eyebrow">INSTANCE DETAIL</span><h2>{workflowSourceLabel[selected.instance.sourceType] ?? selected.instance.sourceType}</h2><p>{selected.instance.sourceId}</p></div><StatusBadge status={workflowRuntimeLabel[selected.instance.runtimeStatus] ?? selected.instance.runtimeStatus} /></div><div className="request-summary"><div><span>Workflow version</span><strong>{selected.instance.workflowVersionId}</strong></div><div><span>Bước hiện tại</span><strong>{selected.instance.currentStepCode}</strong></div><div><span>Bắt đầu</span><strong>{workflowDate(selected.instance.startedAtUtc)}</strong></div><div><span>Kết thúc</span><strong>{workflowDate(selected.instance.completedAtUtc)}</strong></div></div><h3 className="workflow-instance-section-title">Task liên quan ({selected.tasks.length})</h3>{selected.tasks.length === 0 ? <p>Chưa có task được chiếu.</p> : <div className="workflow-instance-task-list">{selected.tasks.map((task) => <div className="check-row" key={task.id}><Check /><span><strong>{task.stage} · {task.taskStatus}</strong><small>{task.assigneeEmployeeId ?? "Chưa gán người xử lý"} · mở {workflowDate(task.openedAtUtc)}</small></span></div>)}</div>}</article><aside className="card"><h2>Lịch sử chuyển bước</h2>{selected.transitions.length === 0 ? <p>Chưa có transition.</p> : <div className="timeline">{selected.transitions.map((transition, index) => <div key={`${String(transition.id ?? index)}`}><i /><span><strong>{String(transition.action ?? "Chuyển bước")}: {String(transition.fromStep ?? "—")} → {String(transition.toStep ?? "—")}</strong><small>{workflowDate(typeof transition.occurredAtUtc === "string" ? transition.occurredAtUtc : null)}</small></span></div>)}</div>}{selected.blockers.length > 0 && <div className="inline-alert danger"><AlertTriangle /><div><strong>{selected.blockers.length} blocker</strong><p>Instance cần được đối soát theo trạng thái của module nguồn.</p></div></div>}</aside></section>}
    </main>
  );
}

export function HrApprovalInboxPage() {
  const navigate = useNavigate();
  const [items, setItems] = useState<ApprovalTask[]>([]);
  const [query, setQuery] = useState("");
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      setItems((await hrmApi.approvalInbox()).items);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không tải được inbox");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const reconcile = async () => {
    try {
      setBusy(true);
      const r = await hrmApi.reconcileApprovalTasks();
      toast.success(
        `Đã đồng bộ: ${r.created} mới, ${r.updated} cập nhật, ${r.closed} đóng.`,
      );
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không đồng bộ được task");
    } finally {
      setBusy(false);
    }
  };

  const rows = items.filter((x) =>
    `${x.sourceType} ${x.sourceId} ${x.stage}`
      .toLowerCase()
      .includes(query.toLowerCase()),
  );

  const open = async (id: string) => {
    try {
      const detail = await hrmApi.approvalTask(id);
      navigate(detail.sourceLink);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Không mở được nguồn");
    }
  };

  const pendingCount = items.filter((x) => x.taskStatus === "Pending" || x.taskStatus === "Open").length;
  const overdueCount = items.filter((x) => x.isOverdue).length;
  const closedCount = items.filter((x) => x.taskStatus === "Completed" || x.taskStatus === "Closed").length;

  return (
    <main className="leave-page">
      {/* Executive Hero Banner */}
      <section className="leave-hero-banner">
        <div className="leave-hero-title-group">
          <div className="leave-hero-badge">
            QUẢN LÝ QUY TRÌNH · APPROVAL TASK INBOX
          </div>
          <h1>Hàng Đợi Phê Duyệt Tổng Hợp</h1>
          <p>
            Tổng hợp toàn bộ task cần xử lý từ các module Nghỉ phép, Tăng ca và Chấm công; trạng thái và thẩm quyền quyết định chính thức được lưu trữ an toàn tại module nguồn.
          </p>
        </div>

        <div className="flex items-center gap-2.5 flex-wrap">
          <button
            className="cal-btn secondary text-xs"
            onClick={() => void load()}
            disabled={loading || busy}
          >
            {loading ? "Đang tải..." : "Làm mới"}
          </button>
          <button
            className="cal-btn primary text-xs"
            disabled={busy || loading}
            onClick={() => void reconcile()}
          >
            {busy ? "Đang đồng bộ..." : "Đồng bộ task"}
          </button>
        </div>
      </section>

      {/* KPI Stat Ribbon */}
      <section className="leave-metrics-grid">
        <article className="leave-metric-card">
          <span className="leave-metric-value">{items.length}</span>
          <span className="leave-metric-label">Tổng số task trong hộp thư</span>
          <span className="leave-metric-sub">Tất cả nguồn nghiệp vụ</span>
        </article>

        <article className="leave-metric-card">
          <span className="leave-metric-value" style={{ color: "#2563eb" }}>
            {pendingCount || items.length}
          </span>
          <span className="leave-metric-label">Task đang chờ xử lý</span>
          <span className="leave-metric-sub">Cần HR hoặc Manager duyệt</span>
        </article>

        <article className="leave-metric-card">
          <span className="leave-metric-value" style={{ color: overdueCount > 0 ? "#e11d48" : "#16a34a" }}>
            {overdueCount}
          </span>
          <span className="leave-metric-label">Task quá hạn SLA</span>
          <span className="leave-metric-sub">{overdueCount > 0 ? "Cần ưu tiên xử lý ngay" : "Tiến độ đúng cam kết"}</span>
        </article>

        <article className="leave-metric-card">
          <span className="leave-metric-value" style={{ color: "#16a34a" }}>
            {closedCount}
          </span>
          <span className="leave-metric-label">Đã hoàn thành / Đóng</span>
          <span className="leave-metric-sub">Đã lưu trữ audit log</span>
        </article>
      </section>

      {/* Task List Table Card */}
      <section className="leave-card">
        {/* Search Toolbar */}
        <div className="leave-toolbar">
          <div className="leave-search-input">
            <input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Tìm theo loại nghiệp vụ, mã nguồn hoặc bước xử lý..."
            />
          </div>

          <div className="text-xs font-semibold text-slate-500">
            Hiển thị <strong>{rows.length}</strong> / {items.length} task
          </div>
        </div>

        {loading ? (
          <p className="text-center text-xs text-slate-500 py-6 font-medium">Đang tải danh sách hàng đợi...</p>
        ) : rows.length === 0 ? (
          <div className="text-center py-10 space-y-1">
            <h3 className="text-sm font-bold text-slate-800">Không có task phê duyệt nào phù hợp</h3>
            <p className="text-xs text-slate-500">Hộp thư phê duyệt hiện đang trống hoặc không khớp từ khóa tìm kiếm.</p>
          </div>
        ) : (
          <div className="att-table-container">
            <table className="att-table">
              <thead>
                <tr>
                  <th>Nguồn nghiệp vụ</th>
                  <th>Bước xử lý</th>
                  <th>Trạng thái task</th>
                  <th>Hạn xử lý (SLA)</th>
                  <th className="text-center align-middle">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((x) => (
                  <tr key={x.id}>
                    <td>
                      <div>
                        <strong className="text-slate-900 font-bold text-xs block">
                          {x.sourceType === "Leave"
                            ? "Nghỉ phép (Leave)"
                            : x.sourceType === "Overtime"
                            ? "Tăng ca (Overtime)"
                            : x.sourceType === "AttendanceAdjustment"
                            ? "Điều chỉnh công"
                            : x.sourceType}
                        </strong>
                        <span className="font-mono text-[11px] text-indigo-700 font-semibold">
                          {x.sourceId}
                        </span>
                      </div>
                    </td>
                    <td>
                      <span className="inline-flex items-center px-2 py-0.5 rounded-md bg-slate-100 text-slate-800 font-bold text-xs">
                        {x.stage}
                      </span>
                    </td>
                    <td>
                      <StatusBadge status={x.taskStatus} />
                    </td>
                    <td>
                      <div className="text-xs">
                        <span className="font-mono font-medium text-slate-800 block">
                          {new Date(x.dueAtUtc).toLocaleString("vi-VN")}
                        </span>
                        {x.isOverdue && (
                          <span className="inline-flex items-center px-1.5 py-0.2 rounded text-[10px] font-extrabold bg-rose-50 text-rose-700 border border-rose-200 mt-0.5">
                            Quá hạn SLA
                          </span>
                        )}
                      </div>
                    </td>
                    <td className="text-left">
                      <button
                        className="cal-btn secondary text-xs h-8 px-3"
                        onClick={() => void open(x.id)}
                      >
                        Mở nguồn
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

export function HrImportExportPage() {
  const fileInput = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [busy, setBusy] = useState<"import" | "template" | "export" | null>(
    null,
  );
  const [result, setResult] = useState<Awaited<
    ReturnType<typeof hrmApi.importEmployees>
  > | null>(null);

  const saveBlob = (blob: Blob, fileName: string) => {
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.click();
    URL.revokeObjectURL(url);
  };

  const downloadTemplate = async () => {
    setBusy("template");
    try {
      saveBlob(
        await hrmApi.employeeImportTemplate(),
        "HRM_Employee_Import_Template.xlsx",
      );
      toast.success("Đã tải template nhập nhân viên.");
    } catch (error) {
      toast.error(
        error instanceof Error ? error.message : "Không thể tải template.",
      );
    } finally {
      setBusy(null);
    }
  };

  const exportEmployees = async () => {
    setBusy("export");
    try {
      saveBlob(
        await hrmApi.exportEmployees(),
        `HRM_Employees_${new Date().toISOString().slice(0, 10)}.xlsx`,
      );
      toast.success("Đã xuất danh sách nhân viên theo phạm vi HR.");
    } catch (error) {
      toast.error(
        error instanceof Error ? error.message : "Không thể xuất danh sách.",
      );
    } finally {
      setBusy(null);
    }
  };

  const importEmployees = async () => {
    if (!file) return;
    setBusy("import");
    setResult(null);
    try {
      const response = await hrmApi.importEmployees(file);
      setResult(response);
      if (response.committed)
        toast.success(`Đã tạo ${response.validRows} hồ sơ nhân viên mới.`);
      else
        toast.error(`File có ${response.issues.length} lỗi; chưa ghi dữ liệu.`);
    } catch (error) {
      toast.error(
        error instanceof Error
          ? error.message
          : "Không thể import danh sách nhân viên.",
      );
    } finally {
      setBusy(null);
    }
  };

  return (
    <main className="page data-center-page">
      <header className="data-center-hero">
        <div className="data-center-hero-copy">
          <span className="data-center-eyebrow"><Database /> KHÔNG GIAN DỮ LIỆU HR</span>
          <h1>Trung tâm dữ liệu</h1>
          <p>Một nơi để nhập và xuất dữ liệu HR theo mẫu chuẩn, có kiểm tra quyền và lưu dấu thao tác.</p>
          <div className="data-center-hero-meta">
            <span><CheckCircle2 /> Dữ liệu thật từ hệ thống</span>
            <span><ShieldCheck /> Thao tác có kiểm soát</span>
          </div>
        </div>
        <div className="data-center-hero-art" aria-hidden="true">
          <div className="data-center-art-orbit orbit-one" />
          <div className="data-center-art-orbit orbit-two" />
          <div className="data-center-art-icon"><Database /></div>
          <span className="data-center-art-chip chip-top"><ArrowUpFromLine /> Nhập</span>
          <span className="data-center-art-chip chip-bottom"><ArrowDownToLine /> Xuất</span>
        </div>
      </header>

      <section className="data-center-section-head">
        <div>
          <span className="data-center-kicker">DANH MỤC DỮ LIỆU</span>
          <h2>Chọn loại dữ liệu cần xử lý</h2>
          <p>Hiện tại Trung tâm hỗ trợ danh sách nhân viên. Các nhóm khác sẽ được bổ sung theo từng nghiệp vụ.</p>
        </div>
        <span className="data-center-count"><strong>01</strong> loại đang khả dụng</span>
      </section>

      <section className="data-center-workspace" aria-label="Nhập xuất dữ liệu nhân viên">
        <aside className="data-center-catalog">
          <div className="data-center-catalog-title"><span className="data-center-catalog-icon"><UsersRound /></span><div><strong>Nhân viên</strong><small>Hồ sơ và thông tin tổ chức</small></div></div>
          <span className="data-center-ready"><i /> Đang khả dụng</span>
          <div className="data-center-catalog-note"><ShieldCheck /><span>Chỉ tài khoản HR có quyền phù hợp mới thao tác được.</span></div>
          <div className="data-center-future"><span className="data-center-future-mark">+</span><div><strong>Mở rộng trong tương lai</strong><small>Các loại dữ liệu khác sẽ xuất hiện tại đây khi được triển khai.</small></div></div>
        </aside>

        <div className="data-center-actions">
          <article className="data-center-action-card import-card">
            <div className="data-center-action-top">
              <span className="data-center-action-icon"><ArrowUpFromLine /></span>
              <span className="data-center-action-label">TẠO NHIỀU HỒ SƠ</span>
            </div>
            <h3>Nhập nhân viên</h3>
            <p>Điền template Excel để tạo nhiều hồ sơ mới cùng lúc. Mã nhân viên được hệ thống tự cấp.</p>
            <div className="data-center-steps"><span><i>1</i>Tải mẫu</span><b /> <span><i>2</i>Điền dữ liệu</span><b /> <span><i>3</i>Kiểm tra &amp; nhập</span></div>
            <button className="btn secondary data-center-template-btn" onClick={() => void downloadTemplate()} disabled={busy !== null}>
              <Download />{busy === "template" ? "Đang tải mẫu..." : "Tải template Excel"}
            </button>
            <label className="data-center-file-drop" htmlFor="employee-import-file">
              <Upload />
              <strong>{file ? file.name : "Chọn file Excel để bắt đầu"}</strong>
              <small>{file ? "Đã chọn · chỉ hỗ trợ .xlsx" : "Kéo thả hoặc bấm để chọn · tối đa 10 MB"}</small>
              <input id="employee-import-file" ref={fileInput} type="file" accept=".xlsx" onChange={(event) => { setFile(event.target.files?.[0] ?? null); setResult(null); }} />
            </label>
            <div className="data-center-atomic-note"><AlertTriangle /><span><strong>Không ghi dở dang</strong>Nếu có lỗi ở bất kỳ dòng nào, toàn bộ file sẽ bị từ chối.</span></div>
            <button className="btn primary data-center-submit" disabled={!file || busy !== null} onClick={() => void importEmployees()}>
              <Upload />{busy === "import" ? "Đang kiểm tra dữ liệu..." : "Kiểm tra & nhập nhân viên"}<ChevronRight />
            </button>
          </article>

          <article className="data-center-action-card export-card">
            <div className="data-center-action-top">
              <span className="data-center-action-icon"><ArrowDownToLine /></span>
              <span className="data-center-action-label">TẢI BẢN SAO EXCEL</span>
            </div>
            <h3>Xuất danh sách</h3>
            <p>Tải danh sách nhân viên thuộc phạm vi HR được phép xem để đối soát hoặc làm báo cáo.</p>
            <div className="data-center-export-preview"><FileSpreadsheet /><div><strong>Danh sách nhân viên</strong><small>Excel (.xlsx) · phạm vi được cấp quyền</small></div><CheckCircle2 /></div>
            <div className="data-center-export-safe"><ShieldCheck /><span>Không bao gồm mật khẩu, token hay dữ liệu đăng ký khuôn mặt.</span></div>
            <button className="btn secondary data-center-submit" disabled={busy !== null} onClick={() => void exportEmployees()}>
              <Download />{busy === "export" ? "Đang tạo file..." : "Xuất danh sách nhân viên"}<ChevronRight />
            </button>
            <small className="data-center-audit-hint">Thao tác xuất được ghi nhận vào lịch sử hệ thống.</small>
          </article>
        </div>
      </section>
      {result && (
        <section className={`card data-center-result ${result.committed ? "is-success" : "is-error"}`} aria-live="polite">
          <div className="data-center-result-title"><span>{result.committed ? <CheckCircle2 /> : <AlertTriangle />}</span><h2>
            {result.committed ? "Import thành công" : "Import chưa được ghi"}
          </h2></div>
          <div className="request-summary">
            <div>
              <span>Tệp</span>
              <strong>{result.fileName}</strong>
            </div>
            <div>
              <span>Tổng dòng</span>
              <strong>{result.totalRows}</strong>
            </div>
            <div>
              <span>Hợp lệ</span>
              <strong>{result.validRows}</strong>
            </div>
            <div>
              <span>Lỗi</span>
              <strong>{result.issues.length}</strong>
            </div>
          </div>
          {result.issues.length > 0 && (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Dòng</th>
                    <th>Cột</th>
                    <th>Lỗi</th>
                  </tr>
                </thead>
                <tbody>
                  {result.issues.map((issue) => (
                    <tr key={`${issue.row}-${issue.field}-${issue.message}`}>
                      <td>{issue.row}</td>
                      <td>{issue.field}</td>
                      <td>{issue.message}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
    </main>
  );
}

export function HrReportsPage() {
  return <ReportCenter />;
}

export function HrAiInsightsPage() {
  return <AiAnalyticsCenter />;
}

export function HrNotificationsPage() {
  return (
    <NotificationInbox
      title="Trung tâm thông báo HR"
      description="Task cần xử lý và cập nhật nghiệp vụ trong phạm vi tài khoản HR hiện hành."
      allowBroadcast
      audienceActor="HR"
    />
  );
}

export function HrActivityPage() {
  const today = new Date();
  const dateText = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
  const defaultTo = dateText(today);
  const firstDay = new Date(today.getFullYear(), today.getMonth(), today.getDate() - 29);
  const defaultFrom = dateText(firstDay);
  const [from, setFrom] = useState(defaultFrom);
  const [to, setTo] = useState(defaultTo);
  const [module, setModule] = useState("");
  const [actor, setActor] = useState("");
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<HrActivityEntry | null>(null);
  const pageSize = 25;
  const activityQuery = useQuery({
    queryKey: ["hrm-api", "hr-activity", from, to, module, actor, search, page],
    queryFn: () => hrmApi.hrActivity({ from, to, module, actor, search, page, pageSize }),
    enabled: Boolean(from && to && from <= to),
  });
  const result = activityQuery.data;
  const items = result?.items ?? [];
  const totalPages = Math.max(1, Math.ceil((result?.totalCount ?? 0) / pageSize));
  const filtersActive = module || actor || search.trim() || from !== defaultFrom || to !== defaultTo;
  const resetFilters = () => {
    setFrom(defaultFrom);
    setTo(defaultTo);
    setModule("");
    setActor("");
    setSearch("");
    setPage(1);
  };
  const moduleLabels: Record<string, string> = {
    employees: "Nhân viên", positions: "Chức vụ", organization: "Tổ chức", attendance: "Chấm công",
    shifts: "Ca / kíp", leave: "Nghỉ phép", overtime: "Tăng ca", policy: "Chính sách",
    calendar: "Lịch doanh nghiệp", formulas: "Công thức", compensation: "Hồ sơ lương",
    payroll: "Tính lương", approvals: "Phê duyệt", workflows: "Quy trình",
    notifications: "Thông báo", reports: "Báo cáo", ai: "AI tham vấn", other: "Khác",
  };
  const actorLabels: Record<string, string> = { Employee: "Nhân viên", Manager: "Quản lý", HR: "Nhân sự", Director: "Giám đốc", Admin: "Quản trị" };
  const formatEvent = (value: string) => value.replace(/([a-z])([A-Z])/g, "$1 $2").replaceAll("_", " ");

  return (
    <main className="page space-y-6">
      <Heading
        area="NHẬT KÝ NGHIỆP VỤ · CHỈ ĐỌC"
        title="Lịch sử hoạt động HR"
        description="Tra cứu những thay đổi nghiệp vụ đã được ghi nhận. Nhật ký chỉ đọc; thông tin chi tiết nhạy cảm không hiển thị tại đây."
      />

      <section className="grid gap-4 sm:grid-cols-3">
        <article className="card p-5"><div className="text-sm text-slate-500">Hoạt động trong kết quả lọc</div><div className="mt-2 text-3xl font-bold text-slate-900">{activityQuery.isLoading ? "—" : (result?.totalCount ?? 0).toLocaleString("vi-VN")}</div><div className="mt-1 text-xs text-slate-500">Bản ghi audit nghiệp vụ</div></article>
        <article className="card p-5"><div className="text-sm text-slate-500">Khoảng thời gian</div><div className="mt-2 text-lg font-semibold text-slate-900">{from || "—"} → {to || "—"}</div><div className="mt-1 text-xs text-slate-500">Theo giờ Việt Nam</div></article>
        <article className="card p-5"><div className="text-sm text-slate-500">Trang hiện tại</div><div className="mt-2 text-3xl font-bold text-slate-900">{page}<span className="text-base font-medium text-slate-400"> / {totalPages}</span></div><div className="mt-1 text-xs text-slate-500">Tối đa {pageSize} hoạt động mỗi trang</div></article>
      </section>

      <section className="card space-y-4 p-4 md:p-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div><h2 className="font-semibold text-slate-900">Tìm trong nhật ký</h2><p className="mt-1 text-xs text-slate-500">Tìm theo sự kiện, đối tượng, mã quyền hoặc lý do đã ghi nhận.</p></div>
          <button type="button" className="btn-primary-action" disabled={activityQuery.isFetching} onClick={() => void activityQuery.refetch()}><RefreshCw className={`h-4 w-4 ${activityQuery.isFetching ? "animate-spin" : ""}`} />{activityQuery.isFetching ? "Đang làm mới…" : "Làm mới"}</button>
        </div>
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-5">
          <label className="space-y-1 text-xs font-medium text-slate-600">Từ ngày<input className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm" type="date" value={from} max={to || undefined} onChange={(event) => { setFrom(event.target.value); setPage(1); }} /></label>
          <label className="space-y-1 text-xs font-medium text-slate-600">Đến ngày<input className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm" type="date" value={to} min={from || undefined} onChange={(event) => { setTo(event.target.value); setPage(1); }} /></label>
          <label className="space-y-1 text-xs font-medium text-slate-600">Module<select className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm" value={module} onChange={(event) => { setModule(event.target.value); setPage(1); }}><option value="">Tất cả module</option>{Object.entries(moduleLabels).filter(([key]) => key !== "other").map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label>
          <label className="space-y-1 text-xs font-medium text-slate-600">Người thao tác<select className="w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm" value={actor} onChange={(event) => { setActor(event.target.value); setPage(1); }}><option value="">Tất cả vai trò</option>{Object.entries(actorLabels).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label>
          <label className="space-y-1 text-xs font-medium text-slate-600">Từ khóa<div className="relative"><Search className="absolute left-3 top-2.5 h-4 w-4 text-slate-400" /><input className="w-full rounded-lg border border-slate-200 bg-white py-2 pl-9 pr-3 text-sm" value={search} placeholder="Sự kiện, mã, lý do…" onChange={(event) => { setSearch(event.target.value); setPage(1); }} /></div></label>
        </div>
        <div className="flex items-center justify-between gap-3 border-t border-slate-100 pt-3 text-xs text-slate-500"><span>Kết quả được lọc trên máy chủ trước khi phân trang.</span>{filtersActive && <button type="button" className="inline-flex items-center gap-1 font-semibold text-blue-700 hover:text-blue-900" onClick={resetFilters}><FilterX className="h-4 w-4" />Xóa bộ lọc</button>}</div>
      </section>

      <section className="card overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[900px] text-left text-sm">
            <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500"><tr><th className="px-4 py-3">Thời điểm</th><th className="px-4 py-3">Module / đối tượng</th><th className="px-4 py-3">Hoạt động</th><th className="px-4 py-3">Người thao tác</th><th className="px-4 py-3">Lý do</th><th className="px-4 py-3">Chi tiết</th></tr></thead>
            <tbody className="divide-y divide-slate-100">
              {activityQuery.isLoading && <tr><td colSpan={6} className="px-4 py-14 text-center text-slate-500">Đang tải nhật ký hoạt động…</td></tr>}
              {activityQuery.isError && <tr><td colSpan={6} className="px-4 py-14 text-center"><div className="font-medium text-rose-700">Không tải được lịch sử hoạt động.</div><button type="button" className="mt-3 rounded-lg border border-slate-200 px-3 py-2 text-sm font-medium hover:bg-slate-50" onClick={() => void activityQuery.refetch()}>Thử lại</button></td></tr>}
              {!activityQuery.isLoading && !activityQuery.isError && items.length === 0 && <tr><td colSpan={6} className="px-4 py-16 text-center"><div className="font-semibold text-slate-800">Không có hoạt động phù hợp</div><p className="mt-1 text-sm text-slate-500">Thử nới khoảng ngày hoặc xóa một vài bộ lọc.</p></td></tr>}
              {!activityQuery.isError && items.map((item) => <tr key={item.id} className="hover:bg-slate-50/80">
                <td className="whitespace-nowrap px-4 py-3"><div className="font-medium text-slate-800">{new Date(item.occurredAtUtc).toLocaleDateString("vi-VN")}</div><div className="text-xs text-slate-500">{new Date(item.occurredAtUtc).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit", second: "2-digit" })}</div></td>
                <td className="px-4 py-3"><div className="font-medium text-slate-800">{moduleLabels[item.module] ?? "Hoạt động HR"}</div><div className="max-w-56 truncate font-mono text-xs text-slate-500" title={`${item.aggregateType} · ${item.aggregateId}`}>{item.aggregateType} · {item.aggregateId.slice(0, 8)}</div></td>
                <td className="px-4 py-3"><div className="font-medium text-slate-800">{formatEvent(item.transition)}</div><div className="text-xs text-slate-500">{item.capabilityId}</div></td>
                <td className="px-4 py-3"><span className="rounded-full bg-blue-50 px-2.5 py-1 text-xs font-semibold text-blue-700">{actorLabels[item.actor] ?? item.actor}</span></td>
                <td className="max-w-64 px-4 py-3 text-slate-600"><span className="line-clamp-2">{item.safeReason || "—"}</span></td>
                <td className="px-4 py-3"><button type="button" className="font-semibold text-blue-700 hover:text-blue-900" onClick={() => setSelected(item)}>Xem</button></td>
              </tr>)}
            </tbody>
          </table>
        </div>
        <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 px-4 py-3 text-sm">
          <span className="text-slate-500">{result ? `${result.totalCount.toLocaleString("vi-VN")} hoạt động · ${items.length ? (page - 1) * pageSize + 1 : 0}–${Math.min(page * pageSize, result.totalCount)}` : ""}</span>
          <div className="flex items-center gap-2"><button type="button" aria-label="Trang trước" className="rounded-lg border border-slate-200 p-2 disabled:opacity-40" disabled={page <= 1 || activityQuery.isFetching} onClick={() => setPage((value) => Math.max(1, value - 1))}><ChevronLeft className="h-4 w-4" /></button><span className="min-w-20 text-center text-slate-600">Trang {page} / {totalPages}</span><button type="button" aria-label="Trang sau" className="rounded-lg border border-slate-200 p-2 disabled:opacity-40" disabled={!result?.hasMore || activityQuery.isFetching} onClick={() => setPage((value) => value + 1)}><ChevronRight className="h-4 w-4" /></button></div>
        </footer>
      </section>

      {selected && <div className="fixed inset-0 z-50 flex justify-end bg-slate-950/40" onMouseDown={(event) => { if (event.target === event.currentTarget) setSelected(null); }}>
        <aside role="dialog" aria-modal="true" aria-labelledby="activity-detail-title" className="h-full w-full max-w-lg overflow-y-auto bg-white p-6 shadow-2xl">
          <div className="flex items-start justify-between gap-4"><div><div className="text-xs font-bold uppercase tracking-wide text-blue-700">Chi tiết hoạt động</div><h2 id="activity-detail-title" className="mt-2 text-xl font-bold text-slate-900">{formatEvent(selected.transition)}</h2></div><button type="button" className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng chi tiết" onClick={() => setSelected(null)}><X className="h-5 w-5" /></button></div>
          <dl className="mt-6 space-y-4">{[
            ["Thời điểm", new Date(selected.occurredAtUtc).toLocaleString("vi-VN")],
            ["Module", moduleLabels[selected.module] ?? "Khác"],
            ["Đối tượng", `${selected.aggregateType} · ${selected.aggregateId}`],
            ["Người thao tác", actorLabels[selected.actor] ?? selected.actor],
            ["Quyền nghiệp vụ", selected.capabilityId],
            ["Lý do", selected.safeReason || "Không có lý do được ghi kèm."],
            ["Mã đối soát", selected.correlationId || "—"],
            ["Phiên bản quyền lúc thao tác", String(selected.actorContextRevision)],
          ].map(([label, value]) => <div key={label} className="border-b border-slate-100 pb-3"><dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">{label}</dt><dd className="mt-1 break-words text-sm text-slate-800">{value}</dd></div>)}</dl>
          <p className="mt-5 rounded-lg bg-amber-50 p-3 text-xs leading-5 text-amber-900">Nhật ký này chỉ đọc. Snapshot trước/sau không hiển thị ở màn hình tập trung để tránh lộ dữ liệu cá nhân hoặc lương.</p>
        </aside>
      </div>}
    </main>
  );
}

// Redesigned HR Overtime & Approvals Center
export { HrOvertimeApprovalPages as HrOvertimePage } from "./HrOvertimeApprovalPages";

// Redesigned Shift Management Suite
export { HrShiftManagementPage } from "./HrShiftPages";
