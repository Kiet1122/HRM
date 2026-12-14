import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import {
  CalendarDays,
  Clock3,
  History,
  Plus,
  RefreshCw,
  RotateCcw,
  Search,
  SlidersHorizontal,
  X,
  Clock,
  Building2,
  CheckCircle2,
  Sparkles,
  Calendar,
} from 'lucide-react';
import { toast } from 'sonner';
import { apiRequest } from '@/core/api/http-client';
import { ReasonModal } from '@/shared/components/ui/ReasonModal';

/* ========================================================================
   TYPES & HELPERS (Unchanged logic)
   ======================================================================== */
type ShiftVersion = {
  id: string;
  versionNumber: number;
  startLocalTime: string;
  endLocalTime: string;
  endDayOffset: number;
  breakStartLocalTime?: string | null;
  breakStartDayOffset?: number | null;
  breakEndLocalTime?: string | null;
  breakEndDayOffset?: number | null;
  standardHours: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  status: 'Active' | 'Inactive';
  changeReason?: string | null;
  version: number;
};

type Shift = {
  id: string;
  code: string;
  name: string;
  status: 'Active' | 'Inactive';
  version: number;
  versions: ShiftVersion[];
};

type OrgNode = {
  id: string;
  code: string;
  name: string;
  nodeType?: string;
  descriptiveLevel?: number;
  effectiveFrom?: string;
  effectiveTo?: string | null;
};

type ScheduleDay = {
  dayOfWeek: number;
  dayType: 'WorkDay' | 'DayOff';
  shiftVersionId?: string | null;
};

type Schedule = {
  id: string;
  organizationNodeId: string;
  effectiveFrom: string;
  effectiveTo?: string | null;
  status: 'Active' | 'Inactive';
  reason?: string | null;
  version: number;
  days: ScheduleDay[];
};

const dayLabels = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7', 'Chủ nhật'];
const today = new Date().toISOString().slice(0, 10);

function nextDay(value?: string | null) {
  if (!value) return today;
  const date = new Date(`${value.slice(0, 10)}T00:00:00`);
  date.setDate(date.getDate() + 1);
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-');
}

function time(value?: string | null) {
  return value?.slice(0, 5) ?? '—';
}

function duration(version: ShiftVersion) {
  const [sh, sm] = version.startLocalTime.slice(0, 5).split(':').map(Number);
  const [eh, em] = version.endLocalTime.slice(0, 5).split(':').map(Number);
  return ((eh * 60 + em + version.endDayOffset * 1440 - sh * 60 - sm) / 60).toFixed(1);
}

/* ========================================================================
   UI COMPONENTS (Redesigned with Executive Luxury Styling)
   ======================================================================== */
function Modal({
  title,
  children,
  onClose,
  footer,
}: {
  title: string;
  children: React.ReactNode;
  onClose: () => void;
  footer?: React.ReactNode;
}) {
  return (
    <div className="shift-modal-overlay" onClick={(e) => e.currentTarget === e.target && onClose()}>
      <div className="shift-modal-card" role="dialog" aria-modal="true">
        <div className="shift-modal-header">
          <div>
            <h3>{title}</h3>
            <p className="text-xs text-sky-200">Cấu hình tham số ca/kíp có hiệu lực & ghi lưu vết audit log</p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="text-slate-300 hover:text-white p-1.5 rounded-lg hover:bg-white/10 transition-colors"
          >
            <X className="h-5 w-5" />
          </button>
        </div>
        <div className="shift-modal-body max-h-[70vh] overflow-y-auto">{children}</div>
        {footer && <div className="shift-modal-footer">{footer}</div>}
      </div>
    </div>
  );
}

function Field({ label, children, className = '' }: { label: string; children: React.ReactNode; className?: string }) {
  return (
    <div className={`emp-field ${className}`}>
      <label>{label}</label>
      {children}
    </div>
  );
}

function Button({
  children,
  onClick,
  variant = 'primary',
  type = 'button',
  disabled = false,
}: {
  children: React.ReactNode;
  onClick?: () => void;
  variant?: 'primary' | 'secondary' | 'danger';
  type?: 'button' | 'submit';
  disabled?: boolean;
}) {
  const cls =
    variant === 'primary'
      ? 'btn-primary-action'
      : variant === 'danger'
      ? 'emp-btn-danger'
      : 'btn-secondary-action';
  return (
    <button type={type} disabled={disabled} onClick={onClick} className={cls}>
      {children}
    </button>
  );
}

/* ========================================================================
   SHIFT FORM (Modal Content for Shift Catalog)
   ======================================================================== */
