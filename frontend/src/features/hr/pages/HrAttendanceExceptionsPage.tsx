import { useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Check, RefreshCw, Search, X } from 'lucide-react';
import { toast } from 'sonner';
import { AttendanceNavTabs } from './HrAttendancePages';
import { HrAttendanceAdjustmentsPage } from './HrAttendanceAdjustmentsPage';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { MonthPicker } from '@/shared/components/ui/MonthPicker';
import {
  useAdjustAttendance,
  useAttendanceExceptionHrDecision,
  useAttendanceExceptions,
  useAttendancePeriods,
  useScopedAttendance,
  useScopedEmployees,
} from '@/core/api/hooks';

const validMonth = (value: string) => /^\d{4}-(0[1-9]|1[0-2])$/.test(value);
const monthRange = (month: string) => {
  const safeMonth = validMonth(month) ? month : new Date().toISOString().slice(0, 7);
  const [year, monthNumber] = safeMonth.split('-').map(Number);
  const end = new Date(Date.UTC(year, monthNumber, 0)).toISOString().slice(0, 10);
  return { from: `${safeMonth}-01`, to: end };
};

export function HrAttendanceExceptionsPage() {
  const [searchParams] = useSearchParams();
  if (searchParams.get('view') === 'adjustments')
    return <HrAttendanceAdjustmentsPage embedded />;
  return <HrAttendanceExceptionsQueuePage />;
}

