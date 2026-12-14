import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import {
  ShieldCheck,
  Plus,
  Search,
  Code2,
  FileCheck2,
  Check,
  ChevronRight,
  CalendarRange,
  Clock,
  Sparkles,
  GitBranch,
  Play,
  History,
  Info,
  AlertTriangle,
  ArrowRight,
  GitCompareArrows,
  BookOpen,
  Layers,
  X,
} from 'lucide-react';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { isApiMode } from '@/core/api/config';
import { usePolicies } from '@/core/api/hooks';

/* ---- Mock Data ---- */
const POLICY_CATALOG = [
  {
    id: 'POL-WORK-03',
    name: 'Lịch làm việc & Chấm công',
    description: 'Định nghĩa ca làm việc, ngưỡng đi muộn, giờ vào/ra và quy tắc ngoại lệ tự động.',
    status: 'Active',
    version: 'v3.2',
    category: 'Chấm công',
    effectiveDate: '01/07/2026',
    scope: 'Toàn công ty',
    icon: Clock,
    accent: '#1e3a8a',
    iconBg: '#eef2ff',
    cardAccent: '#1e3a8a',
  },
  {
    id: 'POL-LEAVE-04',
    name: 'Quyền lợi nghỉ phép',
    description: 'Quy định số ngày phép năm, phép đặc biệt, chính sách tích lũy và giới hạn chuyển kỳ.',
    status: 'Active',
    version: 'v4.1',
    category: 'Nghỉ phép',
    effectiveDate: '01/01/2026',
    scope: 'Toàn công ty',
    icon: CalendarRange,
    accent: '#059669',
    iconBg: '#f0fdf4',
    cardAccent: '#059669',
  },
  {
    id: 'POL-PAY-02',
    name: 'Payroll & Overtime Parameters',
    description: 'Tham số tính lương, hệ số làm thêm giờ, quy định khấu trừ và mức trần tăng ca hàng tháng.',
    status: 'Draft',
    version: 'v2.0-draft',
    category: 'Tính lương',
    effectiveDate: '01/08/2026 (dự kiến)',
    scope: 'Toàn công ty',
    icon: Layers,
    accent: '#d97706',
    iconBg: '#fffbeb',
    cardAccent: '#d97706',
  },
];

const FORMULA_CATALOG = [
  { id: 'FORM-DEMO-03', name: 'Lương thực nhận', status: 'Validated', expr: 'base_salary + allowances + bonuses - deductions' },
  { id: 'FORM-DEMO-02', name: 'Phụ cấp tổng hợp', status: 'Active', expr: 'meal_allowance + transport_allowance + phone_allowance' },
  { id: 'FORM-DEMO-01', name: 'Khấu trừ bắt buộc', status: 'Inactive', expr: 'bhxh + bhyt + bhtn + pit_advance' },
];

const REGISTERED_VARS = ['base_salary', 'worked_days', 'paid_leave_days', 'allowances', 'deductions', 'meal_allowance', 'transport_allowance', 'phone_allowance', 'bonuses', 'bhxh', 'bhyt', 'bhtn', 'pit_advance'];

/* ==========================================================================
   POLICY CATALOG PAGE  /manage/hr/policies
   ========================================================================== */
