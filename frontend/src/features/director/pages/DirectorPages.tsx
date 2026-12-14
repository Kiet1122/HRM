import { useEffect, useMemo, useState } from 'react';
import { ArrowRight, BarChart3, Building2, CalendarDays, CircleAlert, Clock3, Layers3, RefreshCw, Search, ShieldCheck, Users, UsersRound } from 'lucide-react';
import { DirectorAttendancePage } from './DirectorAttendancePage';
import { LiveDashboard } from '@/shared/components/reporting/LiveDashboard';
import { AiAnalyticsCenter } from '@/shared/components/analytics/AiAnalyticsCenter';
import { NotificationInbox } from '@/shared/components/notifications/NotificationInbox';
import { EmployeeProfilePage } from '@/features/employee/pages/EmployeePages';
import { hrmApi, type ApprovalEscalation, type CalendarShift, type CalendarShiftSchedule, type DashboardMetric, type DashboardResult } from '@/core/api/hrm-api';
import { useOrganizationNodes, useScopedEmployees } from '@/core/api/hooks';
import type { OrganizationNode } from '@/core/api/contracts';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { ReportCenter } from '@/shared/components/reporting/ReportCenter';

const copy={dashboard:['Bảng điều khiển chiến lược','Tổng quan lực lượng lao động và tín hiệu cần chú ý.'],organization:['Tổng quan tổ chức','Cơ cấu và sức khỏe nguồn lực ở mức tổng hợp.'],reports:['Trung tâm báo cáo Director','Chọn báo cáo chấm công, nghỉ phép, tăng ca hoặc chi phí lương.'],employees:['Danh sách nhân viên','Danh sách chỉ xem theo phạm vi Director.'],attendance:['Báo cáo chấm công chiến lược','Xu hướng hiện diện tổng hợp; không chỉnh sửa dữ liệu vận hành.'],leave:['Tổng kết nghỉ phép','Số liệu nghỉ phép tổng hợp; không duyệt đơn thông thường.'],overtime:['Tổng kết tăng ca','Xu hướng khối lượng tăng ca đã được duyệt.'],payroll:['Tổng kết chi phí lương','Chỉ số kỳ Finalized, áp dụng ngưỡng cohort.'],escalations:['Vấn đề chiến lược cần xem xét','Chỉ hiển thị tín hiệu tổng hợp trong phạm vi Director.'],'ai-insights':['AI phân tích chiến lược','Isolation Forest tổng hợp, không lộ danh tính.'],notifications:['Thông báo điều hành','Thông báo thật theo tài khoản Director.'],profile:['Hồ sơ giám đốc','Hồ sơ cá nhân từ HRM API.'],shifts:['Tổng quan ca/kíp','Theo dõi lịch ca đang áp dụng trong phạm vi điều hành.']} as const;

const metricLabel = (metric: DashboardMetric) => ({
  ActiveHeadcount: 'Nhân viên đang làm',
  AttendancePresenceRate: 'Tỷ lệ hiện diện',
  OpenAttendanceExceptions: 'Ngoại lệ đang mở',
  PendingLeaveRequests: 'Đơn nghỉ chờ xử lý',
  ApprovedOvertimeHours: 'Tăng ca đã duyệt',
  PayrollNetCost: 'Chi phí lương kỳ Finalized',
}[metric.metricCode] ?? metric.name);

