import { useMemo, useState } from 'react';
import { RefreshCw, Search } from 'lucide-react';
import { AttendanceNavTabs } from './HrAttendancePages';
import { MonthPicker } from '@/shared/components/ui/MonthPicker';
import { useScopedAttendanceAdjustments, useScopedEmployees } from '@/core/api/hooks';

const validMonth = (value: string) => /^\d{4}-(0[1-9]|1[0-2])$/.test(value);

const monthRange = (month: string) => {
  const safeMonth = validMonth(month) ? month : new Date().toISOString().slice(0, 7);
  const [year, monthNumber] = safeMonth.split('-').map(Number);
  const end = new Date(Date.UTC(year, monthNumber, 0)).toISOString().slice(0, 10);
  return { from: `${safeMonth}-01`, to: end };
};

const formatDateTime = (value: string | null) => value
  ? new Date(value).toLocaleString('vi-VN')
  : '—';

export function HrAttendanceAdjustmentsPage({ embedded = false }: { embedded?: boolean }) {
  const [selectedMonth, setSelectedMonth] = useState(() => new Date().toISOString().slice(0, 7));
  const [employeeFilter, setEmployeeFilter] = useState('');
  const [query, setQuery] = useState('');
  const range = monthRange(selectedMonth);
  const adjustments = useScopedAttendanceAdjustments(range.from, range.to, employeeFilter || undefined);
  const employees = useScopedEmployees();
  const names = new Map((employees.data?.items ?? []).map((item) => [item.id, item.displayName]));
  const rows = useMemo(() => (adjustments.data?.items ?? []).filter((item) => {
    const employeeName = names.get(item.employeeId) ?? item.employeeId;
    const haystack = `${item.id} ${employeeName} ${item.actor} ${item.reason} ${item.businessDate}`.toLowerCase();
    return haystack.includes(query.trim().toLowerCase());
  }), [adjustments.data?.items, employees.data?.items, query]);
  const refreshing = adjustments.isFetching || employees.isFetching;
  const hasFilters = Boolean(employeeFilter || query.trim());
  const refresh = async () => {
    await Promise.all([adjustments.refetch(), employees.refetch()]);
  };
  const resetFilters = () => {
    setEmployeeFilter('');
    setQuery('');
  };

  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">LỊCH SỬ ĐIỀU CHỈNH</div>
          <h1>Nhật Ký Điều Chỉnh Chấm Công</h1>
          <p>Theo dõi thay đổi công, actor, version và lý do nghiệp vụ.</p>
        </div>
      </header>

      {!embedded && <AttendanceNavTabs currentKey="exceptions" />}
      <nav className="att-subtabs" aria-label="Xử lý ngoại lệ và điều chỉnh">
        <a className="att-subtab" href="/manage/hr/attendance/exceptions">Ngoại lệ &amp; giải trình</a>
        <a className="att-subtab active" href="/manage/hr/attendance/exceptions?view=adjustments">Lịch sử điều chỉnh</a>
      </nav>

      <section className="att-toolbar">
        <div className="emp-field min-w-[170px]">
          <label htmlFor="adjustment-month">Tháng công</label>
          <MonthPicker
            id="adjustment-month"
            value={selectedMonth}
            onValueChange={(value) => { if (validMonth(value)) setSelectedMonth(value); }}
          />
        </div>
        <div className="emp-field min-w-[250px]">
          <label htmlFor="adjustment-employee">Nhân viên</label>
          <select id="adjustment-employee" value={employeeFilter} onChange={(event) => setEmployeeFilter(event.target.value)}>
            <option value="">Tất cả nhân viên</option>
            {(employees.data?.items ?? []).map((employee) => (
              <option key={employee.id} value={employee.id}>{employee.displayName} · {employee.employeeNumber}</option>
            ))}
          </select>
        </div>
        <div className="att-search-input min-w-[240px]"><Search className="att-search-icon w-4 h-4" /><input aria-label="Tìm lịch sử điều chỉnh" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm mã, nhân viên, lý do…" /></div>
        {hasFilters && <button className="filter-pill" type="button" onClick={resetFilters}>Xóa bộ lọc</button>}
        <button className="att-btn-action secondary text-xs" type="button" disabled={refreshing} onClick={() => void refresh()} title="Tải lại lịch sử điều chỉnh"><RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin' : ''}`} />{refreshing ? 'Đang tải…' : 'Tải lại'}</button>
      </section>

      <section className="att-table-container">
        <table className="att-table">
          <thead>
            <tr>
              <th>Mã điều chỉnh</th>
              <th>Nhân viên / ngày</th>
              <th>Giá trị trước → sau</th>
              <th>Lý do</th>
              <th>Actor / thời điểm</th>
            </tr>
          </thead>
          <tbody>
            {(adjustments.isError || employees.isError) && <tr><td colSpan={5} className="text-center py-8 text-rose-600"><div className="flex flex-col items-center gap-3"><span>Không thể tải lịch sử điều chỉnh.</span><button className="att-btn-action secondary text-xs" onClick={() => void refresh()}>Thử lại</button></div></td></tr>}
            {adjustments.isLoading && <tr><td colSpan={5}>Đang tải lịch sử điều chỉnh…</td></tr>}
            {!adjustments.isLoading && !adjustments.isError && rows.length === 0 && (
              <tr><td colSpan={5}>{hasFilters ? 'Không có điều chỉnh phù hợp bộ lọc.' : `Chưa có điều chỉnh trong tháng ${selectedMonth}.`}</td></tr>
            )}
            {!adjustments.isError && rows.map((item) => (
              <tr key={item.id}>
                <td><strong className="font-mono text-slate-900">{item.id}</strong></td>
                <td>
                  <strong className="text-slate-800">{names.get(item.employeeId) ?? item.employeeId}</strong>
                  <small className="block text-slate-500">{item.businessDate}</small>
                </td>
                <td>
                  <div className="text-xs">Vào: {formatDateTime(item.previousCheckInAtUtc)} → {formatDateTime(item.correctedCheckInAtUtc)}</div>
                  <div className="text-xs">Ra: {formatDateTime(item.previousCheckOutAtUtc)} → {formatDateTime(item.correctedCheckOutAtUtc)}</div>
                </td>
                <td>{item.reason}</td>
                <td><strong>{item.actor}</strong><small className="block text-slate-500">{formatDateTime(item.createdAtUtc)}</small></td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </main>
  );
}