export function HrPolicyCatalogDesignedPage() {
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'Active' | 'Draft' | 'Inactive'>('all');
  const [createOpen, setCreateOpen] = useState(false);
  const [createType, setCreateType] = useState('Chấm công');
  const policiesQuery = usePolicies();
  const catalog = isApiMode
    ? (policiesQuery.data?.items ?? []).map((item) => ({ ...POLICY_CATALOG[0], id: item.id, name: item.name, status: item.status, effectiveDate: item.effectiveFrom ?? '', category: item.policyType }))
    : POLICY_CATALOG;

  const filtered = catalog.filter((p) => {
    const matchQ = !query || `${p.id} ${p.name} ${p.category}`.toLowerCase().includes(query.toLowerCase());
    const matchS = statusFilter === 'all' || p.status === statusFilter;
    return matchQ && matchS;
  });

  const activeCount = catalog.filter((p) => p.status === 'Active').length;
  const draftCount = catalog.filter((p) => p.status === 'Draft').length;

  return (
    <main className="pol-page">
      {/* Header */}
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            CẤU HÌNH POLICY · HR POLICY MANAGEMENT CENTER
          </div>
          <h1>Quản Lý Chính Sách Nghiệp Vụ HR</h1>
          <p>
            Định nghĩa, phê duyệt và kiểm soát phiên bản chính sách nền tảng cho chấm công, nghỉ phép và tính lương.
            Mọi thay đổi đều có audit trail bất biến.
          </p>
        </div>
        <div className="header-actions">
          <button
            className="pol-btn primary"
            onClick={() => navigate('/manage/hr/formulas/new')}
          >
            <Code2 className="w-4 h-4" />
            Tạo công thức
          </button>
          <button
            className="pol-btn success"
            onClick={() => setCreateOpen(true)}
          >
            <Plus className="w-4 h-4" />
            Tạo chính sách
          </button>
        </div>
      </header>

      {/* Metrics */}
      <section className="pol-metrics-grid">
        <article className="pol-metric-card" style={{ '--pol-accent': '#1e3a8a', '--pol-icon-bg': '#eef2ff' } as React.CSSProperties}>
          <div className="pol-metric-header">
            <span>Đang áp dụng</span>
            <div className="pol-metric-icon"><ShieldCheck className="w-5 h-5 text-blue-800" /></div>
          </div>
          <div className="pol-metric-value">{activeCount}</div>
          <div className="pol-metric-foot"><Check className="w-3.5 h-3.5 text-emerald-600" /> Phiên bản Active hiệu lực</div>
        </article>

        <article className="pol-metric-card" style={{ '--pol-accent': '#d97706', '--pol-icon-bg': '#fffbeb' } as React.CSSProperties}>
          <div className="pol-metric-header">
            <span>Bản nháp chờ duyệt</span>
            <div className="pol-metric-icon"><AlertTriangle className="w-5 h-5 text-amber-600" /></div>
          </div>
          <div className="pol-metric-value">{draftCount}</div>
          <div className="pol-metric-foot">Cần Validate trước khi Activate</div>
        </article>

        <article className="pol-metric-card" style={{ '--pol-accent': '#059669', '--pol-icon-bg': '#f0fdf4' } as React.CSSProperties}>
          <div className="pol-metric-header">
            <span>Phạm vi áp dụng</span>
            <div className="pol-metric-icon"><Layers className="w-5 h-5 text-emerald-600" /></div>
          </div>
          <div className="pol-metric-value">Toàn CT</div>
          <div className="pol-metric-foot">Tất cả phòng ban & khối</div>
        </article>

        <article className="pol-metric-card" style={{ '--pol-accent': '#6d28d9', '--pol-icon-bg': '#f5f3ff' } as React.CSSProperties}>
          <div className="pol-metric-header">
            <span>Kiểm soát phiên bản</span>
            <div className="pol-metric-icon"><GitBranch className="w-5 h-5 text-violet-700" /></div>
          </div>
          <div className="pol-metric-value">Audit</div>
          <div className="pol-metric-foot">Lưu vết mọi thay đổi bất biến</div>
        </article>
      </section>

      {/* Toolbar */}
      <section className="pol-toolbar">
        <div className="pol-search">
          <Search className="pol-search-icon w-4 h-4" />
          <input
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Tìm theo mã chính sách, tên hoặc danh mục..."
          />
        </div>
        <div className="pol-filter-pills">
          {(['all', 'Active', 'Draft', 'Inactive'] as const).map((s) => (
            <button
              key={s}
              className={`filter-pill ${statusFilter === s ? 'active' : ''}`}
              onClick={() => setStatusFilter(s)}
            >
              {s === 'all' ? 'Tất cả' : s}
              <span className="filter-count">
                {s === 'all' ? catalog.length : catalog.filter((p) => p.status === s).length}
              </span>
            </button>
          ))}
        </div>
      </section>

      {/* Policy Cards Grid */}
      <section className="pol-catalog-grid">
        {filtered.length === 0 ? (
          <div className="pol-empty">
            <BookOpen className="w-10 h-10 text-slate-300" />
            <p className="font-bold text-slate-600">Không tìm thấy chính sách phù hợp</p>
            <p className="text-sm text-slate-400">Thử xóa bộ lọc hoặc tạo chính sách mới.</p>
          </div>
        ) : (
          filtered.map((policy) => {
            const Icon = policy.icon;
            return (
              <article
                key={policy.id}
                className="pol-card"
                style={{ '--pol-card-accent': policy.cardAccent, '--pol-card-icon-bg': policy.iconBg } as React.CSSProperties}
                onClick={() => navigate(`/manage/hr/policies/${policy.id}`)}
              >
                <div className="pol-card-top">
                  <div className="pol-card-icon">
                    <Icon className="w-5 h-5" style={{ color: policy.accent }} />
                  </div>
                  <StatusBadge status={policy.status} />
                </div>

                <div>
                  <h3>{policy.name}</h3>
                  <code>{policy.id}</code>
                </div>

                <p className="text-sm text-slate-500 leading-relaxed">{policy.description}</p>

                <div className="pol-card-meta">
                  <div className="pol-card-meta-left">
                    <CalendarRange className="w-3.5 h-3.5" />
                    <span>Hiệu lực {policy.effectiveDate}</span>
                    <span className="mx-1 text-slate-300">·</span>
                    <span className="font-mono font-semibold text-indigo-700">{policy.version}</span>
                  </div>
                  <ChevronRight className="w-4 h-4 text-slate-400" />
                </div>
              </article>
            );
          })
        )}
      </section>

      {/* Formula Library Quick Access */}
      {!isApiMode && <section className="pol-editor-card">
        <div className="flex items-center justify-between">
          <div>
            <div className="eyebrow mb-1">THƯ VIỆN CÔNG THỨC</div>
            <h3 className="text-lg font-extrabold text-slate-900 m-0">Công thức tính lương có kiểm soát</h3>
            <p className="text-sm text-slate-500 mt-1">Biểu thức khai báo, không eval, không SQL, không mã tùy ý.</p>
          </div>
          <button className="pol-btn secondary text-xs" onClick={() => navigate('/manage/hr/formulas')}>
            Xem toàn bộ <ArrowRight className="w-3.5 h-3.5" />
          </button>
        </div>

        <div className="space-y-2">
          {FORMULA_CATALOG.map((f) => (
            <div
              key={f.id}
              className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 border border-slate-200 cursor-pointer hover:border-slate-300 hover:bg-white transition-all"
              onClick={() => navigate(`/manage/hr/formulas/${f.id}`)}
            >
              <div className="flex items-center gap-3">
                <div className="w-8 h-8 rounded-lg bg-indigo-50 flex items-center justify-center">
                  <Code2 className="w-4 h-4 text-indigo-700" />
                </div>
                <div>
                  <strong className="block text-sm text-slate-900">{f.name}</strong>
                  <code className="text-xs text-slate-500 font-mono">{f.id}</code>
                </div>
              </div>
              <div className="flex items-center gap-3">
                <StatusBadge status={f.status} />
                <ChevronRight className="w-4 h-4 text-slate-400" />
              </div>
            </div>
          ))}
        </div>
      </section>}
      {createOpen && <div className="modal-backdrop" role="presentation" onClick={() => setCreateOpen(false)}><div className="modal pol-create-modal" role="dialog" aria-modal="true" onClick={(event) => event.stopPropagation()}><div className="modal-head"><div><span className="eyebrow">NEW POLICY DRAFT</span><h2>Tạo chính sách</h2></div><button className="icon-btn" aria-label="Đóng" onClick={() => setCreateOpen(false)}><X/></button></div><label className="field">Mã chính sách<input placeholder="POL-WORK-04"/></label><label className="field">Tên chính sách<input placeholder="Ví dụ: Quy định ngày công 2026"/></label><div className="form-grid"><label className="field">Loại<select value={createType} onChange={event=>setCreateType(event.target.value)}><option>Chấm công</option><option>Nghỉ phép</option><option>Tính lương</option><option>Tăng ca</option></select></label><label className="field">Phạm vi<select><option>Toàn công ty</option><option>Theo phòng ban</option></select></label></div><div className="form-grid"><label className="field">Hiệu lực từ<input type="date"/></label><label className="field">Hiệu lực đến<input type="date"/></label></div><div className="pol-policy-parameters"><div className="eyebrow">THAM SỐ CUNG CẤP CHO CÔNG THỨC</div>{createType==='Chấm công'&&<div className="form-grid"><label className="field">Ngày công chuẩn/tháng<input type="number" defaultValue="26" min="1"/></label><label className="field">Giờ làm chuẩn/ngày<input type="number" defaultValue="8" min="1"/></label><label className="field">Ngưỡng đi trễ (phút)<input type="number" defaultValue="5" min="0"/></label><label className="field">Làm tròn giờ (phút)<input type="number" defaultValue="15" min="1"/></label></div>}{createType==='Nghỉ phép'&&<div className="form-grid"><label className="field">Ngày phép/năm<input type="number" defaultValue="12" min="0"/></label><label className="field">Tối đa mỗi lần nghỉ<input type="number" defaultValue="10" min="1"/></label></div>}{createType==='Tăng ca'&&<div className="form-grid"><label className="field">Hệ số ngày thường<input type="number" defaultValue="1.5" step="0.1"/></label><label className="field">Hệ số cuối tuần<input type="number" defaultValue="2" step="0.1"/></label><label className="field">Hệ số ngày lễ<input type="number" defaultValue="3" step="0.1"/></label></div>}{createType==='Tính lương'&&<><label className="field">Công thức chính<textarea rows={3} defaultValue="luong_co_ban / ngay_cong_chuan * ngay_cong_thuc_te + gio_tang_ca * he_so_tang_ca + phu_cap - khau_tru"/></label><div className="token-list">{['luong_co_ban','ngay_cong_chuan','ngay_cong_thuc_te','gio_tang_ca','he_so_tang_ca','phu_cap','khau_tru'].map(token=><code key={token}>{token}</code>)}</div></>}</div><div className="modal-actions"><button className="btn secondary" onClick={() => setCreateOpen(false)}>Hủy</button><button className="btn primary" onClick={() => { setCreateOpen(false); toast.success('Đã tạo bản nháp chính sách'); }}>Lưu bản nháp</button></div></div></div>}
    </main>
  );
}

