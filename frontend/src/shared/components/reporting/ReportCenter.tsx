import { useEffect, useMemo, useState } from 'react';
import {
  BarChart3,
  CheckCircle2,
  Clock3,
  Download,
  FileSpreadsheet,
  Filter,
  RefreshCw,
  ShieldCheck,
  Table2,
  UsersRound,
  WalletCards,
  X,
} from 'lucide-react';
import { toast } from 'sonner';
import { hrmApi, type ReportDefinitionSummary, type ReportRunResult } from '@/core/api/hrm-api';

type ReportFilters = { dateRange?: boolean; maxDays?: number; finalizedOnly?: boolean };

const reportPresentation: Record<string, { icon: typeof BarChart3; tone: string; description: string }> = {
  EMPLOYEE_LIST: { icon: UsersRound, tone: 'blue', description: 'Danh sách hồ sơ nhân viên trong phạm vi được phép xem.' },
  ATTENDANCE_MONTH: { icon: Clock3, tone: 'indigo', description: 'Ngày công, kết quả chấm công và các phút đi muộn/về sớm.' },
  LEAVE_REQUESTS: { icon: Table2, tone: 'emerald', description: 'Các yêu cầu nghỉ phép và trạng thái xử lý theo thời gian.' },
  OVERTIME_REQUESTS: { icon: Clock3, tone: 'amber', description: 'Các yêu cầu tăng ca, số giờ và trạng thái phê duyệt.' },
  PAYROLL_SUMMARY: { icon: BarChart3, tone: 'violet', description: 'Tổng hợp các kỳ lương đã hoàn tất, chỉ dành cho dữ liệu đã chốt.' },
  PAYROLL_DETAIL: { icon: WalletCards, tone: 'rose', description: 'Chi tiết thực lĩnh theo nhân viên của kỳ lương đã hoàn tất.' },
};

const statusLabels: Record<string, string> = {
  '0': 'Đã gửi', '1': 'Cần bổ sung', '2': 'Đã duyệt', '3': 'Từ chối',
  Draft: 'Bản nháp', Submitted: 'Đã gửi', ManagerApproved: 'Quản lý đã duyệt', Approved: 'Đã duyệt',
  Rejected: 'Từ chối', InformationRequired: 'Cần bổ sung', Cancelled: 'Đã hủy', Finalized: 'Đã chốt',
};

function parseFilters(value?: string): ReportFilters {
  if (!value) return {};
  try { return JSON.parse(value) as ReportFilters; } catch { return {}; }
}

function formatValue(header: string, value: unknown) {
  if (value === null || value === undefined || value === '') return '—';
  if (header.toLowerCase().includes('trạng thái')) return statusLabels[String(value)] ?? String(value);
  if (header.toLowerCase() === 'năm') return String(value);
  if (typeof value === 'number') return value.toLocaleString('vi-VN');
  return String(value);
}

function sensitivityLabel(value?: string) { return value === 'Restricted' ? 'Dữ liệu hạn chế' : 'Theo phạm vi quyền'; }

