import { useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  Clock,
  History,
  Info,
  RefreshCw,
  Search,
  Sparkles,
  User,
  X,
  XCircle,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiRequest } from '@/core/api/http-client';
import { useScopedEmployees } from '@/core/api/hooks';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { EmptyState, LoadingState } from '@/shared/components/feedback/FeedbackStates';

interface OvertimeItem {
  id: string;
  requesterId: string;
  date: string;
  start: string;
  end: string;
  hours: number;
  reason: string;
  status: string;
  version: number;
}

interface HistoryItem {
  id: string;
  transition: string;
  safeReason: string | null;
  occurredAtUtc: string;
  actor: string;
}

export function HrOvertimeApprovalPages() {
  const [items, setItems] = useState<OvertimeItem[]>([]);
  const [selected, setSelected] = useState<OvertimeItem | null>(null);
  const [history, setHistory] = useState<HistoryItem[]>([]);
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState('all');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [decision, setDecision] = useState<'approve' | 'reject' | 'request-information' | null>(null);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const employees = useScopedEmployees();
  const employeeById = useMemo(
    () => new Map((employees.data?.items ?? []).map((employee) => [employee.id, employee])),
    [employees.data?.items],
  );

  const load = async () => {
    setError('');
    setLoading(true);
    try {
      const result = await apiRequest<{ items: OvertimeItem[] }>('/overtime/requests');
      setItems(result.items);
      setSelected((current) =>
        current ? result.items.find((x) => x.id === current.id) ?? null : result.items[0] ?? null
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Không tải được yêu cầu tăng ca');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  useEffect(() => {
    if (!selected) {
      setHistory([]);
      return;
    }
    void apiRequest<HistoryItem[]>(`/overtime/requests/${selected.id}/history`)
      .then(setHistory)
      .catch(() => setHistory([]));
  }, [selected?.id]);

  const rows = useMemo(
    () =>
      items.filter(
        (x) =>
          (status === 'all' || x.status === status) &&
          `${employeeById.get(x.requesterId)?.displayName ?? ''} ${employeeById.get(x.requesterId)?.employeeNumber ?? ''} ${x.requesterId} ${x.date} ${x.reason}`.toLowerCase().includes(query.toLowerCase())
      ),
    [items, status, query, employeeById]
  );

  const submit = async () => {
    if (!selected || !decision || !reason.trim()) return;
    setBusy(true);
    try {
      await apiRequest(`/overtime/requests/${selected.id}/hr-decision`, {
        method: 'POST',
        version: selected.version,
        body: { action: decision, reason: reason.trim() },
      });
      toast.success('Đã lưu quyết định tăng ca và audit log.');
      setDecision(null);
      setReason('');
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không xử lý được yêu cầu');
    } finally {
      setBusy(false);
    }
  };

  const pending = items.filter((x) => x.status === 'Submitted').length;
  const needInfo = items.filter((x) => x.status === 'InformationRequired').length;
  const approved = items.filter((x) => x.status === 'Approved').length;
  const approvedHours = items
    .filter((x) => x.status === 'Approved')
    .reduce((sum, x) => sum + x.hours, 0);

  return (
    <main className="leave-page">
      {/* Executive Hero Banner */}
      <section className="leave-hero-banner">
        <div className="leave-hero-title-group">
          <div className="leave-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            QUẢN TRỊ TĂNG CA · OVERTIME APPROVAL CENTER
          </div>
          <h1>Phê Duyệt &amp; Quản Lý Tăng Ca</h1>
          <p>
            Manager khởi tạo yêu cầu; HR kiểm tra hạn mức làm thêm, đối chiếu chấm công và phê duyệt chính thức theo đúng version.
          </p>
        </div>

        <button
          className="cal-btn secondary text-xs"
          onClick={() => void load()}
          disabled={loading || busy}
        >
          <RefreshCw className={`w-4 h-4 text-slate-600 ${loading ? 'animate-spin' : ''}`} />
          Làm mới dữ liệu
        </button>
      </section>

      {/* KPI Metric Ribbons */}
      <section className="leave-metrics-grid">
        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: '#eff6ff', color: '#2563eb' }}>
            <Clock className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{pending}</span>
          <span className="leave-metric-label">Chờ HR xử lý</span>
          <span className="leave-metric-sub">Yêu cầu mới gửi từ Manager</span>
        </article>

        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: '#fffbeb', color: '#d97706' }}>
            <Info className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{needInfo}</span>
          <span className="leave-metric-label">Cần bổ sung thông tin</span>
          <span className="leave-metric-sub">Đã chuyển tiếp về Manager</span>
        </article>

        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: '#f0fdf4', color: '#16a34a' }}>
            <CheckCircle2 className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{approved}</span>
          <span className="leave-metric-label">Đã phê duyệt</span>
          <span className="leave-metric-sub">Yêu cầu đã có hiệu lực</span>
        </article>

        <article className="leave-metric-card">
          <div className="leave-metric-icon" style={{ background: '#faf5ff', color: '#9333ea' }}>
            <Sparkles className="w-5 h-5" />
          </div>
          <span className="leave-metric-value">{approvedHours.toLocaleString('vi-VN')}h</span>
          <span className="leave-metric-label">Tổng giờ đã duyệt</span>
          <span className="leave-metric-sub">Tính từ dữ liệu trong database</span>
        </article>
      </section>

      {error && (
        <div className="p-4 rounded-2xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-semibold flex items-center gap-2">
          <AlertCircle className="w-4 h-4 flex-shrink-0 text-rose-600" />
          <span>{error}</span>
        </div>
      )}

      {/* Main Filter & Table Card */}
      <section className="leave-card">
        {/* Toolbar */}
        <div className="leave-toolbar">
          <div className="leave-search-input">
            <Search className="leave-search-icon w-4 h-4" />
            <input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Tìm theo người gửi, ngày làm thêm, lý do..."
            />
          </div>

          <div className="flex items-center gap-3">
            <select
              className="h-10 px-3.5 border border-slate-300 rounded-xl bg-slate-50 font-bold text-slate-800 text-xs outline-none"
              value={status}
              onChange={(e) => setStatus(e.target.value)}
            >
              <option value="all">Tất cả trạng thái</option>
              <option value="Submitted">Chờ xử lý</option>
              <option value="InformationRequired">Cần bổ sung</option>
              <option value="Approved">Đã duyệt</option>
              <option value="Rejected">Đã từ chối</option>
            </select>
          </div>
        </div>

        {loading ? (
          <LoadingState />
        ) : rows.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="att-table-container">
            <table className="att-table">
              <thead>
                <tr>
                  <th>Người gửi</th>
                  <th>Ngày làm thêm</th>
                  <th>Khung giờ</th>
                  <th>Số giờ</th>
                  <th>Trạng thái</th>
                  <th className="text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((item) => {
                  const isSelected = selected?.id === item.id;
                  return (
                    <tr
                      key={item.id}
                      className={isSelected ? 'bg-indigo-50/50' : ''}
                    >
                      <td>
                        <div className="flex items-center gap-2">
                          <div className="w-7 h-7 rounded-full bg-slate-100 flex items-center justify-center text-slate-600 text-xs font-bold">
                            <User className="w-3.5 h-3.5" />
                          </div>
                          <div className="min-w-0">
                            <strong className="block text-slate-900 font-bold text-xs">
                              {employeeById.get(item.requesterId)?.displayName ?? 'Đang tải tên nhân viên…'}
                            </strong>
                            <small className="block text-[10px] text-slate-500">
                              {employeeById.get(item.requesterId)?.employeeNumber ?? item.requesterId}
                            </small>
                          </div>
                        </div>
                      </td>
                      <td>
                        <span className="font-mono text-xs text-slate-800 font-bold">{item.date}</span>
                      </td>
                      <td>
                        <span className="text-xs font-semibold text-slate-700">
                          {item.start} – {item.end}
                        </span>
                      </td>
                      <td>
                        <span className="inline-flex items-center px-2 py-0.5 rounded-md bg-purple-50 text-purple-800 border border-purple-200 text-xs font-extrabold font-mono">
                          {item.hours} giờ
                        </span>
                      </td>
                      <td>
                        <StatusBadge status={item.status} />
                      </td>
                      <td className="text-right">
                        <button
                          className={`cal-btn ${isSelected ? 'primary' : 'secondary'} text-xs h-8 px-3`}
                          onClick={() => setSelected(item)}
                        >
                          {isSelected ? 'Đang chọn' : 'Chi tiết'}
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {/* Selected Request Detail & Audit Section */}
      {selected && (
        <section className="leave-detail-grid">
          {/* Detail Card */}
          <article className="leave-card">
            <div className="leave-card-head">
              <div>
                <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
                  CHI TIẾT YÊU CẦU TĂNG CA
                </span>
                <h2 className="text-lg font-extrabold text-slate-900 mt-0.5">
                  Ngày {selected.date} · {selected.hours} giờ làm thêm
                </h2>
                <p className="text-xs text-slate-500">
                  Khung giờ: <strong>{selected.start}</strong> đến <strong>{selected.end}</strong>
                </p>
              </div>
              <StatusBadge status={selected.status} />
            </div>

            <div className="p-4 rounded-2xl bg-slate-50 border border-slate-200 space-y-2 text-xs">
              <span className="text-slate-500 font-bold uppercase tracking-wider block text-[11px]">
                LÝ DO LÀM THÊM
              </span>
              <p className="text-slate-900 font-medium text-sm leading-relaxed">{selected.reason}</p>
            </div>

            {selected.status === 'Submitted' && (
              <div className="flex items-center justify-end gap-3 pt-3 border-t border-slate-100 flex-wrap">
                <button
                  className="cal-btn secondary text-xs"
                  onClick={() => setDecision('request-information')}
                >
                  <Info className="w-4 h-4 text-amber-600" /> Yêu cầu bổ sung
                </button>
                <button
                  className="cal-btn secondary text-xs"
                  style={{ color: '#e11d48', borderColor: '#fecdd3' }}
                  onClick={() => setDecision('reject')}
                >
                  <XCircle className="w-4 h-4 text-rose-600" /> Từ chối
                </button>
                <button
                  className="cal-btn primary text-xs"
                  onClick={() => setDecision('approve')}
                >
                  <CheckCircle2 className="w-4 h-4 text-white" /> Phê duyệt tăng ca
                </button>
              </div>
            )}
          </article>

          {/* Immutable Audit Log */}
          <aside className="leave-card">
            <div className="leave-card-head">
              <div className="leave-card-title">
                <span className="text-[11px] font-bold text-indigo-700 uppercase tracking-wider block">
                  IMMUTABLE AUDIT LOG
                </span>
                <h3 className="flex items-center gap-1.5">
                  <History className="w-4 h-4 text-indigo-700" />
                  Lịch sử bất biến
                </h3>
              </div>
            </div>

            {history.length === 0 ? (
              <p className="text-xs text-slate-500 text-center py-4">Chưa có lịch sử thay đổi.</p>
            ) : (
              <div className="leave-timeline-list">
                {history.map((entry) => (
                  <div key={entry.id} className="leave-timeline-item">
                    <strong className="text-xs font-bold text-slate-900">{entry.transition}</strong>
                    <span className="text-[11px] text-slate-500 font-mono">
                      {new Date(entry.occurredAtUtc).toLocaleString('vi-VN')}
                    </span>
                    {entry.safeReason && (
                      <p className="text-xs text-slate-700 bg-slate-50 p-2 rounded-lg border border-slate-200 mt-1">
                        {entry.safeReason}
                      </p>
                    )}
                  </div>
                ))}
              </div>
            )}
          </aside>
        </section>
      )}

      {/* Decision Dialog Modal */}
      {decision && selected && (
        <div className="cal-modal-backdrop" role="presentation" onClick={() => { setDecision(null); setReason(''); }}>
          <div
            className="cal-modal-card"
            role="dialog"
            aria-modal="true"
            onClick={(event) => event.stopPropagation()}
          >
            <div className="cal-modal-header">
              <h3>
                {decision === 'approve'
                  ? 'Xác nhận phê duyệt tăng ca'
                  : decision === 'reject'
                  ? 'Từ chối yêu cầu tăng ca'
                  : 'Yêu cầu bổ sung thông tin'}
              </h3>
              <button
                className="w-8 h-8 rounded-full hover:bg-slate-100 flex items-center justify-center text-slate-500 transition"
                aria-label="Đóng"
                onClick={() => { setDecision(null); setReason(''); }}
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-4">
              <p className="text-xs text-slate-600">
                Thao tác sẽ cập nhật trạng thái yêu cầu <strong>{selected.id}</strong> và tự động lưu nhật ký bất biến (audit log).
              </p>

              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Lý do / Ghi chú <span className="text-rose-500">*</span>
                </label>
                <textarea
                  rows={4}
                  className="w-full p-3 border border-slate-300 rounded-xl bg-slate-50 font-medium text-slate-900 focus:bg-white focus:border-indigo-600 outline-none transition text-sm"
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  placeholder="Nhập nội dung giải trình hoặc chỉ dẫn..."
                  autoFocus
                />
              </div>

              <div className="flex items-center justify-end gap-2 pt-3 border-t border-slate-100">
                <button
                  className="cal-btn secondary text-xs"
                  onClick={() => { setDecision(null); setReason(''); }}
                >
                  Hủy
                </button>
                <button
                  className="cal-btn primary text-xs"
                  disabled={busy || !reason.trim()}
                  onClick={() => void submit()}
                >
                  {busy ? 'Đang lưu...' : 'Xác nhận'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}