/* Keep legacy export for backward compat */
export const HrPolicyCatalogPage = HrPolicyCatalogDesignedPage;

/* ==========================================================================
   POLICY EDITOR PAGE  /manage/hr/policies/:policyId[/edit|/validate]
   ========================================================================== */
export function HrPolicyEditorPage() {
  const { policyId = 'POL-PAY-02' } = useParams();
  const navigate = useNavigate();
  const policiesQuery = usePolicies();
  const [validated, setValidated] = useState(false);
  const [active, setActive] = useState(false);

  const apiPolicy = policiesQuery.data?.items.find((p) => p.id === policyId);
  const policy = isApiMode
    ? (apiPolicy ? { ...POLICY_CATALOG[0], id: apiPolicy.id, name: apiPolicy.code, description: '', status: apiPolicy.status, version: 'database', effectiveDate: apiPolicy.effectiveFrom } : undefined)
    : POLICY_CATALOG.find((p) => p.id === policyId) ?? POLICY_CATALOG[2];
  if (isApiMode && policiesQuery.isLoading) return <main className="page"><div className="state"><h1>Đang tải chính sách…</h1></div></main>;
  if (isApiMode && !policy) return <main className="page"><div className="state"><h1>Chưa có dữ liệu chính sách</h1><p>Không tìm thấy chính sách này trong cơ sở dữ liệu.</p><button className="btn secondary" onClick={() => navigate('/manage/hr/policies')}>Quay lại danh mục</button></div></main>;
  const currentStatus = active ? 'Active' : validated ? 'Validated' : 'Draft';
  const resolvedPolicy = policy!;

  const handleActivate = () => {
    setActive(true);
    toast.success(`Đã kích hoạt chính sách ${policyId}`);
  };

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">POLICY EDITOR · {policyId}</div>
          <h1>Chỉnh sửa & Phê duyệt Chính sách</h1>
          <p>Phiên bản Active bất biến — mọi chỉnh sửa sẽ tạo Draft mới cần qua Validate trước khi Activate.</p>
        </div>
        <div className="header-actions">
          <button className="pol-btn secondary text-xs" onClick={() => navigate('/manage/hr/policies')}>
            <ArrowRight className="w-4 h-4 rotate-180" /> Quay lại danh mục
          </button>
          <button className="pol-btn secondary text-xs" onClick={() => navigate(`/manage/hr/policies/${policyId}/history`)}>
            <History className="w-4 h-4" /> Lịch sử phiên bản
          </button>
          <StatusBadge status={currentStatus} />
        </div>
      </header>

      <div className="pol-editor-grid">
        {/* Main Form */}
        <article className="pol-editor-card">
          <div>
            <h3 className="font-extrabold text-slate-900 text-lg m-0">Nội dung chính sách</h3>
            <p className="text-sm text-slate-500 mt-1">Cấu hình các tham số nền tảng cho phiên bản mới.</p>
          </div>

          <div className="pol-form-grid">
            <div className="pol-field">
              <label>Tên phiên bản</label>
              <input defaultValue={`${resolvedPolicy.name} 2026.08`} />
            </div>
            <div className="pol-field">
              <label>Mã chính sách</label>
              <input value={policyId} readOnly style={{ background: '#f1f5f9', color: '#64748b' }} />
            </div>
            <div className="pol-field">
              <label>Hiệu lực từ ngày</label>
              <input type="date" defaultValue="2026-08-01" />
            </div>
            <div className="pol-field">
              <label>Phạm vi áp dụng</label>
              <select defaultValue="company">
                <option value="company">Toàn công ty</option>
                <option value="department">Theo phòng ban</option>
                <option value="group">Theo nhóm nhân sự</option>
              </select>
            </div>
            <div className="pol-field full">
              <label>Mô tả chính sách</label>
              <textarea rows={3} defaultValue={resolvedPolicy.description} />
            </div>
            <div className="pol-field">
              <label>Trạng thái hiện tại</label>
              <input value={currentStatus} readOnly style={{ background: '#f1f5f9', color: '#64748b', fontWeight: 700 }} />
            </div>
            <div className="pol-field">
              <label>Phiên bản</label>
              <input value={active ? resolvedPolicy.version : `${resolvedPolicy.version}-draft`} readOnly style={{ background: '#f1f5f9', color: '#64748b' }} />
            </div>
          </div>

          {/* Info notice */}
          <div className="p-4 rounded-xl bg-sky-50 border border-sky-200 flex items-start gap-3">
            <Info className="w-5 h-5 text-sky-600 flex-shrink-0 mt-0.5" />
            <div>
              <strong className="text-xs font-bold text-sky-900 uppercase block">Quy trình phê duyệt</strong>
              <p className="text-xs text-sky-800 mt-0.5 leading-relaxed">
                Lưu Draft → Validate (kiểm tra ownership) → Activate. Phiên bản Active không thể chỉnh sửa trực tiếp.
              </p>
            </div>
          </div>

          <div className="pol-action-bar">
            <button className="pol-btn secondary" onClick={() => toast.success('Đã lưu bản nháp')}>
              Lưu Draft
            </button>
            <button
              className="pol-btn secondary"
              disabled={validated}
              onClick={() => { setValidated(true); toast.success('Đã validate chính sách'); }}
            >
              <FileCheck2 className="w-4 h-4" />
              Validate
            </button>
            <button
              className="pol-btn success"
              disabled={!validated || active}
              onClick={handleActivate}
            >
              <Check className="w-4 h-4" />
              {active ? 'Đã Activate' : 'Activate ngay'}
            </button>
          </div>
        </article>

        {/* Right Side: Ownership + Quick Nav */}
        <aside className="flex flex-col gap-4">
          {/* Ownership Card */}
          <div className="pol-side-card">
            <div>
              <div className="eyebrow mb-1">KIỂM TRA OWNERSHIP</div>
              <h3 className="font-extrabold text-slate-900 text-base m-0">Không trùng nguồn sở hữu</h3>
              <p className="text-xs text-slate-500 mt-1">Policy không được định nghĩa lại fields đã thuộc nguồn khác.</p>
            </div>
            <div className="pol-ownership-list">
              {[
                'Attendance fields thuộc module chấm công',
                'Leave balance thuộc module nghỉ phép',
                'Payroll params không ghi đè Leave rules',
                'Formula variables đã đăng ký đúng scope',
              ].map((item, i) => (
                <div key={i} className="pol-ownership-row">
                  <div className="pol-check-icon"><Check className="w-3 h-3" /></div>
                  <span>{item}</span>
                </div>
              ))}
            </div>
            <StatusBadge status={validated ? 'Đã xác thực' : 'Chờ xác thực'} />
          </div>

          {/* Policy Nav Quick Links */}
          <div className="pol-side-card">
            <div className="eyebrow">ĐIỀU HƯỚNG NHANH</div>
            {[
              { label: 'Lịch sử phiên bản', path: `/manage/hr/policies/${policyId}/history`, icon: History },
              { label: 'So sánh công thức', path: `/manage/hr/formulas/${policyId}/compare`, icon: GitCompareArrows },
              { label: 'Mô phỏng tính toán', path: `/manage/hr/formulas/FORM-DEMO-03/simulate`, icon: Play },
            ].map(({ label, path, icon: Icon }) => (
              <button
                key={label}
                className="w-full flex items-center justify-between p-3 rounded-xl bg-slate-50 border border-slate-200 hover:bg-white hover:border-slate-300 transition-all text-sm font-semibold text-slate-700"
                onClick={() => navigate(path)}
              >
                <div className="flex items-center gap-2">
                  <Icon className="w-4 h-4 text-indigo-600" />
                  {label}
                </div>
                <ChevronRight className="w-4 h-4 text-slate-400" />
              </button>
            ))}
          </div>
        </aside>
      </div>
    </main>
  );
}