function DirectorDashboardPage() {
  const [data, setData] = useState<DashboardResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const load = async () => {
    setLoading(true); setError('');
    try { setData(await hrmApi.dashboard('director')); }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Không tải được dashboard Director.'); }
    finally { setLoading(false); }
  };
  useEffect(() => { void load(); }, []);

  const format = (metric: DashboardMetric) => {
    if (metric.suppressionReason === 'MINIMUM_COHORT') return 'Đã ẩn';
    if (metric.value === null) return 'Chưa có dữ liệu';
    if (metric.unit === 'VND') return `${metric.value.toLocaleString('vi-VN')} ₫`;
    const suffix = metric.unit === 'percent' ? '%' : metric.unit === 'people' ? ' người' : metric.unit === 'hours' ? ' giờ' : '';
    return `${metric.value.toLocaleString('vi-VN')}${suffix}`;
  };
  const status = (metric: DashboardMetric) => metric.suppressionReason === 'MINIMUM_COHORT' ? 'Ẩn theo riêng tư' : metric.value === null ? 'Nguồn chưa sẵn sàng' : 'Tổng hợp hợp lệ';
  const metrics = data?.metrics ?? [];

  return <main className="page">
    <header className="page-header"><div><span className="eyebrow">DIRECTOR · TỔNG HỢP CHIẾN LƯỢC</span><h1>Bảng điều khiển điều hành</h1><p>Chỉ số tổng hợp toàn công ty, không hiển thị dữ liệu cá nhân nhạy cảm.</p></div><button type="button" className="btn secondary" disabled={loading} onClick={() => void load()}><RefreshCw className={loading ? 'animate-spin' : ''} />{loading ? 'Đang tải…' : 'Làm mới'}</button></header>
    <div className="inline-alert limited"><ShieldCheck className="h-5 w-5" /><div><strong>Phạm vi bảo mật</strong><p>Dashboard chỉ trả dữ liệu aggregate. Cohort dưới 5 nhân sự được ẩn và không thay bằng số 0.</p></div></div>
    {error && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không tải được dữ liệu</strong><p>{error}</p><button type="button" className="btn secondary mt-3" onClick={() => void load()}>Thử lại</button></div></div></section>}
    {loading && !data && <section className="card"><div className="loading-state">Đang tổng hợp dữ liệu toàn công ty…</div></section>}
    {data && <>
      <section className="metric-grid" aria-label="Chỉ số điều hành">
        {metrics.map((metric, index) => <article className={`metric-card ${index === 0 ? 'emphasis' : ''}`} key={metric.metricCode}><div><span>{metricLabel(metric)}</span>{metric.metricCode.includes('Attendance') || metric.metricCode.includes('Overtime') ? <Clock3 className="h-5 w-5" /> : metric.metricCode.includes('Leave') || metric.metricCode.includes('Payroll') ? <CalendarDays className="h-5 w-5" /> : <Users className="h-5 w-5" />}</div><strong>{format(metric)}</strong><small>{status(metric)} · v{metric.definitionVersion}</small></article>)}
      </section>
      <section className="dashboard-grid">
        <article className="card"><div className="card-head"><div><span className="eyebrow">TỔNG HỢP TOÀN CÔNG TY</span><h2>Trạng thái các nguồn chính</h2><p>Được lấy từ Employee, Attendance, Leave, Overtime và Payroll.</p></div><BarChart3 className="h-6 w-6 text-slate-400" /></div><div className="bar-list">{metrics.map((metric) => <div key={metric.metricCode}><span><strong>{metricLabel(metric)}</strong><strong>{format(metric)}</strong></span><div><i style={{ width: metric.value === null || metric.suppressionReason ? '0%' : `${Math.min(100, Math.max(8, Math.abs(metric.value) > 0 ? 72 : 8))}%` }} /></div><small className="text-slate-500">Nguồn: {metric.source} · {metric.freshness}</small></div>)}</div></article>
        <article className="card"><div className="card-head"><div><span className="eyebrow">ĐIỀU HÀNH</span><h2>Truy cập nhanh</h2></div></div><div className="priority-list"><a href="/manage/director/reports" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Trung tâm báo cáo</strong><small>Chấm công, nghỉ phép, tăng ca và chi phí lương</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a><a href="/manage/director/escalations" className="flex items-center justify-between gap-3 border-t border-slate-100 py-4"><span><strong>Vấn đề cần xem xét</strong><small>Escalation, không duyệt thay</small></span><ArrowRight className="h-4 w-4 text-slate-400" /></a></div></article>
      </section>
      <section className="card mt-4 data-card"><div className="card-head"><div><span className="eyebrow">ĐỊNH NGHĨA CHỈ SỐ</span><h2>Đối soát metric</h2><p>Mọi giá trị đều có nguồn, phiên bản và trạng thái.</p></div><span className="badge neutral">{metrics.length} chỉ số</span></div><div className="table-wrap"><table><thead><tr><th>Chỉ số</th><th>Giá trị</th><th>Nguồn</th><th>Trạng thái</th><th>Phiên bản</th></tr></thead><tbody>{metrics.map((metric) => <tr key={metric.metricCode}><td><strong>{metricLabel(metric)}</strong><small className="block text-slate-500">{metric.metricCode}</small></td><td><strong>{format(metric)}</strong></td><td>{metric.source}</td><td><StatusBadge status={status(metric)} /></td><td>v{metric.definitionVersion}</td></tr>)}</tbody></table></div></section>
      <section className="card mt-4"><p className="text-sm text-slate-600">Dữ liệu đến lúc <strong>{new Date(data.asOf).toLocaleString('vi-VN')}</strong> · Phạm vi <strong>{data.scope}</strong> · Trạng thái <strong>{data.freshness}</strong>.</p></section>
    </>}
  </main>;
}

