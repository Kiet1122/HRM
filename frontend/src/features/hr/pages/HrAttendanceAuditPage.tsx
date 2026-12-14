import { useState } from 'react';
import { RefreshCw } from 'lucide-react';
import { AttendanceNavTabs } from './HrAttendancePages';
import { useAttendanceAudit } from '@/core/api/hooks';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { MonthPicker } from '@/shared/components/ui/MonthPicker';

const monthRange = (month: string) => {
  const [year, value] = month.split('-').map(Number);
  return { from: `${month}-01`, to: new Date(Date.UTC(year, value, 0)).toISOString().slice(0, 10) };
};

export function HrAttendanceAuditPage() {
  const [selectedMonth, setSelectedMonth] = useState(() => new Date().toISOString().slice(0, 7));
  const [search, setSearch] = useState('');
  const [capability, setCapability] = useState('');
  const range = monthRange(selectedMonth);
  const scopedAudit = useAttendanceAudit({ from: `${range.from}T00:00:00+07:00`, to: `${range.to}T23:59:59+07:00` });
  const items = scopedAudit.data?.items ?? [];
  const capabilities = [...new Set(items.map((item) => item.capabilityId))].sort();
  const filteredItems = items.filter((item) => {
    const matchesCapability = !capability || item.capabilityId === capability;
    const haystack = `${item.aggregateType} ${item.aggregateId} ${item.actor} ${item.safeReason ?? ''}`.toLowerCase();
    return matchesCapability && haystack.includes(search.toLowerCase());
  });
  const refreshing = scopedAudit.isFetching;
  const hasFilters = Boolean(search.trim() || capability);
  const resetFilters = () => {
    setSearch('');
    setCapability('');
  };

  return (
    <main className="att-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">AUDIT DỮ LIỆU CHẤM CÔNG</div>
          <h1>Nhật ký audit dữ liệu chấm công</h1>
          <p>Tra cứu actor, capability, thay đổi trạng thái và lý do của các thao tác đã được ghi nhận.</p>
        </div>
      </header>

      <AttendanceNavTabs currentKey="audit" />

      <section className="att-toolbar">
        <MonthPicker id="attendance-audit-month" value={selectedMonth} onValueChange={setSelectedMonth} />
        <input aria-label="Tìm trong audit" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm actor, đối tượng hoặc lý do…" />
        <select aria-label="Lọc capability" value={capability} onChange={(event) => setCapability(event.target.value)}>
          <option value="">Tất cả capability</option>
          {capabilities.map((item) => <option value={item} key={item}>{item}</option>)}
        </select>
        {hasFilters && <button className="filter-pill" type="button" onClick={resetFilters}>Xóa bộ lọc</button>}
        <button className="att-btn-action secondary text-xs" type="button" disabled={refreshing} onClick={() => void scopedAudit.refetch()} title="Tải lại audit"><RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin' : ''}`} />{refreshing ? 'Đang tải…' : 'Tải lại'}</button>
        <span className="text-xs text-slate-500">{filteredItems.length}/{scopedAudit.data?.totalCount ?? items.length} bản ghi</span>
      </section>

      <section className="att-table-container">
        <table className="att-table">
          <thead><tr><th>Thời điểm UTC</th><th>Capability</th><th>Đối tượng</th><th>Chuyển trạng thái</th><th>Actor</th><th>Lý do</th><th>Correlation</th></tr></thead>
          <tbody>
            {scopedAudit.isError && <tr><td colSpan={7} className="text-center py-8 text-rose-600"><div className="flex flex-col items-center gap-3"><span>Không thể tải nhật ký audit.</span><button className="att-btn-action secondary text-xs" onClick={() => void scopedAudit.refetch()}>Thử lại</button></div></td></tr>}
            {scopedAudit.isLoading && <tr><td colSpan={7}>Đang tải audit…</td></tr>}
            {!scopedAudit.isLoading && !scopedAudit.isError && filteredItems.length === 0 && <tr><td colSpan={7}>{items.length === 0 ? `Chưa có audit dữ liệu chấm công trong tháng ${selectedMonth}.` : 'Không tìm thấy audit phù hợp.'}</td></tr>}
            {!scopedAudit.isError && filteredItems.map((item) => (
              <tr key={item.id}>
                <td>{new Date(item.occurredAtUtc).toLocaleString('vi-VN')}</td>
                <td className="font-mono text-xs">{item.capabilityId}</td>
                <td>{item.aggregateType}<br /><small className="font-mono">{item.aggregateId}</small></td>
                <td><StatusBadge status={item.transition} /></td>
                <td>{item.actor}</td>
                <td>{item.safeReason ?? '—'}</td>
                <td className="font-mono text-[10px]" title={item.correlationId ?? undefined}>{item.correlationId ? `${item.correlationId.slice(0, 12)}…` : '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </main>
  );
}