/* ==========================================================================
   POLICY HISTORY PAGE  /manage/hr/policies/:policyId/history
   ========================================================================== */
export function HrPolicyHistoryPage() {
  const { policyId = 'POL-WORK-03' } = useParams();
  const navigate = useNavigate();

  const versions = [
    { ver: 'v3.2', status: 'Active', period: '01/07/2026 → hiện tại', note: 'Cập nhật ngưỡng đi muộn và quy tắc ngoại lệ ca đêm', isActive: true },
    { ver: 'v3.1', status: 'Inactive', period: '01/04/2026 → 30/06/2026', note: 'Bổ sung ca hỗ trợ cuối tuần và hệ số tăng ca ngày lễ', isActive: false },
    { ver: 'v3.0', status: 'Inactive', period: '01/01/2026 → 31/03/2026', note: 'Phiên bản đầu năm 2026 — thêm GPS & Wi-Fi verify', isActive: false },
    { ver: 'v2.1', status: 'Archived', period: '01/07/2025 → 31/12/2025', note: 'Cập nhật policy theo Bộ luật Lao động sửa đổi 2025', isActive: false },
  ];

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">VERSION HISTORY · {policyId}</div>
          <h1>Lịch Sử Phiên Bản Chính Sách</h1>
          <p>Mọi phiên bản đã Activate đều được lưu bất biến. Không thể xóa hay chỉnh sửa phiên bản lịch sử.</p>
        </div>
        <button className="pol-btn secondary text-xs" onClick={() => navigate(`/manage/hr/policies/${policyId}`)}>
          ← Quay về chỉnh sửa
        </button>
      </header>

      <div className="pol-editor-grid">
        <div className="pol-editor-card">
          <div>
            <div className="eyebrow mb-1">AUDIT TRAIL BẤT BIẾN</div>
            <h3 className="font-extrabold text-slate-900 text-lg m-0">Chuỗi phiên bản chính sách</h3>
            <p className="text-sm text-slate-500 mt-1">Phiên bản Active luôn duy nhất; các phiên bản cũ chuyển sang Inactive tự động.</p>
          </div>

          <div className="pol-timeline">
            {versions.map((v) => (
              <div key={v.ver} className={`pol-timeline-item ${v.isActive ? 'active' : ''}`}>
                <div className="pol-timeline-card">
                  <div>
                    <div className="flex items-center gap-2 mb-1">
                      <span className="font-mono font-extrabold text-slate-900">{v.ver}</span>
                      <StatusBadge status={v.status} />
                    </div>
                    <p className="text-xs text-slate-500 m-0">{v.period}</p>
                    <p className="text-xs text-slate-600 mt-1">{v.note}</p>
                  </div>
                  {v.isActive && (
                    <span className="text-xs font-bold text-indigo-700 bg-indigo-50 border border-indigo-200 px-2.5 py-1 rounded-full whitespace-nowrap">
                      Đang hiệu lực
                    </span>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>

        <aside className="pol-side-card">
          <div className="eyebrow mb-1">THÔNG TIN CHÍNH SÁCH</div>
          {[
            ['Mã chính sách', policyId],
            ['Phiên bản hiện tại', 'v3.2'],
            ['Loại chính sách', 'Lịch làm việc & Chấm công'],
            ['Phạm vi', 'Toàn công ty'],
            ['Tổng phiên bản', `${versions.length} phiên bản`],
          ].map(([label, value]) => (
            <div key={label} className="flex justify-between py-2 border-b border-slate-100 text-sm last:border-0">
              <span className="text-slate-500">{label}</span>
              <strong className="text-slate-900">{value}</strong>
            </div>
          ))}
        </aside>
      </div>
    </main>
  );
}

/* ==========================================================================
   FORMULA LIBRARY PAGE  /manage/hr/formulas
   ========================================================================== */
export function HrFormulaLibraryPage() {
  const navigate = useNavigate();

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            THƯ VIỆN CÔNG THỨC · CONTROLLED FORMULA LIBRARY
          </div>
          <h1>Quản Lý Công Thức Tính Lương</h1>
          <p>Biểu thức khai báo có kiểm soát — không eval, không SQL, không mã tùy ý. Mọi biến phải đăng ký trước.</p>
        </div>
        <button className="pol-btn primary" onClick={() => navigate('/manage/hr/formulas/new')}>
          <Plus className="w-4 h-4" />
          Tạo công thức mới
        </button>
      </header>

      <section className="pol-catalog-grid">
        {FORMULA_CATALOG.map((f) => (
          <article
            key={f.id}
            className="pol-card"
            style={{ '--pol-card-accent': '#6d28d9', '--pol-card-icon-bg': '#f5f3ff' } as React.CSSProperties}
            onClick={() => navigate(`/manage/hr/formulas/${f.id}`)}
          >
            <div className="pol-card-top">
              <div className="pol-card-icon">
                <Code2 className="w-5 h-5 text-violet-700" />
              </div>
              <StatusBadge status={f.status} />
            </div>

            <div>
              <h3>{f.name}</h3>
              <code>{f.id}</code>
            </div>

            <code className="text-xs font-mono text-slate-500 bg-slate-50 border border-slate-200 rounded-lg p-2 block leading-relaxed">
              {f.expr}
            </code>

            <div className="pol-card-meta">
              <div className="pol-card-meta-left">
                <GitBranch className="w-3.5 h-3.5" />
                <span>Biểu thức khai báo</span>
              </div>
              <ChevronRight className="w-4 h-4 text-slate-400" />
            </div>
          </article>
        ))}
      </section>

      {/* Registered Variables */}
      <div className="pol-editor-card">
        <div>
          <div className="eyebrow mb-1">BIẾN ĐĂNG KÝ HỢP LỆ</div>
          <h3 className="font-extrabold text-slate-900 text-base m-0">Registered Variables</h3>
          <p className="text-xs text-slate-500 mt-1">Chỉ các biến dưới đây được phép sử dụng trong biểu thức công thức.</p>
        </div>
        <div className="pol-token-list">
          {REGISTERED_VARS.map((v) => (
            <span key={v} className="pol-token">{v}</span>
          ))}
        </div>
        <div className="p-4 rounded-xl bg-amber-50 border border-amber-200 flex items-start gap-3">
          <AlertTriangle className="w-5 h-5 text-amber-600 flex-shrink-0 mt-0.5" />
          <div>
            <strong className="text-xs font-bold text-amber-900 uppercase block">Giới hạn bảo mật</strong>
            <p className="text-xs text-amber-800 mt-0.5 leading-relaxed">
              Không cho phép: eval, script, fetch, SQL, vòng lặp, object member access, hoặc bất kỳ thao tác I/O nào.
            </p>
          </div>
        </div>
      </div>
    </main>
  );
}

/* ==========================================================================
   FORMULA BUILDER PAGE  /manage/hr/formulas/new  |  /:formulaId
   ========================================================================== */
export function HrFormulaBuilderPage() {
  const { formulaId } = useParams();
  const isNew = !formulaId || formulaId === 'new';
  const existing = FORMULA_CATALOG.find((f) => f.id === formulaId);

  const [expression, setExpression] = useState(existing?.expr ?? 'base_salary + allowances - deductions');
  const [name, setName] = useState(existing?.name ?? '');
  const [validated, setValidated] = useState(false);

  const unsafe = /eval|script|fetch|select|drop|[{};]|\bwindow\b|\bdocument\b/i.test(expression);
  const usedVars = REGISTERED_VARS.filter((v) => expression.includes(v));

  const insertVar = (v: string) => {
    setExpression((e) => e + (e.endsWith(' ') ? '' : ' ') + v);
    setValidated(false);
  };

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">FORMULA {isNew ? 'BUILDER' : 'EDITOR'} · {formulaId ?? 'MỚI'}</div>
          <h1>{isNew ? 'Tạo Công Thức Mới' : `Chỉnh sửa: ${existing?.name}`}</h1>
          <p>Biểu thức khai báo an toàn — chỉ phép toán số học và biến đã đăng ký. AST-validated trước khi lưu.</p>
        </div>
      </header>

      <div className="pol-editor-grid">
        <article className="pol-editor-card">
          <div className="pol-form-grid">
            <div className="pol-field full">
              <label>Tên công thức</label>
              <input value={name} onChange={(e) => { setName(e.target.value); setValidated(false); }} placeholder="VD: Lương thực nhận tháng..." />
            </div>
            <div className="pol-field full">
              <label>Biểu thức (Expression)</label>
              <textarea
                rows={5}
                value={expression}
                onChange={(e) => { setExpression(e.target.value); setValidated(false); }}
                style={{ fontFamily: 'ui-monospace, monospace', fontSize: '0.875rem', ...(unsafe ? { borderColor: '#ef4444', background: '#fef2f2' } : {}) }}
                placeholder="VD: base_salary + allowances - deductions"
                aria-invalid={unsafe}
              />
              {unsafe && (
                <span className="text-xs text-red-600 font-semibold flex items-center gap-1 mt-1">
                  <AlertTriangle className="w-3.5 h-3.5" /> Biểu thức chứa cú pháp không được phép.
                </span>
              )}
              {!unsafe && validated && (
                <span className="text-xs text-emerald-600 font-semibold flex items-center gap-1 mt-1">
                  <Check className="w-3.5 h-3.5" /> Biểu thức hợp lệ — AST đã xác thực.
                </span>
              )}
            </div>

            {usedVars.length > 0 && (
              <div className="pol-field full">
                <label>Biến đang sử dụng</label>
                <div className="pol-token-list">
                  {usedVars.map((v) => (
                    <span key={v} className="pol-token" style={{ background: '#dcfce7', color: '#166534', borderColor: '#86efac' }}>{v}</span>
                  ))}
                </div>
              </div>
            )}
          </div>

          <div className="pol-action-bar">
            <button
              className="pol-btn secondary"
              disabled={unsafe || !expression.trim()}
              onClick={() => { setValidated(true); toast.success('AST đã validate thành công'); }}
            >
              <FileCheck2 className="w-4 h-4" />
              Validate Expression
            </button>
            <button
              className="pol-btn primary"
              disabled={unsafe || !validated || !name.trim()}
              onClick={() => toast.success(`Đã lưu công thức "${name}"`)}
            >
              <Check className="w-4 h-4" />
              Lưu công thức
            </button>
          </div>
        </article>

        {/* Variable Palette */}
        <aside className="pol-side-card">
          <div>
            <div className="eyebrow mb-1">BIẾN ĐĂNG KÝ HỢP LỆ</div>
            <p className="text-xs text-slate-500">Bấm để chèn vào biểu thức.</p>
          </div>
          <div className="pol-token-list">
            {REGISTERED_VARS.map((v) => (
              <button key={v} className="pol-token" onClick={() => insertVar(v)}>{v}</button>
            ))}
          </div>

          <div className="p-4 rounded-xl bg-violet-50 border border-violet-200">
            <strong className="text-xs font-bold text-violet-900 uppercase block mb-1">Toán tử hợp lệ</strong>
            <div className="pol-token-list">
              {['+', '-', '*', '/', '(', ')'].map((op) => (
                <button key={op} className="pol-token" style={{ minWidth: '2rem', justifyContent: 'center' }} onClick={() => insertVar(op)}>{op}</button>
              ))}
            </div>
          </div>

          <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 flex items-start gap-2">
            <Info className="w-4 h-4 text-slate-500 mt-0.5 flex-shrink-0" />
            <p className="text-xs text-slate-600 leading-relaxed">
              Không: eval, script, fetch, SQL, loop, object access. Chỉ phép toán số học cơ bản.
            </p>
          </div>
        </aside>
      </div>
    </main>
  );
}

/* ==========================================================================
   FORMULA SIMULATION PAGE  /manage/hr/formulas/:formulaId/simulate
   ========================================================================== */
export function HrFormulaSimulationPage() {
  const { formulaId = 'FORM-DEMO-03' } = useParams();
  const [ran, setRan] = useState(false);
  const formula = FORMULA_CATALOG.find((f) => f.id === formulaId) ?? FORMULA_CATALOG[0];

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">MÔ PHỎNG AN TOÀN · {formulaId}</div>
          <h1>Mô Phỏng Công Thức Tính Lương</h1>
          <p>Dữ liệu giả lập, kết quả che khuất — chỉ kiểm tra logic biểu thức, không phải số lương chính thức.</p>
        </div>
      </header>

      <div className="pol-editor-grid">
        <article className="pol-editor-card">
          <div>
            <h3 className="font-extrabold text-slate-900 text-lg m-0">{formula.name}</h3>
            <code className="text-xs font-mono text-slate-500 mt-1 block">{formula.id}</code>
          </div>

          <code className="text-sm font-mono text-indigo-900 bg-indigo-50 border border-indigo-200 rounded-xl p-4 block leading-relaxed">
            {formula.expr}
          </code>

          <div className="grid grid-cols-2 gap-4">
            {[['Dataset mô phỏng', 'DEMO-2026.07'], ['Catalog version', 'CAT-v3'], ['Formula version', formulaId], ['Kết quả đầu ra', ran ? '•••••• ₫ (Ẩn)' : 'Chưa chạy']].map(([label, value]) => (
              <div key={label} className="p-3.5 rounded-xl bg-slate-50 border border-slate-200">
                <span className="text-xs text-slate-500 block">{label}</span>
                <strong className="text-slate-900 text-sm">{value}</strong>
              </div>
            ))}
          </div>

          <div className="pol-action-bar">
            <button
              className="pol-btn primary"
              onClick={() => { setRan(true); toast.success('Đã chạy mô phỏng an toàn — kết quả bị che vì lý do bảo mật'); }}
            >
              <Play className="w-4 h-4" />
              Chạy mô phỏng an toàn
            </button>
          </div>

          {ran && (
            <div className="p-4 rounded-xl bg-emerald-50 border border-emerald-200 flex items-start gap-3">
              <Check className="w-5 h-5 text-emerald-600 flex-shrink-0 mt-0.5" />
              <div>
                <strong className="text-xs font-bold text-emerald-900 uppercase block">Mô phỏng thành công</strong>
                <p className="text-xs text-emerald-800 mt-0.5">Logic biểu thức đúng. Kết quả bị che khuất — chỉ dùng kiểm tra trạng thái giao diện và luồng dữ liệu.</p>
              </div>
            </div>
          )}
        </article>

        <aside className="pol-side-card">
          <div className="eyebrow mb-1">GIỚI HẠN MÔ PHỎNG</div>
          {[
            'Kết quả bị che toàn bộ (masked)',
            'Dữ liệu đầu vào là tập DEMO',
            'Không kết nối DB production',
            'Không tạo bản ghi lương thật',
            'Kết quả không có giá trị pháp lý',
          ].map((item, i) => (
            <div key={i} className="pol-ownership-row">
              <div className="pol-check-icon"><Check className="w-3 h-3" /></div>
              <span className="text-xs">{item}</span>
            </div>
          ))}
        </aside>
      </div>
    </main>
  );
}

/* ==========================================================================
   FORMULA COMPARISON PAGE  /manage/hr/formulas/:formulaId/compare
   ========================================================================== */
export function HrFormulaComparisonPage() {
  const { formulaId = 'FORM-DEMO-03' } = useParams();

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge">SO SÁNH PHIÊN BẢN · {formulaId}</div>
          <h1>So Sánh Phiên Bản Công Thức</h1>
          <p>So sánh cấu trúc biểu thức giữa 2 phiên bản — không công bố số tiền lương thực tế.</p>
        </div>
      </header>

      <div className="grid grid-cols-2 gap-6">
        {[
          { ver: 'Phiên bản v2 (Cũ)', status: 'Inactive', expr: 'base_salary + allowances - deductions', note: 'Active · semantic evaluator v1' },
          { ver: 'Phiên bản v3 (Mới)', status: 'Validated', expr: 'base_salary + allowances + bonuses - deductions', note: 'Validated · thêm biến bonuses' },
        ].map(({ ver, status, expr, note }) => (
          <article key={ver} className="pol-editor-card">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="font-extrabold text-slate-900 text-base m-0">{ver}</h3>
                <p className="text-xs text-slate-500 mt-1">{note}</p>
              </div>
              <StatusBadge status={status} />
            </div>
            <code className="text-sm font-mono text-indigo-900 bg-indigo-50 border border-indigo-200 rounded-xl p-4 block leading-relaxed">
              {expr}
            </code>
            <div className="pol-token-list">
              {REGISTERED_VARS.filter((v) => expr.includes(v)).map((v) => (
                <span key={v} className="pol-token">{v}</span>
              ))}
            </div>
          </article>
        ))}
      </div>

      <div className="pol-editor-card">
        <div>
          <div className="eyebrow mb-1">PHÂN TÍCH THAY ĐỔI</div>
          <h3 className="font-extrabold text-slate-900 text-base m-0">Sự khác biệt giữa 2 phiên bản</h3>
        </div>
        <div className="space-y-2">
          <div className="flex items-start gap-3 p-3.5 rounded-xl bg-emerald-50 border border-emerald-200">
            <Plus className="w-4 h-4 text-emerald-600 mt-0.5 flex-shrink-0" />
            <div>
              <strong className="text-sm text-emerald-900">Thêm biến: bonuses</strong>
              <p className="text-xs text-emerald-700 mt-0.5">Biến bonuses đã được đăng ký và phép cộng vào lương thực nhận.</p>
            </div>
          </div>
          <div className="flex items-start gap-3 p-3.5 rounded-xl bg-slate-50 border border-slate-200">
            <GitCompareArrows className="w-4 h-4 text-slate-500 mt-0.5 flex-shrink-0" />
            <div>
              <strong className="text-sm text-slate-900">Giữ nguyên: base_salary, allowances, deductions</strong>
              <p className="text-xs text-slate-500 mt-0.5">Các biến cốt lõi không thay đổi giữa 2 phiên bản.</p>
            </div>
          </div>
        </div>
      </div>
    </main>
  );
}