function DirectorEscalationsPage() {
  const [items, setItems] = useState<ApprovalEscalation[]>([]);
  const [asOf, setAsOf] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [sending, setSending] = useState<string | null>(null);
  const load = async () => {
    setLoading(true); setError('');
    try { const result = await hrmApi.approvalEscalations(); setItems(result.items); setAsOf(result.asOf); }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Không tải được danh sách escalation.'); }
    finally { setLoading(false); }
  };
  useEffect(() => { void load(); }, []);
  const remind = async (item: ApprovalEscalation) => {
    setSending(item.id); setError(''); setNotice('');
    try { await hrmApi.sendApprovalReminder(item.id, item.version); setNotice('Đã gửi nhắc đến người xử lý.'); await load(); }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Không gửi được nhắc.'); }
    finally { setSending(null); }
  };
  return <main className="page">
    <header className="page-header"><div><span className="eyebrow">DIRECTOR · ESCALATION</span><h1>Vấn đề cần xem xét</h1><p>Các task quá hạn cần nhắc người xử lý; Director không duyệt thay nghiệp vụ.</p></div><button type="button" className="btn secondary" disabled={loading} onClick={() => void load()}><RefreshCw className={loading ? 'animate-spin' : ''} />{loading ? 'Đang tải…' : 'Làm mới'}</button></header>
    <div className="inline-alert limited"><ShieldCheck className="h-5 w-5" /><div><strong>Phạm vi bảo mật</strong><p>Chỉ hiển thị loại yêu cầu, bước xử lý và thời hạn; không hiển thị nhân viên hoặc nội dung riêng tư.</p></div></div>
    {error && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không thể xử lý</strong><p>{error}</p><button type="button" className="btn secondary mt-3" onClick={() => void load()}>Thử lại</button></div></div></section>}
    {notice && <section className="card"><div className="inline-alert success"><ShieldCheck className="h-5 w-5" /><div><strong>Đã gửi nhắc</strong><p>{notice}</p></div></div></section>}
    <section className="card data-card"><div className="card-head"><div><span className="eyebrow">HÀNG ĐỢI QUÁ HẠN</span><h2>{items.length} escalation</h2><p>Được lấy từ API approval-escalations · cập nhật {asOf ? new Date(asOf).toLocaleString('vi-VN') : '—'}.</p></div><Clock3 className="h-6 w-6 text-slate-400" /></div>{loading ? <div className="loading-state">Đang tải dữ liệu…</div> : items.length === 0 ? <div className="empty-state"><strong>Không có escalation quá hạn</strong><p>Các task hiện đang trong thời hạn xử lý.</p></div> : <div className="table-wrap"><table><thead><tr><th>Nguồn yêu cầu</th><th>Bước xử lý</th><th>Trạng thái</th><th>Quá hạn</th><th>Thao tác</th></tr></thead><tbody>{items.map(item => <tr key={item.id}><td><strong>{item.sourceType === 'Leave' ? 'Nghỉ phép' : item.sourceType === 'Overtime' ? 'Tăng ca' : item.sourceType === 'AttendanceAdjustment' ? 'Điều chỉnh công' : item.sourceType}</strong></td><td>{item.stage === 'ManagerReview' ? 'Quản lý trực tiếp' : 'HR xử lý cuối'}</td><td><StatusBadge status="Quá hạn" /></td><td>{item.overdueMinutes} phút</td><td><button type="button" className="btn secondary" disabled={sending === item.id} onClick={() => void remind(item)}>{sending === item.id ? 'Đang gửi…' : 'Gửi nhắc'}</button></td></tr>)}</tbody></table></div>}</section>
  </main>;
}