function ShiftForm({
  initial,
  onSave,
  busy,
  onClose,
}: {
  initial?: Shift;
  onSave: (body: unknown) => Promise<void>;
  busy: boolean;
  onClose: () => void;
}) {
  const initialVersion = initial?.versions.at(-1);
  const [code, setCode] = useState(initial?.code ?? '');
  const [name, setName] = useState(initial?.name ?? '');
  const [v, setV] = useState({
    start: time(initialVersion?.startLocalTime) === '—' ? '08:00' : time(initialVersion?.startLocalTime),
    end: time(initialVersion?.endLocalTime) === '—' ? '17:00' : time(initialVersion?.endLocalTime),
    overnight: Boolean(initialVersion?.endDayOffset),
    breakStart: time(initialVersion?.breakStartLocalTime) === '—' ? '' : time(initialVersion?.breakStartLocalTime),
    breakEnd: time(initialVersion?.breakEndLocalTime) === '—' ? '' : time(initialVersion?.breakEndLocalTime),
    standardHours: String(initialVersion?.standardHours ?? 8),
    effectiveFrom: initialVersion
      ? nextDay(initialVersion.effectiveTo ?? initialVersion.effectiveFrom)
      : today,
    effectiveTo: initialVersion?.effectiveTo?.slice(0, 10) ?? '',
    reason: '',
  });

  const save = async () => {
    if (!code.trim() || !name.trim() || !v.start || !v.end || !v.effectiveFrom)
      return toast.error('Vui lòng nhập đủ mã, tên, khung giờ và ngày hiệu lực.');
    const bodyVersion = {
      startLocalTime: v.start,
      endLocalTime: v.end,
      endDayOffset: v.overnight ? 1 : 0,
      breakStartLocalTime: v.breakStart || null,
      breakStartDayOffset: v.breakStart ? 0 : null,
      breakEndLocalTime: v.breakEnd || null,
      breakEndDayOffset: v.breakEnd ? (v.overnight && v.breakEnd < v.start ? 1 : 0) : null,
      standardHours: Number(v.standardHours),
      effectiveFrom: v.effectiveFrom,
      effectiveTo: v.effectiveTo || null,
      changeReason: v.reason || null,
    };
    await onSave(
      initial
        ? { version: bodyVersion }
        : { code: code.trim().toUpperCase(), name: name.trim(), version: bodyVersion }
    );
  };

  return (
    <div className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Mã ca *">
          <input
            value={code}
            disabled={Boolean(initial)}
            onChange={(e) => setCode(e.target.value.toUpperCase())}
            placeholder="Ví dụ: CA_SANG, CA_TOI"
          />
        </Field>
        <Field label="Tên ca/kíp *">
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="Ví dụ: Ca sáng hành chính, Ca kíp đêm"
          />
        </Field>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Giờ bắt đầu *">
          <input type="time" value={v.start} onChange={(e) => setV({ ...v, start: e.target.value })} />
        </Field>
        <Field label="Giờ kết thúc *">
          <input type="time" value={v.end} onChange={(e) => setV({ ...v, end: e.target.value })} />
        </Field>
      </div>

      <label className="flex items-center gap-2 text.sm font-semibold text-slate-700 cursor-pointer p-2.5 rounded-xl bg-slate-50 border border-slate-200">
        <input
          type="checkbox"
          className="rounded border-slate-300 text-indigo-700 focus:ring-indigo-500 w-4 h-4"
          checked={v.overnight}
          onChange={(e) => setV({ ...v, overnight: e.target.checked })}
        />
        <span>Ca làm qua đêm (kéo dài sang ngày hôm sau, tối đa 16 giờ)</span>
      </label>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Bắt đầu giờ nghỉ (tùy chọn)">
          <input type="time" value={v.breakStart} onChange={(e) => setV({ ...v, breakStart: e.target.value })} />
        </Field>
        <Field label="Kết thúc giờ nghỉ (tùy chọn)">
          <input type="time" value={v.breakEnd} onChange={(e) => setV({ ...v, breakEnd: e.target.value })} />
        </Field>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Giờ công chuẩn (tiêu chuẩn) *">
          <input
            type="number"
            min="0.1"
            max="16"
            step="0.25"
            value={v.standardHours}
            onChange={(e) => setV({ ...v, standardHours: e.target.value })}
          />
        </Field>
        <Field label="Ngày bắt đầu hiệu lực *">
          <input
            type="date"
            aria-label="Ngày bắt đầu hiệu lực ca"
            value={v.effectiveFrom}
            onInput={(e) => setV({ ...v, effectiveFrom: e.currentTarget.value })}
            onChange={(e) => setV({ ...v, effectiveFrom: e.target.value })}
          />
        </Field>
      </div>

      <Field label="Ngày hết hiệu lực (tùy chọn)">
        <input
          type="date"
          aria-label="Ngày hết hiệu lực ca"
          value={v.effectiveTo}
          onInput={(e) => setV({ ...v, effectiveTo: e.currentTarget.value })}
          onChange={(e) => setV({ ...v, effectiveTo: e.target.value })}
        />
      </Field>

      <Field label="Lý do / Ghi chú phiên bản">
        <textarea
          rows={3}
          value={v.reason}
          onChange={(e) => setV({ ...v, reason: e.target.value })}
          placeholder="Ghi rõ lý do cập nhật phiên bản ca..."
        />
      </Field>

      <div className="flex justify-end gap-3 pt-2">
        <Button variant="secondary" onClick={onClose}>
          Hủy bỏ
        </Button>
        <Button onClick={() => void save()} disabled={busy}>
          {busy ? 'Đang lưu...' : 'Lưu dữ liệu ca/kíp'}
        </Button>
      </div>
    </div>
  );
}