function HrAttendanceExceptionsQueuePage() {
  const [selectedMonth, setSelectedMonth] = useState(() => new Date().toISOString().slice(0, 7));
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [decision, setDecision] = useState<'Resolve' | 'Reject' | null>(null);
  const [reason, setReason] = useState('');
  const [adjusting, setAdjusting] = useState(false);
  const [adjustCheckIn, setAdjustCheckIn] = useState('');
  const [adjustCheckOut, setAdjustCheckOut] = useState('');
  const [adjustReason, setAdjustReason] = useState('');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const range = monthRange(selectedMonth);
  const periods = useAttendancePeriods();
  const selectedPeriod = periods.data?.items.find((item) => item.startDate.startsWith(selectedMonth));
  const exceptions = useAttendanceExceptions({ periodId: selectedPeriod?.id, state: statusFilter || undefined });
  const attendance = useScopedAttendance(range.from, range.to);
  const employees = useScopedEmployees();
  const hrDecision = useAttendanceExceptionHrDecision();
  const adjustment = useAdjustAttendance();
  const records = new Map((attendance.data?.items ?? []).map((item) => [item.id, item]));
  const names = new Map((employees.data?.items ?? []).map((item) => [item.id, item.displayName]));
  const rows = useMemo(() => (exceptions.data?.items ?? []).filter((item) => {
    const record = records.get(item.recordId);
    if (!record?.businessDate.startsWith(selectedMonth)) return false;
    if (statusFilter && item.reviewState !== statusFilter) return false;
    const employeeName = names.get(record.employeeId) ?? record.employeeId;
    const haystack = `${item.id} ${employeeName} ${item.exceptionType} ${item.reviewState} ${record.businessDate}`.toLowerCase();
    return haystack.includes(search.trim().toLowerCase());
  }), [exceptions.data?.items, selectedMonth, statusFilter, search, attendance.data?.items, employees.data?.items]);
  const selected = rows.find((item) => item.id === selectedId);
  const selectedRecord = selected ? records.get(selected.recordId) : undefined;
  const refreshing = exceptions.isFetching || attendance.isFetching || employees.isFetching || periods.isFetching;
  const hasFilters = Boolean(search.trim() || statusFilter);

  const refresh = async () => {
    await Promise.all([exceptions.refetch(), attendance.refetch(), employees.refetch(), periods.refetch()]);
  };

  const resetFilters = () => {
    setSearch('');
    setStatusFilter('');
  };

  const formatTime = (value: string | null | undefined) => value
    ? new Date(value).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit', hour12: false })
    : '';

  const openAdjustment = () => {
    if (!selectedRecord) return;
    setAdjustCheckIn(formatTime(selectedRecord.checkInAt));
    setAdjustCheckOut(formatTime(selectedRecord.checkOutAt));
    setAdjustReason('');
    setAdjusting(true);
  };

  const submitAdjustment = async () => {
    if (!selectedRecord || adjustReason.trim().length < 3) return;
    const toUtc = (value: string) => value
      ? new Date(`${selectedRecord.businessDate}T${value}:00+07:00`).toISOString()
      : null;
    try {
      await adjustment.mutateAsync([
        selectedRecord.id,
        selectedRecord.version,
        {
          correctedCheckInAt: toUtc(adjustCheckIn),
          correctedCheckOutAt: toUtc(adjustCheckOut),
          reason: adjustReason.trim(),
        },
      ]);
      toast.success('Đã lưu điều chỉnh và ghi audit bản ghi chấm công.');
      setAdjusting(false);
      setSelectedId(null);
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể điều chỉnh bản ghi chấm công.');
    }
  };

  const submitDecision = async () => {
    if (!selected || !decision || reason.trim().length < 3) return;
    try {
      await hrDecision.mutateAsync([selected.id, selected.version, decision, reason.trim()]);
      toast.success(decision === 'Resolve' ? 'Đã hoàn tất xử lý ngoại lệ.' : 'Đã từ chối ngoại lệ và trả về hàng đợi xử lý.');
      setDecision(null);
      setSelectedId(null);
      setReason('');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể xử lý ngoại lệ.');
    }
  };

  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">NGOẠI LỆ CHẤM CÔNG</div>
          <h1>Trung Tâm Xử Lý Ngoại Lệ</h1>
          <p>Rà soát theo kỳ công và xử lý đúng trạng thái Employee → Manager → HR.</p>
        </div>
      </header>
      <AttendanceNavTabs currentKey="exceptions" />
      <nav className="att-subtabs" aria-label="Xử lý ngoại lệ và điều chỉnh">
        <a className="att-subtab active" href="/manage/hr/attendance/exceptions">Ngoại lệ &amp; giải trình</a>
        <a className="att-subtab" href="/manage/hr/attendance/exceptions?view=adjustments">Lịch sử điều chỉnh</a>
      </nav>
      <section className="att-toolbar">
        <div className="emp-field min-w-[170px]">
          <label htmlFor="exception-month">THÁNG CÔNG</label>
          <MonthPicker
            id="exception-month"
            value={selectedMonth}
            onValueChange={(value) => {
              if (validMonth(value)) setSelectedMonth(value);
            }}
          />
        </div>

        <div className="emp-field flex-1 min-w-[260px]">
          <label htmlFor="exception-search">TÌM KIẾM</label>
          <div className="att-search-input w-full">
            <Search className="att-search-icon w-4 h-4" />
            <input
              id="exception-search"
              aria-label="Tìm ngoại lệ"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Tìm mã, nhân viên, loại ngoại lệ…"
            />
          </div>
        </div>

        <div className="emp-field min-w-[190px]">
          <label htmlFor="exception-status">TRẠNG THÁI</label>
          <select
            id="exception-status"
            value={statusFilter}
            onChange={(event) => setStatusFilter(event.target.value)}
          >
            <option value="">Tất cả trạng thái</option>
            <option value="Open">Chờ giải trình</option>
            <option value="Explained">Chờ quản lý</option>
            <option value="ManagerConfirmed">Chờ HR</option>
            <option value="Resolved">Đã xử lý</option>
          </select>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          {hasFilters && (
            <button className="filter-pill h-[44px]" type="button" onClick={resetFilters}>
              Xóa bộ lọc
            </button>
          )}
          <button
            className="att-btn-action secondary text-xs h-[44px]"
            type="button"
            disabled={refreshing}
            onClick={() => void refresh()}
            title="Tải lại danh sách ngoại lệ"
          >
            <RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin' : ''}`} />
            {refreshing ? 'Đang tải…' : 'Tải lại'}
          </button>
        </div>
      </section>
      <section className="att-table-container">
        <table className="att-table">
          <thead><tr><th>Mã ngoại lệ / nhân viên</th><th>Ngày công</th><th>Loại ngoại lệ</th><th>Trạng thái</th><th>Hạn xử lý</th><th>Xử lý</th></tr></thead>
          <tbody>
            {(exceptions.isError || attendance.isError || employees.isError || periods.isError) && <tr><td colSpan={6} className="text-center py-8 text-rose-600"><div className="flex flex-col items-center gap-3"><span>Không thể tải đầy đủ dữ liệu ngoại lệ.</span><button className="att-btn-action secondary text-xs" onClick={() => void refresh()}>Thử lại</button></div></td></tr>}
            {exceptions.isLoading && <tr><td colSpan={6}>Đang tải ngoại lệ…</td></tr>}
            {!exceptions.isLoading && !exceptions.isError && !attendance.isError && !employees.isError && !periods.isError && rows.length === 0 && <tr><td colSpan={6}>{hasFilters ? 'Không có ngoại lệ phù hợp bộ lọc.' : `Không có ngoại lệ trong tháng ${selectedMonth}.`}</td></tr>}
            {!exceptions.isError && !attendance.isError && !employees.isError && rows.map((item) => {
              const record = records.get(item.recordId);
              const employeeName = record ? names.get(record.employeeId) ?? record.employeeId : 'Không xác định';
              return <tr key={item.id}>
                <td><strong>{employeeName}</strong><small className="block font-mono text-slate-500">{item.id}</small></td>
                <td>{record?.businessDate ?? '—'}</td>
                <td>{item.exceptionType}</td>
                <td><StatusBadge status={item.reviewState} /></td>
                <td>{new Date(item.dueAtUtc).toLocaleString('vi-VN')}</td>
                <td>
                  <button className="att-btn-action secondary text-xs" onClick={() => setSelectedId(item.id)}>Rà soát chi tiết</button>
                </td>
              </tr>;
            })}
          </tbody>
        </table>
      </section>
      {selected && (
        <div className="drawer-backdrop" onMouseDown={() => setSelectedId(null)}>
          <aside className="drawer" role="dialog" aria-modal="true" onMouseDown={(event) => event.stopPropagation()}>
            <div className="flex items-start justify-between gap-4"><div><h2>Rà soát ngoại lệ</h2><p>{selected.id} · {selectedRecord?.businessDate ?? '—'}</p></div><button aria-label="Đóng rà soát" onClick={() => setSelectedId(null)}><X className="w-5 h-5" /></button></div>
            <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-sm my-4"><strong>Giải trình</strong><p className="mt-1">{selected.explanation ?? 'Chưa có giải trình.'}</p></div>
            {selected.reviewState === 'Explained' && <p className="text-sm text-amber-700">Đang chờ quản lý trực tiếp xác nhận.</p>}
            {selected.reviewState === 'ManagerConfirmed' && !decision && <div className="space-y-2"><button className="att-btn-action primary w-full justify-center" onClick={() => setDecision('Resolve')}><Check className="w-4 h-4" /> HR hoàn tất xử lý</button><button className="att-btn-action secondary w-full justify-center" onClick={() => setDecision('Reject')}>Từ chối / trả lại</button></div>}
            {selected.reviewState === 'Resolved' && !adjusting && <div className="space-y-2"><p className="text-sm text-emerald-700">Ngoại lệ đã được HR xử lý.</p><button className="att-btn-action primary w-full justify-center" onClick={openAdjustment}>Điều chỉnh công trong ngoại lệ</button></div>}
            {adjusting && selectedRecord && <div className="space-y-3 mt-4 border-t border-slate-200 pt-4"><div><strong>Điều chỉnh bản ghi</strong><p className="text-xs text-slate-500 mt-1">Không sửa raw punch. Hệ thống lưu giá trị trước/sau và người thực hiện.</p></div><div className="grid grid-cols-2 gap-3"><label className="emp-field"><span>Giờ vào sau điều chỉnh</span><input type="time" value={adjustCheckIn} onChange={(event) => setAdjustCheckIn(event.target.value)} /></label><label className="emp-field"><span>Giờ ra sau điều chỉnh</span><input type="time" value={adjustCheckOut} onChange={(event) => setAdjustCheckOut(event.target.value)} /></label></div><label className="emp-field"><span>Lý do điều chỉnh *</span><textarea rows={3} value={adjustReason} onChange={(event) => setAdjustReason(event.target.value)} placeholder="Nhập lý do nghiệp vụ…" /></label><div className="flex gap-2"><button className="filter-pill" onClick={() => setAdjusting(false)}>Hủy</button><button className="att-btn-action primary" disabled={adjustReason.trim().length < 3 || adjustment.isPending} onClick={() => void submitAdjustment()}>{adjustment.isPending ? 'Đang lưu…' : 'Xác nhận điều chỉnh'}</button></div></div>}
            {decision && <div className="space-y-3 mt-4"><div className="emp-field"><label htmlFor="exception-reason">Lý do xử lý</label><textarea id="exception-reason" rows={4} value={reason} onChange={(event) => setReason(event.target.value)} placeholder="Nhập lý do nghiệp vụ…" /></div><div className="flex gap-2"><button className="filter-pill" onClick={() => setDecision(null)}>Hủy</button><button className="att-btn-action primary" disabled={reason.trim().length < 3 || hrDecision.isPending} onClick={() => void submitDecision()}>{hrDecision.isPending ? 'Đang lưu…' : 'Xác nhận'}</button></div></div>}
          </aside>
        </div>
      )}
    </main>
  );
}