const organizationTypeLabel: Record<OrganizationNode['nodeType'], string> = {
  Company: 'Công ty',
  Division: 'Khối',
  Department: 'Phòng ban',
  Team: 'Tổ',
  Group: 'Nhóm',
};

function DirectorOrganizationPage() {
  const query = useOrganizationNodes();
  const nodes = query.data?.items ?? [];
  const [search, setSearch] = useState('');
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});

  const children = useMemo(() => {
    const map = new Map<string | null, OrganizationNode[]>();
    nodes.forEach((node) => map.set(node.parentId, [...(map.get(node.parentId) ?? []), node]));
    return map;
  }, [nodes]);
  const roots = children.get(null) ?? [];
  const normalizedSearch = search.trim().toLocaleLowerCase('vi');
  const visibleNodes = useMemo(
    () => normalizedSearch ? nodes.filter((node) => `${node.name} ${node.code} ${organizationTypeLabel[node.nodeType]}`.toLocaleLowerCase('vi').includes(normalizedSearch)) : nodes,
    [nodes, normalizedSearch],
  );
  const activeNodes = nodes.filter((node) => !node.effectiveTo).length;
  const totalEmployees = roots.reduce((sum, node) => sum + node.employeeCount, 0);
  const divisions = nodes.filter((node) => node.nodeType === 'Division').length;

  const toggle = (id: string) => setExpanded((state) => ({ ...state, [id]: state[id] === false }));
  const renderTree = (node: OrganizationNode, depth = 0): React.ReactNode => {
    const childNodes = children.get(node.id) ?? [];
    const isOpen = expanded[node.id] !== false;
    return <div className="director-org-branch" key={node.id}>
      <button type="button" className="director-org-node" style={{ '--tree-indent': `${depth * 20}px` } as React.CSSProperties} onClick={() => toggle(node.id)} aria-expanded={isOpen}>
        <span className={`director-org-node-icon director-org-node-icon-${node.nodeType.toLowerCase()}`}><Building2 className="h-4 w-4" /></span>
        <span className="director-org-node-copy"><strong>{node.name}</strong><small>{node.code} · {organizationTypeLabel[node.nodeType]}</small></span>
        <span className="director-org-node-meta"><strong>{node.employeeCount}</strong><small>nhân sự</small></span>
        <span className={`director-org-status ${node.effectiveTo ? 'inactive' : ''}`}>{node.effectiveTo ? 'Ngừng hiệu lực' : 'Đang hiệu lực'}</span>
      </button>
      {isOpen && childNodes.length > 0 && <div className="director-org-children">{childNodes.map((child) => renderTree(child, depth + 1))}</div>}
    </div>;
  };

  return <main className="page director-organization-page">
    <header className="page-header director-org-hero"><div><span className="eyebrow">DIRECTOR · CƠ CẤU TỔ CHỨC</span><h1>Bức tranh tổ chức</h1><p>Theo dõi cấu trúc, quy mô nhân sự và trạng thái các đơn vị ở mức tổng hợp.</p></div><button type="button" className="btn secondary" disabled={query.isFetching} onClick={() => void query.refetch()}><RefreshCw className={query.isFetching ? 'animate-spin' : ''} />{query.isFetching ? 'Đang tải…' : 'Làm mới'}</button></header>
    <div className="director-org-privacy"><ShieldCheck className="h-5 w-5" /><div><strong>Chế độ chỉ xem</strong><p>Director chỉ xem dữ liệu tổng hợp. Không có thao tác tạo, sửa, ngừng hiệu lực hoặc phân công trên màn hình này.</p></div></div>
    {query.isError && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không tải được sơ đồ tổ chức</strong><p>{query.error instanceof Error ? query.error.message : 'Vui lòng thử lại.'}</p><button type="button" className="btn secondary mt-3" onClick={() => void query.refetch()}>Thử lại</button></div></div></section>}
    {!query.isError && <>
      <section className="director-org-stats" aria-label="Tổng quan tổ chức">
        <article><span className="director-org-stat-icon blue"><Layers3 className="h-5 w-5" /></span><div><small>Tổng đơn vị</small><strong>{query.isLoading ? '—' : nodes.length}</strong><span>Toàn bộ cơ cấu hiện hành</span></div></article>
        <article><span className="director-org-stat-icon purple"><Building2 className="h-5 w-5" /></span><div><small>Khối</small><strong>{query.isLoading ? '—' : divisions}</strong><span>Cấp điều hành trực tiếp</span></div></article>
        <article><span className="director-org-stat-icon green"><Users className="h-5 w-5" /></span><div><small>Nhân sự trong cơ cấu</small><strong>{query.isLoading ? '—' : totalEmployees}</strong><span>Tổng hợp từ đơn vị gốc</span></div></article>
        <article><span className="director-org-stat-icon amber"><ShieldCheck className="h-5 w-5" /></span><div><small>Đơn vị hiệu lực</small><strong>{query.isLoading ? '—' : activeNodes}</strong><span>{nodes.length ? `${Math.round((activeNodes / nodes.length) * 100)}% tổng đơn vị` : 'Chưa có dữ liệu'}</span></div></article>
      </section>
      <section className="director-org-layout">
        <article className="card director-org-tree-card"><div className="director-org-card-head"><div><span className="eyebrow">SƠ ĐỒ PHÂN CẤP</span><h2>Cấu trúc tổ chức</h2><p>Mở rộng hoặc thu gọn từng cấp để xem nhanh quy mô.</p></div><span className="badge neutral">{nodes.length} đơn vị</span></div>{query.isLoading ? <div className="loading-state">Đang tải sơ đồ tổ chức…</div> : roots.length === 0 ? <div className="empty-state"><strong>Chưa có dữ liệu tổ chức</strong><p>Hệ thống chưa trả về đơn vị nào trong phạm vi tổng hợp.</p></div> : <div className="director-org-tree">{roots.map((root) => renderTree(root))}</div>}</article>
        <article className="card director-org-summary-card"><div className="director-org-card-head"><div><span className="eyebrow">TỔNG HỢP</span><h2>Phân bổ theo cấp</h2><p>Không hiển thị thông tin cá nhân hoặc dữ liệu nhạy cảm.</p></div><BarChart3 className="h-6 w-6 text-slate-400" /></div><div className="director-org-level-list">{(['Company', 'Division', 'Department', 'Team', 'Group'] as const).map((type) => { const count = nodes.filter((node) => node.nodeType === type).length; return <div key={type}><span><strong>{organizationTypeLabel[type]}</strong><small>{count ? 'Có trong cơ cấu' : 'Chưa cấu hình'}</small></span><strong>{count}</strong><div><i style={{ width: `${nodes.length ? Math.max(count ? 8 : 0, (count / nodes.length) * 100) : 0}%` }} /></div></div>; })}</div><div className="director-org-note"><ShieldCheck className="h-4 w-4" /><span>Số liệu chỉ phục vụ điều hành và không thay thế báo cáo nhân sự chi tiết của HR.</span></div></article>
      </section>
      <section className="card data-card director-org-table-card"><div className="director-org-card-head"><div><span className="eyebrow">DANH MỤC ĐƠN VỊ</span><h2>Tra cứu nhanh</h2><p>Tìm theo tên, mã hoặc loại đơn vị.</p></div><label className="director-org-search"><Search className="h-4 w-4" /><input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm đơn vị…" aria-label="Tìm đơn vị" /></label></div>{visibleNodes.length === 0 ? <div className="empty-state"><strong>Không tìm thấy đơn vị phù hợp</strong><p>Thử đổi từ khóa tìm kiếm.</p></div> : <div className="table-wrap"><table><thead><tr><th>Đơn vị</th><th>Loại</th><th>Trực thuộc</th><th>Nhân sự</th><th>Hiệu lực</th></tr></thead><tbody>{visibleNodes.map((node) => <tr key={node.id}><td><strong>{node.name}</strong><small className="block text-slate-500">{node.code}</small></td><td>{organizationTypeLabel[node.nodeType]}</td><td>{nodes.find((parent) => parent.id === node.parentId)?.name ?? 'Đơn vị gốc'}</td><td><strong>{node.employeeCount}</strong></td><td><span className={`director-org-table-status ${node.effectiveTo ? 'inactive' : ''}`}>{node.effectiveTo ? 'Ngừng hiệu lực' : 'Đang hiệu lực'}</span></td></tr>)}</tbody></table></div>}</section>
    </>}
  </main>;
}