export function ReportCenter({ initialReportCode, readOnly = false, singleReport = false, title = 'Trung tâm báo cáo HR', description = 'Chọn một báo cáo đã được công bố, kiểm tra phạm vi quyền rồi chạy trực tiếp trên dữ liệu hệ thống.' }: { initialReportCode?: string; readOnly?: boolean; singleReport?: boolean; title?: string; description?: string }) {
  const [catalog, setCatalog] = useState<ReportDefinitionSummary[]>([]);
  const [code, setCode] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [format, setFormat] = useState<'CSV' | 'XLSX'>('XLSX');
  const [run, setRun] = useState<ReportRunResult | null>(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = async () => {
    setLoading(true); setError('');
    try {
      const result = await hrmApi.reports();
      setCatalog(result.items);
      setCode(current => initialReportCode && result.items.some(item => item.code === initialReportCode) ? initialReportCode : result.items.some(item => item.code === current) ? current : result.items[0]?.code ?? '');
    } catch (e) { setError(e instanceof Error ? e.message : 'Không tải được danh mục báo cáo'); }
    finally { setLoading(false); }
  };

  useEffect(() => { void load(); }, []);

  const selected = useMemo(() => catalog.find(item => item.code === code), [catalog, code]);
  const visibleCatalog = useMemo(() => singleReport && initialReportCode ? catalog.filter(item => item.code === initialReportCode) : catalog, [catalog, initialReportCode, singleReport]);
  const filters = useMemo(() => parseFilters(selected?.filtersJson), [selected]);
  const presentation = reportPresentation[code] ?? { icon: FileSpreadsheet, tone: 'slate', description: 'Báo cáo cố định từ dữ liệu hệ thống.' };
  const SelectedIcon = presentation.icon;

  const resetFilters = () => { setFrom(''); setTo(''); setFormat('XLSX'); setRun(null); setError(''); };

  const execute = async () => {
    if (!code) return;
    setBusy(true); setError('');
    try { setRun(await hrmApi.runReport(code, from || null, to || null)); toast.success('Đã tạo báo cáo từ dữ liệu hệ thống.'); }
    catch (e) { const message = e instanceof Error ? e.message : 'Không chạy được báo cáo'; setError(message); toast.error(message); }
    finally { setBusy(false); }
  };

  const exportFile = async () => {
    if (!run) return;
    setBusy(true);
    try {
      const meta = await hrmApi.createReportExport(run.id, format);
      const blob = await hrmApi.downloadReportExport(meta.id);
      const url = URL.createObjectURL(blob); const link = document.createElement('a');
      link.href = url; link.download = meta.fileName; link.click(); URL.revokeObjectURL(url);
      toast.success('Đã tải file báo cáo. File chỉ được tải một lần.');
    } catch (e) { toast.error(e instanceof Error ? e.message : 'Không xuất được báo cáo'); }
    finally { setBusy(false); }
  };

  const headers = run ? Array.from(new Set(run.rows.slice(0, 100).flatMap(row => Object.keys(row)))) : [];

  return (
    <main className="page report-center">
      <header className="page-header report-hero">
        <div><span className="eyebrow">REPORT CENTER · DỮ LIỆU THẬT</span><h1>{title}</h1><p>{description}</p></div>
        <button className="btn secondary" onClick={() => void load()} disabled={loading || busy}><RefreshCw /> {loading ? 'Đang tải...' : 'Làm mới danh mục'}</button>
      </header>

      <section className="report-kpis" aria-label="Tổng quan báo cáo">
        <div className="report-kpi-card"><span className="report-kpi-icon blue"><FileSpreadsheet /></span><span className="report-kpi-label">Báo cáo khả dụng</span><strong>{singleReport ? 1 : catalog.length}</strong><small>{singleReport ? 'Báo cáo của màn hình này' : 'Được cấp theo quyền hiện tại'}</small></div>
        <div className="report-kpi-card"><span className="report-kpi-icon indigo"><SelectedIcon /></span><span className="report-kpi-label">Báo cáo đang chọn</span><strong className="report-kpi-title">{selected?.name ?? 'Chưa chọn'}</strong><small>{selected ? sensitivityLabel(selected.sensitivity) : 'Chọn báo cáo để xem chi tiết'}</small></div>
        <div className="report-kpi-card"><span className="report-kpi-icon emerald"><CheckCircle2 /></span><span className="report-kpi-label">Kết quả gần nhất</span><strong>{run ? run.rowCount.toLocaleString('vi-VN') : '—'}</strong><small>{run ? 'Dòng dữ liệu trong lần chạy này' : 'Chưa chạy báo cáo'}</small></div>
        <div className="report-kpi-card"><span className="report-kpi-icon violet"><ShieldCheck /></span><span className="report-kpi-label">Nguyên tắc dữ liệu</span><strong className="report-kpi-title">Theo quyền</strong><small>Không dùng dữ liệu minh họa</small></div>
      </section>

      {error && <div className="inline-alert danger report-alert"><span>{error}</span><button className="btn ghost" onClick={() => void load()} disabled={busy}><RefreshCw /> Thử lại</button></div>}

      <section className={`report-layout ${singleReport ? 'single-report' : ''}`}>
        {!singleReport && <div className="card report-catalog-card">
          <div className="card-head report-section-head"><div><span className="eyebrow">DANH MỤC</span><h2>Chọn loại báo cáo</h2><p>Danh sách này được trả về từ API theo quyền của tài khoản hiện tại.</p></div><span className="report-count">{catalog.length} loại</span></div>
          <div className="report-catalog-list">
            {loading && <div className="report-loading">Đang tải danh mục báo cáo...</div>}
            {!loading && catalog.length === 0 && <div className="empty-state-box"><h2>Chưa có báo cáo khả dụng</h2><p>Tài khoản hiện tại chưa được cấp quyền xem báo cáo.</p></div>}
            {!loading && visibleCatalog.map(item => {
              const meta = reportPresentation[item.code] ?? reportPresentation.EMPLOYEE_LIST; const Icon = meta.icon; const itemFilters = parseFilters(item.filtersJson);
              return <button key={item.id} className={`report-catalog-item ${item.code === code ? 'selected' : ''}`} onClick={() => { setCode(item.code); setRun(null); setError(''); }}><span className={`report-catalog-icon ${meta.tone}`}><Icon /></span><span className="report-catalog-copy"><strong>{item.name}</strong><small>{meta.description}</small><em>{item.sourceOwner} · v{item.definitionVersion} · {itemFilters.dateRange ? 'Có lọc ngày' : 'Theo kỳ đã chốt'}</em></span><span className="report-catalog-arrow">›</span></button>;
            })}
          </div>
        </div>}

        <div className="card report-query-card">
          <div className="report-query-heading"><span className="report-query-icon"><Filter /></span><div><span className="eyebrow">BỘ LỌC & THỰC THI</span><h2>{selected?.name ?? 'Chưa chọn báo cáo'}</h2><p>{presentation.description}</p></div></div>
          <div className="report-security-note"><ShieldCheck /><span><strong>{sensitivityLabel(selected?.sensitivity)}</strong><small>Phạm vi dữ liệu được kiểm tra ở backend trước khi tổng hợp.</small></span></div>
          <div className="report-filter-grid">
            {filters.dateRange ? <><label className="field"><span>Từ ngày</span><input lang="vi-VN" type="date" value={from} onChange={e => setFrom(e.target.value)} /></label><label className="field"><span>Đến ngày</span><input lang="vi-VN" type="date" value={to} onChange={e => setTo(e.target.value)} /></label></> : <div className="report-filter-hint"><CheckCircle2 /><span><strong>Không cần lọc ngày</strong><small>{filters.finalizedOnly ? 'Báo cáo chỉ lấy kỳ lương đã chốt.' : 'Báo cáo lấy dữ liệu hiện hành theo phạm vi quyền.'}</small></span></div>}
            {!readOnly && <label className="field"><span>Định dạng xuất</span><select value={format} onChange={e => setFormat(e.target.value as 'CSV' | 'XLSX')}><option value="XLSX">Excel (XLSX)</option><option value="CSV">CSV</option></select></label>}
          </div>
          {filters.dateRange && <small className="report-filter-limit">Khoảng ngày tối đa {filters.maxDays ?? 366} ngày.</small>}
          <div className="report-query-actions"><button className="btn ghost" onClick={resetFilters} disabled={busy}><X /> Xóa bộ lọc</button><button className="btn primary" disabled={busy || !code} onClick={() => void execute()}><FileSpreadsheet />{busy ? 'Đang xử lý...' : 'Chạy báo cáo'}</button></div>
        </div>
      </section>

      {run && <section className="card report-results-card"><div className="card-head report-results-head"><div><span className="eyebrow">KẾT QUẢ TRUY VẤN</span><h2>{run.name}</h2><p>Định nghĩa v{run.definitionVersion} · {run.rowCount.toLocaleString('vi-VN')} dòng · dữ liệu đến {new Date(run.sourceAsOf).toLocaleString('vi-VN')}</p></div>{!readOnly && <button className="btn primary" disabled={busy} onClick={() => void exportFile()}><Download /> Xuất {format}</button>}</div><div className="report-result-meta"><span><strong>Phạm vi:</strong> {run.scope}</span><span><strong>Trạng thái:</strong> {statusLabels[run.status] ?? run.status}</span><span><strong>Hiển thị:</strong> {Math.min(run.rows.length, 100).toLocaleString('vi-VN')} dòng đầu</span></div>{singleReport && code === 'ATTENDANCE_MONTH' && <div className="report-privacy-note"><ShieldCheck /><span>Báo cáo Director được tổng hợp theo ngày, nên không hiển thị tên nhân viên hoặc dữ liệu cá nhân.</span></div>}{run.rows.length === 0 ? <div className="empty-state-box"><h2>Không có dữ liệu phù hợp</h2><p>Hãy đổi khoảng ngày hoặc kiểm tra dữ liệu nguồn.</p></div> : <div className="table-wrap report-table-wrap"><table><thead><tr>{headers.map(header => <th key={header}>{header}</th>)}</tr></thead><tbody>{run.rows.slice(0, 100).map((row, index) => <tr key={index}>{headers.map(header => <td key={header}>{formatValue(header, row[header])}</td>)}</tr>)}</tbody></table></div>}</section>}
    </main>
  );
}
