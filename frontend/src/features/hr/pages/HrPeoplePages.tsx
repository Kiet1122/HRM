import { useEffect, useState } from 'react';
import { ArrowRight, BarChart3, CalendarClock, CircleAlert, Clock3, RefreshCw, Users } from 'lucide-react';
import { HrOrganizationTreePage } from './HrOrganizationPages';
import { HrCreateEmployeePage } from './HrEmployeesPages';
import { hrmApi, type DashboardMetric, type DashboardResult } from '@/core/api/hrm-api';

export function HrDashboardPage() {
  const [data, setData] = useState<DashboardResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const load = async () => {
    setLoading(true);
    setError('');
    try { setData(await hrmApi.dashboard('hr')); }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Không tải được dashboard HR.'); }
    finally { setLoading(false); }
  };
  useEffect(() => { void load(); }, []);

  const metrics = data?.metrics ?? [];
  const byCode = (code: string) => metrics.find((metric) => metric.metricCode === code);
  const priorityCodes = ['ActiveHeadcount', 'AttendancePresenceRate', 'OpenAttendanceExceptions', 'ApprovedOvertimeHours', 'PendingLeaveRequests', 'PayrollNetCost'];
  const cards = priorityCodes.map((code) => byCode(code)).filter((metric): metric is DashboardMetric => Boolean(metric));
  const chartMetrics = metrics.filter((metric) => metric.value !== null && !metric.suppressionReason);
  const maxByUnit = new Map<string, number>();
  chartMetrics.forEach((metric) => maxByUnit.set(metric.unit, Math.max(maxByUnit.get(metric.unit) ?? 0, Math.abs(metric.value ?? 0))));
  const label = (metric: DashboardMetric) => ({
    ActiveHeadcount: 'Nhân viên đang làm',
    AttendancePresenceRate: 'Tỷ lệ hiện diện',
    OpenAttendanceExceptions: 'Ngoại lệ đang mở',
    ApprovedOvertimeHours: 'Tăng ca đã duyệt',
    PendingLeaveRequests: 'Đơn nghỉ chờ xử lý',
    PayrollNetCost: 'Chi phí lương ròng',
  }[metric.metricCode] ?? metric.name);
  const icon = (metric: DashboardMetric) => metric.metricCode.includes('Attendance') || metric.metricCode.includes('Overtime') ? <Clock3 className="h-5 w-5" /> : metric.metricCode.includes('Leave') || metric.metricCode.includes('Payroll') ? <CalendarClock className="h-5 w-5" /> : <Users className="h-5 w-5" />;
  const formatValue = (metric: DashboardMetric) => {
    if (metric.suppressionReason === 'MINIMUM_COHORT') return 'Đã ẩn';
    if (metric.suppressionReason === 'PERMISSION_REQUIRED') return 'Không có quyền';
    if (metric.value === null) return 'Chưa có dữ liệu';
    if (metric.unit === 'VND') return `${metric.value.toLocaleString('vi-VN')} ₫`;
    const suffix = metric.unit === 'percent' ? '%' : metric.unit === 'people' ? ' người' : metric.unit === 'hours' ? ' giờ' : '';
    return `${metric.value.toLocaleString('vi-VN')}${suffix}`;
  };
  const freshness = data?.freshness === 'Fresh' ? 'Dữ liệu mới nhất' : data?.freshness === 'Stale' ? 'Dữ liệu cần cập nhật' : data?.freshness ?? 'Chưa xác định';
  const unitLabel = (unit: string) => ({ people: 'người', percent: '%', items: 'lượt', hours: 'giờ', VND: 'VND' }[unit] ?? unit);
  const statusText = (metric: DashboardMetric) => metric.suppressionReason === 'MINIMUM_COHORT' ? 'Ẩn theo riêng tư' : metric.suppressionReason === 'PERMISSION_REQUIRED' ? 'Thiếu quyền' : metric.value === null ? 'Nguồn chưa sẵn sàng' : metric.freshness === 'Fresh' || metric.freshness === 'Live' ? 'Đang sử dụng' : 'Cần kiểm tra';

  return <main className="page">
    <header className="page-header">
      <div><span className="eyebrow">HR OPERATIONS CENTER · DỮ LIỆU THẬT</span><h1>Trung tâm điều hành nhân sự</h1><p>Toàn cảnh nhân sự, chấm công, nghỉ phép, tăng ca và tiền lương theo quyền HR hiện hành.</p></div>
      <button type="button" className="btn secondary" disabled={loading} onClick={() => void load()}><RefreshCw className={loading ? 'animate-spin' : ''} />{loading ? 'Đang tải…' : 'Làm mới dữ liệu'}</button>
    </header>
    {error && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không tải được dữ liệu Dashboard</strong><p>{error}</p><button type="button" className="btn secondary mt-3" onClick={() => void load()}>Thử lại</button></div></div></section>}
    {loading && !data && <section className="card"><div className="loading-state">Đang tổng hợp dữ liệu từ HRM API…</div></section>}
    {data && <>
      <section className="metric-grid" aria-label="Chỉ số trọng tâm HR">
        {cards.map((metric, index) => <article key={metric.metricCode} className={`metric-card ${index === 0 ? 'emphasis' : ''}`}><div><span>{label(metric)}</span>{icon(metric)}</div><strong>{formatValue(metric)}</strong><small>{statusText(metric)} · v{metric.definitionVersion}</small></article>)}
      </section>
      <section className="dashboard-grid">
        <article className="card">
          <div className="card-head"><div><span className="eyebrow">PHÂN TÍCH VẬN HÀNH</span><h2>Các chỉ số theo dõi trong kỳ</h2><p>Thanh biểu diễn chỉ dùng để so sánh các chỉ số cùng đơn vị đo.</p></div><BarChart3 className="h-6 w-6 text-slate-400" /></div>
          <div className="bar-list">{chartMetrics.length === 0 ? <div className="state"><p>Chưa có metric đủ điều kiện để biểu diễn.</p></div> : chartMetrics.map((metric) => { const max = maxByUnit.get(metric.unit) ?? 0; const width = max > 0 ? Math.min(100, Math.max(4, Math.abs(metric.value ?? 0) / max * 100)) : 0; return <div key={metric.metricCode}><span><strong>{label(metric)}</strong><strong>{formatValue(metric)}</strong></span><div><i style={{ width: `${width}%` }} /></div><small className="text-slate-500">Đơn vị: {unitLabel(metric.unit)} · Nguồn: {metric.source}</small></div>; })}</div>
        </article>
        <article className="card">
          <div className="card-head"><div><span className="eyebrow">THAO TÁC NHANH</span><h2>Điểm cần kiểm tra</h2></div></div>
          <div className="priority-list">
            <a href="/manage/hr/employees" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Hồ sơ nhân viên</strong><small>Headcount và thông tin tổ chức</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a>
            <a href="/manage/hr/attendance/records" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Dữ liệu chấm công</strong><small>Kiểm tra ngoại lệ và kỳ công</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a>
            <a href="/manage/hr/leave" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Nghỉ phép</strong><small>Xử lý yêu cầu đang chờ</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a>
            <a href="/manage/hr/payroll" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Tính lương</strong><small>Kiểm tra trạng thái kỳ lương</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a>
          </div>
        </article>
      </section>
      <section className="card mt-4 data-card">
        <div className="card-head"><div><span className="eyebrow">DATA CATALOG</span><h2>Chi tiết chỉ số và nguồn dữ liệu</h2><p>Đối chiếu trực tiếp với metric definition và API response.</p></div><span className="badge neutral">{metrics.length} chỉ số</span></div>
        <div className="table-wrap"><table><thead><tr><th>Chỉ số</th><th>Giá trị</th><th>Nguồn</th><th>Trạng thái</th><th>Định nghĩa</th></tr></thead><tbody>{metrics.map((metric) => <tr key={metric.metricCode}><td><strong>{label(metric)}</strong><small className="block text-slate-500">{metric.metricCode}</small></td><td className="tabular"><strong>{formatValue(metric)}</strong></td><td>{metric.source}</td><td><span className={`badge ${metric.suppressionReason || metric.value === null ? 'warning' : 'success'}`}>{statusText(metric)}</span></td><td>v{metric.definitionVersion}</td></tr>)}</tbody></table></div>
      </section>
      <section className="card mt-4"><p className="text-sm text-slate-600">Dữ liệu đến lúc <strong>{new Date(data.asOf).toLocaleString('vi-VN')}</strong> · Phạm vi <strong>{data.scope}</strong> · {freshness}. Dashboard chỉ đọc và không thay đổi dữ liệu nghiệp vụ.</p></section>
    </>}
  </main>;
}

// Redesigned employee pages
export { HrEmployeesPage, HrEmployeeDetailPage, HrCreateEmployeePage } from './HrEmployeesPages';

// Redesigned employee org-tree page
export { HrEmployeeTreePage } from './HrEmployeeTreePage';

// Organization management pages
export {
  HrOrganizationTreePage,
  HrOrganizationCrudPage,
  HrOrganizationNodePage,
} from './HrOrganizationPages';

export function HrOrganizationPage() { return <HrOrganizationTreePage />; }

export { HrJobPositionsPage } from './HrJobPositionsPage';

export function HrCreateEmployeePageLegacy() { return <HrCreateEmployeePage />; }