function DirectorEmployeesPage() {
  const [search, setSearch] = useState('');
  const employees = useScopedEmployees(1, 100, 'displayName', 'asc', search, 'active');
  const items = employees.data?.items ?? [];
  return <main className="page director-employees-page"><header className="page-header"><div><span className="eyebrow">DIRECTOR · NHÂN SỰ</span><h1>Danh sách nhân viên</h1><p>Danh sách chỉ xem trong phạm vi được cấp; không hiển thị lương, thông tin liên hệ riêng tư hoặc thao tác chỉnh sửa.</p></div><button type="button" className="btn secondary" disabled={employees.isFetching} onClick={() => void employees.refetch()}><RefreshCw className={employees.isFetching ? 'animate-spin' : ''} />{employees.isFetching ? 'Đang tải…' : 'Làm mới'}</button></header>
    <div className="director-employee-privacy"><ShieldCheck className="h-5 w-5" /><div><strong>Phạm vi chỉ xem</strong><p>Dữ liệu nhân viên được kiểm tra lại ở backend theo Access Context của Director.</p></div></div>
    {employees.isError && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không tải được danh sách</strong><p>{employees.error instanceof Error ? employees.error.message : 'Vui lòng thử lại.'}</p><button type="button" className="btn secondary mt-3" onClick={() => void employees.refetch()}>Thử lại</button></div></div></section>}
    {!employees.isError && <section className="card data-card director-employee-card"><div className="director-employee-head"><div><span className="eyebrow">DANH BẠ TỔNG HỢP</span><h2>{employees.isLoading ? 'Đang tải…' : `${employees.data?.totalCount ?? items.length} nhân viên`}</h2><p>Chỉ hiển thị hồ sơ công việc tối thiểu phục vụ điều hành.</p></div><label className="director-employee-search"><Search className="h-4 w-4" /><input aria-label="Tìm nhân viên" placeholder="Tìm theo mã hoặc họ tên…" value={search} onChange={(event) => setSearch(event.target.value)} /></label></div>{employees.isLoading ? <div className="loading-state">Đang tải danh sách nhân viên…</div> : items.length === 0 ? <div className="empty-state"><UsersRound className="h-8 w-8" /><strong>Không có nhân viên phù hợp</strong><p>Thử thay đổi từ khóa tìm kiếm.</p></div> : <div className="table-wrap"><table><thead><tr><th>Nhân viên</th><th>Chức vụ</th><th>Đơn vị</th><th>Trạng thái</th></tr></thead><tbody>{items.map((employee) => <tr key={employee.id}><td><strong>{employee.displayName}</strong><small className="block text-slate-500">{employee.employeeNumber}</small></td><td>{employee.jobTitle || 'Chưa phân công'}</td><td>{employee.organizationName || 'Chưa phân công'}</td><td><span className="badge success">Đang làm</span></td></tr>)}</tbody></table></div>}</section>}
  </main>;
}