/* ========================================================================
   SHIFT CATALOG VIEW (?view=catalog)
   ======================================================================== */
function ShiftCatalog({ readOnly = false, canViewHistory = true }: { readOnly?: boolean; canViewHistory?: boolean }) {
  const [items, setItems] = useState<Shift[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<Shift>();
  const [busy, setBusy] = useState(false);
  const [reasonTarget, setReasonTarget] = useState<{ item: Shift; action: 'inactivate' | 'reactivate' }>();
  const [reason, setReason] = useState('');
  const [history, setHistory] = useState<Record<string, unknown> | null>(null);

  const load = async () => {
    setLoading(true);
    try {
      const res = await apiRequest<{ items: Shift[] }>('/shifts');
      setItems(res.items ?? []);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không tải được danh mục ca.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const filtered = useMemo(
    () => items.filter((x) => !search || `${x.code} ${x.name}`.toLowerCase().includes(search.toLowerCase())),
    [items, search]
  );

  const save = async (body: unknown) => {
    setBusy(true);
    try {
      if (editing)
        await apiRequest(`/shifts/${editing.id}/versions`, { method: 'POST', version: editing.version, body });
      else await apiRequest('/shifts', { method: 'POST', body });
      toast.success('Đã lưu ca/kíp vào database.');
      setOpen(false);
      setEditing(undefined);
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không thể lưu ca/kíp.');
    } finally {
      setBusy(false);
    }
  };

  const changeStatus = async () => {
    if (!reasonTarget || !reason.trim()) return;
    setBusy(true);
    try {
      await apiRequest(`/shifts/${reasonTarget.item.id}/${reasonTarget.action}`, {
        method: 'POST',
        version: reasonTarget.item.version,
        body: { reason },
      });
      toast.success('Đã cập nhật trạng thái và ghi audit log.');
      setReasonTarget(undefined);
      setReason('');
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không thể cập nhật trạng thái.');
    } finally {
      setBusy(false);
    }
  };

  const showHistory = async (item: Shift) => {
    try {
      const data = await apiRequest<Record<string, unknown>>(`/shifts/${item.id}/history`);
      setHistory(data);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không tải được lịch sử.');
    }
  };

  const activeCount = items.filter((x) => x.status === 'Active').length;
  const totalVersions = items.reduce((n, x) => n + x.versions.length, 0);

  return (
    <section className="space-y-6">
      {/* Metric Cards Row */}
      <div className="shift-metrics-grid">
        <article className="shift-metric-card" style={{ '--shift-accent': '#1e3a8a', '--shift-icon-bg': '#eef2ff' } as React.CSSProperties}>
          <div className="shift-metric-header">
            <span>Tổng mẫu ca/kíp</span>
            <div className="shift-metric-icon">
              <Clock className="w-5 h-5 text-blue-900" />
            </div>
          </div>
          <div className="shift-metric-value">{loading ? '—' : items.length}</div>
          <div className="shift-metric-footer">Danh mục mẫu ca khả dụng trong hệ thống</div>
        </article>

        <article className="shift-metric-card" style={{ '--shift-accent': '#16a34a', '--shift-icon-bg': '#f0fdf4' } as React.CSSProperties}>
          <div className="shift-metric-header">
            <span>Đang hoạt động (Active)</span>
            <div className="shift-metric-icon">
              <CheckCircle2 className="w-5 h-5 text-emerald-600" />
            </div>
          </div>
          <div className="shift-metric-value">{loading ? '—' : activeCount}</div>
          <div className="shift-metric-footer">Được phép gán vào lịch ca các Khối</div>
        </article>

        <article className="shift-metric-card" style={{ '--shift-accent': '#0369a1', '--shift-icon-bg': '#f0f9ff' } as React.CSSProperties}>
          <div className="shift-metric-header">
            <span>Phiên bản lịch sử</span>
            <div className="shift-metric-icon">
              <History className="w-5 h-5 text-sky-600" />
            </div>
          </div>
          <div className="shift-metric-value">{loading ? '—' : totalVersions}</div>
          <div className="shift-metric-footer">Lịch sử thay đổi phiên bản bất biến</div>
        </article>
      </div>

      {/* Toolbar & Search */}
      <div className="shift-toolbar">
        <div className="shift-toolbar-row">
          <div className="shift-search-box">
            <Search className="shift-search-icon w-4 h-4" />
            <input
              placeholder="Tìm theo mã ca hoặc tên ca/kíp..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            {search && (
              <button className="position-clear-btn" onClick={() => setSearch('')}>
                ✕
              </button>
            )}
          </div>

          {!readOnly && (
            <button
              className="btn-primary-action"
              onClick={() => {
                setEditing(undefined);
                setOpen(true);
              }}
            >
              <Plus className="w-4 h-4" />
              Tạo mẫu ca mới
            </button>
          )}
        </div>
      </div>

      {/* Data Table */}
      <div className="shift-table-container">
        <div className="shift-table-head">
          <h2>Danh sách mẫu ca/kíp <span className="text-slate-400 text-sm font-normal">({filtered.length})</span></h2>
        </div>

        <table className="shift-table">
          <thead>
            <tr>
              <th>Mã ca</th>
              <th>Tên ca / kíp</th>
              <th>Khung giờ &amp; Công chuẩn</th>
              <th>Phiên bản hiệu lực</th>
              <th>Trạng thái</th>
              <th className="text-center">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map((item) => {
              const version = item.versions.at(-1);
              return (
                <tr key={item.id}>
                  <td>
                    <span className="shift-code-badge">{item.code}</span>
                  </td>
                  <td>
                    <strong className="text-slate-900 font-bold text-sm block">{item.name}</strong>
                  </td>
                  <td>
                    {version ? (
                      <div className="flex items-center gap-2">
                        <span className="font-mono text-xs font-bold text-slate-800 bg-slate-100 px-2.5 py-1 rounded-md border border-slate-200">
                          {time(version.startLocalTime)} – {time(version.endLocalTime)}
                          {version.endDayOffset ? ' (+1)' : ''}
                        </span>
                        <span className="text-xs font-semibold text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded border border-indigo-100">
                          {duration(version)}h
                        </span>
                      </div>
                    ) : (
                      '—'
                    )}
                  </td>
                  <td>
                    {version ? (
                      <div className="text-xs space-y-0.5">
                        <span className="font-mono font-bold text-slate-700">v{version.versionNumber}</span>
                        <span className="text-slate-500 block">
                          Hiệu lực {version.effectiveFrom.slice(0, 10)}
                        </span>
                      </div>
                    ) : (
                      'Chưa có phiên bản'
                    )}
                  </td>
                  <td>
                    <span
                      className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-bold ${
                        item.status === 'Active'
                          ? 'bg-emerald-100 text-emerald-800 border border-emerald-200'
                          : 'bg-slate-100 text-slate-600 border border-slate-200'
                      }`}
                    >
                      <span className={`w-1.5 h-1.5 rounded-full ${item.status === 'Active' ? 'bg-emerald-600' : 'bg-slate-400'}`} />
                      {item.status}
                    </span>
                  </td>
                  <td className="text-right">
                    <div className="flex items-center  gap-2">
                      {!readOnly && (
                        <>
                          <button
                            className="btn-secondary-action text-xs h-9 px-3"
                            onClick={() => {
                              setEditing(item);
                              setOpen(true);
                            }}
                          >
                            <Plus className="w-3.5 h-3.5" /> Version
                          </button>
                          {item.status === 'Active' ? (
                            <button
                              className="emp-btn-danger text-xs h-9 px-3"
                              onClick={() => setReasonTarget({ item, action: 'inactivate' })}
                            >
                              Ngừng
                            </button>
                          ) : (
                            <button
                              className="btn-secondary-action text-xs h-9 px-3"
                              onClick={() => setReasonTarget({ item, action: 'reactivate' })}
                            >
                              <RefreshCw className="w-3.5 h-3.5 text-emerald-600" /> Kích hoạt
                            </button>
                          )}
                        </>
                      )}
                      {canViewHistory && (
                        <button
                          title="Xem lịch sử audit log"
                          aria-label={`Xem lịch sử audit log ${item.code}`}
                          className="p-2 rounded-xl border border-slate-200 text-slate-600 hover:bg-slate-100 hover:text-slate-900 transition-colors"
                          onClick={() => void showHistory(item)}
                        >
                          <History className="w-4 h-4" />
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>

        {!loading && !filtered.length && (
          <div className="p-12 text-center text-slate-500 bg-slate-50/50">
            <Clock className="w-10 h-10 mx-auto text-slate-300 mb-3" />
            <p className="font-bold text-slate-700">Chưa có mẫu ca/kíp phù hợp</p>
            <p className="text-xs text-slate-500 mt-1">Hãy bấm nút "Tạo mẫu ca mới" phía trên để khởi tạo.</p>
          </div>
        )}
      </div>

      {/* Form Modal */}
      {open && (
        <Modal
          title={editing ? `Tạo phiên bản mới cho ca ${editing.code}` : 'Tạo mẫu ca/kíp mới'}
          onClose={() => setOpen(false)}
        >
          <ShiftForm initial={editing} onSave={save} busy={busy} onClose={() => setOpen(false)} />
        </Modal>
      )}

      {/* Reason Modal for Inactivate / Reactivate */}
      {reasonTarget && (
        <ReasonModal
          open
          title={reasonTarget.action === 'inactivate' ? 'Ngừng áp dụng ca/kíp' : 'Kích hoạt lại ca/kíp'}
          description="Lý do bắt buộc và sẽ được ghi nhận vào audit log lịch sử."
          confirmLabel={reasonTarget.action === 'inactivate' ? 'Ngừng áp dụng' : 'Kích hoạt lại'}
          value={reason}
          busy={busy}
          onChange={setReason}
          onCancel={() => {
            setReasonTarget(undefined);
            setReason('');
          }}
          onConfirm={() => void changeStatus()}
        />
      )}

      {/* Audit History JSON Modal */}
      {history && (
        <Modal
          title="Nhật ký Audit Log Lịch Sử Ca/Kíp"
          onClose={() => setHistory(null)}
          footer={
            <Button variant="secondary" onClick={() => setHistory(null)}>
              Đóng cửa sổ
            </Button>
          }
        >
          <pre className="max-h-[50vh] overflow-auto rounded-xl bg-slate-950 p-4 text-xs font-mono text-emerald-300 leading-relaxed shadow-inner">
            {JSON.stringify(history, null, 2)}
          </pre>
        </Modal>
      )}
    </section>
  );
}

/* ========================================================================
   SCHEDULE EDITOR (Modal Content for Weekly Schedule per Organization Scope)
   ======================================================================== */
function ScheduleEditor({
  schedule,
  nodes,
  shifts,
  onClose,
  onSaved,
}: {
  schedule?: Schedule;
  nodes: OrgNode[];
  shifts: Shift[];
  onClose: () => void;
  onSaved: () => Promise<void>;
}) {
  const [nodeId, setNodeId] = useState(schedule?.organizationNodeId ?? nodes[0]?.id ?? '');
  const [from, setFrom] = useState(schedule ? nextDay(schedule.effectiveTo ?? schedule.effectiveFrom) : today);
  const [to, setTo] = useState(schedule?.effectiveTo?.slice(0, 10) ?? '');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);

  const [days, setDays] = useState<ScheduleDay[]>(
    dayLabels.map(
      (_, i) =>
        schedule?.days.find((x) => x.dayOfWeek === i + 1) ?? {
          dayOfWeek: i + 1,
          dayType: i > 4 ? 'DayOff' : 'WorkDay',
          shiftVersionId: null,
        }
    )
  );

  const versions = shifts.flatMap((x) =>
    x.status === 'Active'
      ? x.versions
          .filter((v) => v.status === 'Active')
          .map((v) => ({
            ...v,
            label: `${x.code} · ${x.name} · ${time(v.startLocalTime)}–${time(v.endLocalTime)}`,
          }))
      : []
  );

  const save = async () => {
    if (!nodeId || !from || days.length !== 7)
      return toast.error('Vui lòng chọn phạm vi áp dụng, ngày hiệu lực và đủ 7 ngày.');
    setBusy(true);
    try {
      const body = {
        organizationNodeId: nodeId,
        effectiveFrom: from,
        effectiveTo: to || null,
        reason: reason || null,
        days,
      };
      await apiRequest(schedule ? `/shift-schedules/${schedule.id}/versions` : '/shift-schedules', {
        method: 'POST',
        version: schedule?.version,
        body,
      });
      toast.success('Đã lưu lịch ca tuần vào database.');
      await onSaved();
      onClose();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không thể lưu lịch ca.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal
      title={schedule ? 'Tạo phiên bản lịch ca mới' : 'Tạo lịch ca tuần'}
      onClose={onClose}
    >
      <div className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Phạm vi áp dụng *">
            <select value={nodeId} disabled={Boolean(schedule)} onChange={(e) => setNodeId(e.target.value)}>
              {nodes.map((n) => (
                <option key={n.id} value={n.id}>
                  {n.name} ({n.code})
                </option>
              ))}
            </select>
          </Field>

          <Field label="Ngày bắt đầu hiệu lực *">
            <input
              type="date"
              aria-label="Ngày bắt đầu hiệu lực lịch ca"
              value={from}
              onInput={(e) => setFrom(e.currentTarget.value)}
              onChange={(e) => setFrom(e.target.value)}
            />
          </Field>
        </div>

        <Field label="Ngày hết hiệu lực (tùy chọn)">
          <input
            type="date"
            aria-label="Ngày hết hiệu lực lịch ca"
            value={to}
            onInput={(e) => setTo(e.currentTarget.value)}
            onChange={(e) => setTo(e.target.value)}
          />
        </Field>

        {/* 7-Day Matrix Form */}
        <div className="rounded-2xl border border-slate-200 overflow-hidden shadow-sm">
          <div className="grid grid-cols-[100px_120px_1fr] gap-2 border-b border-slate-200 bg-slate-100 px-4 py-2.5 text-xs font-bold text-slate-600 uppercase tracking-wider">
            <span>Ngày</span>
            <span>Loại ngày</span>
            <span>Phiên bản ca làm việc</span>
          </div>

          {days.map((day, i) => (
            <div
              key={day.dayOfWeek}
              className="grid grid-cols-[100px_120px_1fr] items-center gap-2 border-b border-slate-100 px-4 py-2.5 last:border-0 hover:bg-slate-50/80"
            >
              <span className="text-sm font-bold text-slate-800">{dayLabels[i]}</span>
              <select
                value={day.dayType}
                onChange={(e) =>
                  setDays((current) =>
                    current.map((x) =>
                      x.dayOfWeek === day.dayOfWeek
                        ? {
                            ...x,
                            dayType: e.target.value as ScheduleDay['dayType'],
                            shiftVersionId: e.target.value === 'DayOff' ? null : versions[0]?.id ?? null,
                          }
                        : x
                    )
                  )
                }
              >
                <option value="WorkDay">Ngày làm</option>
                <option value="DayOff">Ngày nghỉ</option>
              </select>

              <select
                disabled={day.dayType === 'DayOff'}
                value={day.shiftVersionId ?? ''}
                onChange={(e) =>
                  setDays((current) =>
                    current.map((x) =>
                      x.dayOfWeek === day.dayOfWeek ? { ...x, shiftVersionId: e.target.value || null } : x
                    )
                  )
                }
              >
                <option value="">-- Chọn phiên bản ca --</option>
                {versions.map((v) => (
                  <option key={v.id} value={v.id}>
                    {v.label}
                  </option>
                ))}
              </select>
            </div>
          ))}
        </div>

        <Field label="Lý do / Ghi chú phiên bản lịch">
          <textarea
            rows={3}
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder="Ghi rõ mục đích thiết lập lịch tuần mới..."
          />
        </Field>

        <div className="flex justify-end gap-3 pt-2">
          <Button variant="secondary" onClick={onClose}>
            Hủy bỏ
          </Button>
          <Button onClick={() => void save()} disabled={busy}>
            {busy ? 'Đang lưu...' : 'Lưu lịch ca tuần'}
          </Button>
        </div>
      </div>
    </Modal>
  );
}

/* ========================================================================
   SCHEDULE CATALOG VIEW (?view=schedule)
   ======================================================================== */
function ScheduleCatalog({
  shifts,
  refreshShifts,
  readOnly = false,
  canViewHistory = false,
}: {
  shifts: Shift[];
  refreshShifts: () => Promise<void>;
  readOnly?: boolean;
  canViewHistory?: boolean;
}) {
  const [nodes, setNodes] = useState<OrgNode[]>([]);
  const [items, setItems] = useState<Schedule[]>([]);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<Schedule>();
  const [reasonTarget, setReasonTarget] = useState<{ item: Schedule; action: 'inactivate' | 'reactivate' }>();
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [history, setHistory] = useState<Record<string, unknown> | null>(null);

  const load = async () => {
    try {
      const [org, schedules] = await Promise.all([
        apiRequest<{ items: OrgNode[] }>('/organization/nodes').catch(() => ({ items: [] as OrgNode[] })),
        apiRequest<{ items: Schedule[] }>('/shift-schedules'),
      ]);
      setNodes((org.items ?? []).filter((x) => x.nodeType === 'Company' || x.nodeType === 'Division' || x.descriptiveLevel === 1));
      setItems(schedules.items ?? []);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không tải được lịch ca.');
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const changeStatus = async () => {
    if (!reasonTarget || !reason.trim()) return;
    setBusy(true);
    try {
      await apiRequest(`/shift-schedules/${reasonTarget.item.id}/${reasonTarget.action}`, {
        method: 'POST',
        version: reasonTarget.item.version,
        body: {
          reason,
          ...(reasonTarget.action === 'inactivate' ? { effectiveTo: today } : { effectiveFrom: today }),
        },
      });
      toast.success('Đã cập nhật lịch và ghi audit log.');
      setReasonTarget(undefined);
      setReason('');
      await load();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không thể cập nhật lịch ca.');
    } finally {
      setBusy(false);
    }
  };

  const nodeName = (id: string) => {
    const node = nodes.find((x) => x.id === id);
    if (!node) return id;
    return node.nodeType === 'Company' ? `Công ty · ${node.name}` : `Khối · ${node.name}`;
  };

  const showHistory = async (item: Schedule) => {
    try {
      const data = await apiRequest<Record<string, unknown>>(`/shift-schedules/${item.id}/history`);
      setHistory(data);
    } catch (e) {
      toast.error(e instanceof Error ? e.message : 'Không tải được lịch sử lịch ca.');
    }
  };

  return (
    <section className="space-y-6">
      {/* Header Banner */}
      <div className="flex flex-wrap items-center justify-between gap-4 p-5 rounded-2xl bg-white border border-slate-200 shadow-sm">
        <div>
          <h2 className="text-xl font-extrabold text-slate-900 flex items-center gap-2">
            <Building2 className="w-5 h-5 text-indigo-700" />
            Lịch Ca Theo Phạm Vi Tổ Chức
          </h2>
          <p className="text-sm text-slate-500 mt-1">
            Thiết lập lịch tuần 7 ngày cho Khối hoặc Công ty. Nhân viên thuộc Khối dùng lịch Khối; nhân viên thuộc trực tiếp Công ty dùng lịch Công ty.
          </p>
        </div>
        {!readOnly && (
          <button
            className="btn-primary-action"
            onClick={() => {
              setEditing(undefined);
              setOpen(true);
            }}
          >
            <Plus className="w-4 h-4" />
            Tạo lịch tuần mới
          </button>
        )}
      </div>

      {/* Cards List */}
      <div className="space-y-4">
        {items.map((item) => (
          <article key={item.id} className="shift-card">
            <div className="shift-card-header">
              <div>
                <div className="flex items-center gap-2 flex-wrap">
                  <span className="px-3 py-1 rounded-full bg-indigo-100 text-indigo-900 font-extrabold text-xs border border-indigo-200">
                    {nodeName(item.organizationNodeId)}
                  </span>
                  <span
                    className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-bold ${
                      item.status === 'Active'
                        ? 'bg-emerald-100 text-emerald-800 border border-emerald-200'
                        : 'bg-slate-100 text-slate-600 border border-slate-200'
                    }`}
                  >
                    <span className={`w-1.5 h-1.5 rounded-full ${item.status === 'Active' ? 'bg-emerald-600' : 'bg-slate-400'}`} />
                    {item.status}
                  </span>
                </div>
                <p className="mt-2 text-xs font-medium text-slate-500">
                  Hiệu lực: <strong className="text-slate-800">{item.effectiveFrom}</strong>
                  {item.effectiveTo ? ` – ${item.effectiveTo}` : ' – Không giới hạn'} ·{' '}
                  <span className="font-mono font-bold text-indigo-700">v{item.version}</span>
                </p>
              </div>

              <div className="flex items-center gap-2">
                {!readOnly && (
                  <>
                    <button
                      className="btn-secondary-action text-xs h-9 px-3"
                      onClick={() => {
                        setEditing(item);
                        setOpen(true);
                      }}
                    >
                      <RotateCcw className="w-3.5 h-3.5" /> Tạo version
                    </button>
                    {item.status === 'Active' ? (
                      <button
                        className="emp-btn-danger text-xs h-9 px-3"
                        onClick={() => setReasonTarget({ item, action: 'inactivate' })}
                      >
                        Ngừng
                      </button>
                    ) : (
                      <button
                        className="btn-secondary-action text-xs h-9 px-3"
                        onClick={() => setReasonTarget({ item, action: 'reactivate' })}
                      >
                        Kích hoạt
                      </button>
                    )}
                  </>
                )}
                {canViewHistory && (
                  <button
                    className="btn-secondary-action text-xs h-9 px-3"
                    aria-label={`Xem audit lịch ca ${nodeName(item.organizationNodeId)}`}
                    onClick={() => void showHistory(item)}
                  >
                    <History className="w-3.5 h-3.5" /> Audit
                  </button>
                )}
              </div>
            </div>

            {/* 7-Day Schedule Matrix Cards */}
            <div className="mt-4 grid gap-2.5 grid-cols-2 sm:grid-cols-7">
              {item.days.map((day) => {
                const matchedVersion = shifts
                  .flatMap((x) => x.versions)
                  .find((v) => v.id === day.shiftVersionId);

                return (
                  <div
                    key={day.dayOfWeek}
                    className={`rounded-xl border p-3 text-center transition-all ${
                      day.dayType === 'DayOff'
                        ? 'border-slate-200 bg-slate-50/80 text-slate-500'
                        : 'border-indigo-200 bg-indigo-50/60 text-indigo-900 shadow-sm'
                    }`}
                  >
                    <strong className="block text-xs font-extrabold uppercase tracking-wide text-slate-600 mb-1">
                      {dayLabels[day.dayOfWeek - 1]}
                    </strong>
                    <span
                      className={`inline-block px-2 py-0.5 rounded-md text-xs font-bold ${
                        day.dayType === 'DayOff'
                          ? 'bg-slate-200 text-slate-600'
                          : 'bg-indigo-700 text-white shadow-xs'
                      }`}
                    >
                      {day.dayType === 'DayOff'
                        ? 'Nghỉ'
                        : matchedVersion
                        ? `v${matchedVersion.versionNumber}`
                        : '—'}
                    </span>
                  </div>
                );
              })}
            </div>
          </article>
        ))}

        {!items.length && (
          <div className="p-12 text-center text-slate-500 bg-white border border-dashed border-slate-300 rounded-2xl">
            <Calendar className="w-10 h-10 mx-auto text-slate-300 mb-3" />
            <p className="font-bold text-slate-700">Chưa có lịch ca tuần nào được thiết lập</p>
            <p className="text-xs text-slate-500 mt-1">Hãy bấm nút "Tạo lịch tuần mới" để khởi tạo.</p>
          </div>
        )}
      </div>

      {/* Schedule Form Modal */}
      {open && (
        <ScheduleEditor
          schedule={editing}
          nodes={nodes}
          shifts={shifts}
          onClose={() => setOpen(false)}
          onSaved={async () => {
            await load();
            await refreshShifts();
          }}
        />
      )}

      {/* Reason Modal */}
      {reasonTarget && (
        <ReasonModal
          open
          title={reasonTarget.action === 'inactivate' ? 'Ngừng áp dụng lịch ca' : 'Kích hoạt lại lịch ca'}
          description="Lý do bắt buộc và sẽ được ghi vào audit log lịch sử."
          confirmLabel={reasonTarget.action === 'inactivate' ? 'Ngừng lịch' : 'Kích hoạt lại'}
          value={reason}
          busy={busy}
          onChange={setReason}
          onCancel={() => {
            setReasonTarget(undefined);
            setReason('');
          }}
          onConfirm={() => void changeStatus()}
        />
      )}

      {history && (
        <Modal
          title="Nhật ký Audit Lịch Ca Theo Phạm Vi"
          onClose={() => setHistory(null)}
          footer={<Button variant="secondary" onClick={() => setHistory(null)}>Đóng cửa sổ</Button>}
        >
          <pre className="max-h-[50vh] overflow-auto rounded-xl bg-slate-950 p-4 text-xs font-mono text-emerald-300 leading-relaxed shadow-inner">
            {JSON.stringify(history, null, 2)}
          </pre>
        </Modal>
      )}
    </section>
  );
}

/* ========================================================================
   MAIN PAGE CONTAINER  (/manage/hr/shifts)
   ======================================================================== */
export function HrShiftManagementPage({ readOnly = false, canViewHistory = !readOnly }: { readOnly?: boolean; canViewHistory?: boolean } = {}) {
  const [params, setParams] = useSearchParams();
  const view = params.get('view') === 'schedule' ? 'schedule' : 'catalog';
  const [shifts, setShifts] = useState<Shift[]>([]);

  const loadShifts = async () => {
    try {
      const res = await apiRequest<{ items: Shift[] }>('/shifts');
      setShifts(res.items ?? []);
    } catch {
      setShifts([]);
    }
  };

  useEffect(() => {
    void loadShifts();
  }, []);

  return (
    <main className="shift-page">
      {/* Executive Page Header */}
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            QUẢN LÝ CA &amp; LỊCH LÀM VIỆC · SHIFT MANAGEMENT
          </div>
          <h1>Quản Lý Ca / Kíp &amp; Phân Lịch Chấm Công</h1>
          <p>
            Cấu hình danh mục ca có phiên bản bất biến và thiết lập lịch làm việc tuần theo phạm vi tổ chức.
          </p>
        </div>
      </header>

      {/* Executive Navigation Tabs */}
      <nav className="shift-nav-tabs">
        <button
          type="button"
          className={`shift-tab-btn ${view === 'catalog' ? 'active' : ''}`}
          onClick={() => setParams({ view: 'catalog' })}
        >
          <Clock3 className="w-4 h-4" />
          <span>Danh mục ca/kíp</span>
          <span className="shift-tab-count">{shifts.length}</span>
        </button>

        <button
          type="button"
          className={`shift-tab-btn ${view === 'schedule' ? 'active' : ''}`}
          onClick={() => setParams({ view: 'schedule' })}
        >
          <CalendarDays className="w-4 h-4" />
          <span>Lịch ca theo phạm vi</span>
        </button>

        <div className="ml-auto hidden sm:flex items-center gap-2 px-3 py-1.5 rounded-full bg-slate-100 border border-slate-200 text-xs font-semibold text-slate-500">
          <SlidersHorizontal className="w-3.5 h-3.5 text-indigo-700" />
          <span>Quy tắc trễ/sớm thuộc Policy · Tăng ca thuộc Overtime</span>
        </div>
      </nav>

      {/* View Content */}
      {view === 'catalog' ? (
        <ShiftCatalog readOnly={readOnly} canViewHistory={canViewHistory} />
      ) : (
        <ScheduleCatalog shifts={shifts} refreshShifts={loadShifts} readOnly={readOnly} canViewHistory={canViewHistory} />
      )}
    </main>
  );
}