function DirectorShiftsPage() {
  const organization = useOrganizationNodes();
  const [shifts, setShifts] = useState<CalendarShift[]>([]);
  const [schedules, setSchedules] = useState<CalendarShiftSchedule[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      const [shiftResult, scheduleResult] = await Promise.all([
        hrmApi.calendarShifts(),
        hrmApi.calendarShiftSchedules(),
      ]);
      setShifts(shiftResult.items);
      setSchedules(scheduleResult.items);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Không tải được tổng quan ca/kíp.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  const organizationById = useMemo(() => new Map((organization.data?.items ?? []).map((node) => [node.id, node])), [organization.data]);
  const shiftByVersionId = useMemo(() => {
    const result = new Map<string, { name: string; code: string; start: string; end: string; overnight: boolean }>();
    shifts.forEach((shift) => shift.versions.forEach((version) => result.set(version.id, {
      name: shift.name,
      code: shift.code,
      start: version.startLocalTime,
      end: version.endLocalTime,
      overnight: version.endDayOffset > 0,
    })));
    return result;
  }, [shifts]);
  const activeSchedules = schedules.filter((schedule) => schedule.status === 'Active');
  const scheduledDays = activeSchedules.reduce((count, schedule) => count + schedule.days.filter((day) => day.dayType === 'WorkDay' && day.shiftVersionId).length, 0);

  return <main className="page director-shifts-page">
    <header className="page-header director-shifts-hero"><div><span className="eyebrow">DIRECTOR · CA / KÍP</span><h1>Tổng quan lịch ca</h1><p>Theo dõi các lịch ca đang áp dụng theo khối và đơn vị trong phạm vi điều hành.</p></div><button type="button" className="btn secondary" disabled={loading} onClick={() => void load()}><RefreshCw className={loading ? 'animate-spin' : ''} />{loading ? 'Đang tải…' : 'Làm mới'}</button></header>
    <div className="director-shifts-privacy"><ShieldCheck className="h-5 w-5" /><div><strong>Không gian Giám đốc · Chỉ xem</strong><p>Đây là tổng quan lịch ca của tổ chức, không phải lịch cá nhân và không có thao tác tạo, sửa hoặc phân công.</p></div></div>
    {error && <section className="card"><div className="inline-alert danger"><CircleAlert className="h-5 w-5" /><div><strong>Không tải được lịch ca</strong><p>{error}</p><button type="button" className="btn secondary mt-3" onClick={() => void load()}>Thử lại</button></div></div></section>}
    {!error && <>
      <section className="director-shifts-stats" aria-label="Tổng quan ca kíp">
        <article><span className="director-shifts-stat-icon blue"><Clock3 className="h-5 w-5" /></span><div><small>Lịch đang áp dụng</small><strong>{loading ? '—' : activeSchedules.length}</strong><span>Trong phạm vi điều hành</span></div></article>
        <article><span className="director-shifts-stat-icon purple"><Building2 className="h-5 w-5" /></span><div><small>Đơn vị có lịch</small><strong>{loading ? '—' : new Set(activeSchedules.map((schedule) => schedule.organizationNodeId)).size}</strong><span>Khối / đơn vị được cấu hình</span></div></article>
        <article><span className="director-shifts-stat-icon green"><CalendarDays className="h-5 w-5" /></span><div><small>Ngày làm việc đã cấu hình</small><strong>{loading ? '—' : scheduledDays}</strong><span>Tổng từ các lịch hiệu lực</span></div></article>
        <article><span className="director-shifts-stat-icon amber"><ShieldCheck className="h-5 w-5" /></span><div><small>Chế độ</small><strong>Chỉ xem</strong><span>Thay đổi do HR quản trị</span></div></article>
      </section>
      <section className="card data-card director-shifts-card"><div className="director-shifts-card-head"><div><span className="eyebrow">LỊCH CA THEO ĐƠN VỊ</span><h2>Lịch đang áp dụng</h2><p>Mỗi dòng là một cấu hình lịch ca theo phạm vi và thời gian hiệu lực.</p></div><span className="badge neutral">{activeSchedules.length} lịch</span></div>
        {loading ? <div className="loading-state">Đang tải dữ liệu ca/kíp…</div> : activeSchedules.length === 0 ? <div className="empty-state"><Clock3 className="h-8 w-8" /><strong>Chưa có lịch ca đang áp dụng</strong><p>HR cần cấu hình lịch ca trước khi nhân sự được phân lịch.</p></div> : <div className="table-wrap"><table><thead><tr><th>Đơn vị / phạm vi</th><th>Hiệu lực</th><th>Ngày làm việc</th><th>Ca áp dụng</th><th>Trạng thái</th></tr></thead><tbody>{activeSchedules.map((schedule) => {
          const node = organizationById.get(schedule.organizationNodeId);
          const workDays = schedule.days.filter((day) => day.dayType === 'WorkDay' && day.shiftVersionId);
          const shiftItems = Array.from(new Set(workDays.map((day) => day.shiftVersionId).filter((id): id is string => Boolean(id)))).map((id) => shiftByVersionId.get(id)).filter((item): item is NonNullable<typeof item> => Boolean(item));
          return <tr key={schedule.id}><td><strong>{node?.name ?? 'Đơn vị chưa đồng bộ'}</strong><small className="block text-slate-500">{node?.code ?? schedule.organizationNodeId}</small></td><td>{new Date(schedule.effectiveFrom).toLocaleDateString('vi-VN')} → {schedule.effectiveTo ? new Date(schedule.effectiveTo).toLocaleDateString('vi-VN') : 'Không thời hạn'}</td><td>{workDays.length}/7 ngày</td><td>{shiftItems.length === 0 ? 'Chưa có ca' : <div className="director-shift-chips">{shiftItems.map((item) => <span key={item.code}>{item.name} · {item.start.slice(0, 5)}–{item.end.slice(0, 5)}{item.overnight ? ' (+1)' : ''}</span>)}</div>}</td><td><StatusBadge status="Đang áp dụng" /></td></tr>;
        })}</tbody></table></div>}
      </section>
      <p className="director-shifts-footnote"><ShieldCheck className="h-4 w-4" /> Lịch được đọc từ API ca/kíp thật và chịu kiểm tra phạm vi ở backend. Màn hình này không hiển thị lịch cá nhân của Giám đốc.</p>
    </>}
  </main>;
}

export function DirectorPage({kind}:{kind:keyof typeof copy}){
  const [title,description]=copy[kind];
  if(kind==='dashboard')return <DirectorDashboardPage/>;
  if(kind==='attendance')return <DirectorAttendancePage/>;
  if(kind==='reports')return <ReportCenter initialReportCode="ATTENDANCE_MONTH" readOnly title="Trung tâm báo cáo Director" description="Chọn một loại báo cáo để xem dữ liệu tổng hợp theo đúng quyền Director."/>;
  if(kind==='escalations')return <DirectorEscalationsPage/>;
  if(kind==='organization')return <DirectorOrganizationPage/>;
  if(kind==='employees')return <DirectorEmployeesPage/>;
  if(kind==='ai-insights')return <AiAnalyticsCenter director/>;
  if(kind==='notifications')return <NotificationInbox title={title} description={description} audienceActor="Director"/>;
  if(kind==='profile')return <EmployeeProfilePage/>;
  if(kind==='shifts')return <DirectorShiftsPage/>;
  return <LiveDashboard role="director" title={title} description={description}/>;
}
