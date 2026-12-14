import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import { AlertTriangle, ArrowLeft, Check, ChevronRight, FileCheck2, History, Layers3, Play, Plus, Search, ShieldCheck, X } from 'lucide-react';
import type { PolicyParameterDefinition, PolicyTemplate, PolicyVersion } from '@/core/api/contracts';
import type { PayrollEffectInput } from '@/core/api/hrm-api';
import { hrmApi } from '@/core/api/hrm-api';
import { ApiProblem } from '@/core/api/http-client';
import {
  useApprovePolicy,
  useCreatePolicy,
  useCreatePolicyVersion,
  usePolicy,
  usePolicyHistory,
  usePolicyTemplates,
  usePolicies,
  usePublishPolicy,
  useReactivatePolicy,
  useRejectPolicy,
  useSimulatePolicy,
  useSubmitPolicy,
  useSuspendPolicy,
  useUpdatePolicyDraft,
} from '@/core/api/hooks';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';

const typeLabels: Record<string, string> = { Attendance: 'Chấm công', Leave: 'Nghỉ phép', Overtime: 'Tăng ca', Salary: 'Lương', Bonus: 'Thưởng', Allowance: 'Phụ cấp', Deduction: 'Khấu trừ', Insurance: 'Bảo hiểm', Benefit: 'Phúc lợi', Tax: 'Thuế' };
const dateToday = () => new Date().toISOString().slice(0, 10);
const actionLabel: Record<string, string> = { submit: 'Gửi duyệt', approve: 'Duyệt', reject: 'Từ chối', publish: 'Ban hành', suspend: 'Tạm ngưng', reactivate: 'Kích hoạt lại' };

function errorText(error: unknown) {
  if (error instanceof ApiProblem && error.problem.code === 'POLICY_VERSION_OVERLAP')
    return 'Khoảng thời gian hiệu lực đang bị trùng với version khác. Hãy tạm ngưng version đang áp dụng trước, sau đó tạo version mới với ngày hiệu lực phù hợp.';
  return error instanceof ApiProblem ? error.problem.detail ?? error.message : error instanceof Error ? error.message : 'Không thể hoàn tất thao tác.';
}

function ParameterEditor({ definition, value, onChange }: { definition: PolicyParameterDefinition; value: string; onChange: (value: string) => void }) {
  if (definition.dataType === 'enum') return <label className="pol-field"><span>{definition.displayName}{definition.isRequired ? ' *' : ''}</span><select value={value} onChange={(event) => onChange(event.target.value)}>{definition.allowedValues.map((item) => <option key={item} value={item}>{item}</option>)}</select><small>Đơn vị: {definition.unit}</small></label>;
  if (definition.dataType === 'boolean') return <label className="pol-field"><span>{definition.displayName}{definition.isRequired ? ' *' : ''}</span><select value={value} onChange={(event) => onChange(event.target.value)}><option value="true">Có</option><option value="false">Không</option></select></label>;
  return <label className="pol-field"><span>{definition.displayName}{definition.isRequired ? ' *' : ''}</span><input type={definition.dataType === 'decimal' ? 'number' : 'text'} value={value} min={definition.minValue ?? undefined} max={definition.maxValue ?? undefined} step={definition.dataType === 'decimal' ? '0.01' : undefined} onChange={(event) => onChange(event.target.value)} /><small>Đơn vị: {definition.unit}{definition.minValue !== null ? ` · ${definition.minValue}–${definition.maxValue}` : ''}</small></label>;
}

function parameterDefaults(template?: PolicyTemplate, source?: PolicyVersion) {
  const values: Record<string, string> = {};
  for (const definition of template?.parameters ?? []) {
    // PolicyParameter stores normalized uppercase codes in the database while
    // the controlled template catalog keeps its human-readable casing.
    const existing = source?.parameters.find((item) => item.code.toLowerCase() === definition.code.toLowerCase())?.valueJson;
    if (existing !== undefined) {
      try { values[definition.code] = JSON.parse(existing) as string; } catch { values[definition.code] = existing; }
    } else if (definition.dataType === 'enum') values[definition.code] = definition.allowedValues[0] ?? '';
    else if (definition.dataType === 'boolean') values[definition.code] = 'false';
    else values[definition.code] = definition.minValue?.toString() ?? '0';
  }
  return values;
}

function serializeParameters(template: PolicyTemplate | undefined, values: Record<string, string>) {
  return (template?.parameters ?? []).map((definition) => ({
    code: definition.code,
    valueJson: definition.dataType === 'enum' || definition.dataType === 'text' ? JSON.stringify(values[definition.code] ?? '') : values[definition.code] ?? (definition.dataType === 'boolean' ? 'false' : '0'),
  }));
}

const payrollPolicyTypes = new Set(['Salary', 'Bonus', 'Allowance', 'Deduction', 'Insurance', 'Benefit', 'Tax']);
type EffectBranchDraft = { code: string; label: string; field: 'OrganizationNodeId' | 'Ethnicity'; value: string; amount: string };

function PayrollEffectEditor({ enabled, outputCode, setOutputCode, displayName, setDisplayName, category, setCategory, mode, setMode, baseVariableCode, setBaseVariableCode, defaultValue, setDefaultValue, branches, setBranches, organizationOptions }: {
  enabled: boolean;
  outputCode: string; setOutputCode: (value: string) => void;
  displayName: string; setDisplayName: (value: string) => void;
  category: PayrollEffectInput['category']; setCategory: (value: PayrollEffectInput['category']) => void;
  mode: PayrollEffectInput['mode']; setMode: (value: PayrollEffectInput['mode']) => void;
  baseVariableCode: PayrollEffectInput['baseVariableCode']; setBaseVariableCode: (value: PayrollEffectInput['baseVariableCode']) => void;
  defaultValue: string; setDefaultValue: (value: string) => void;
  branches: EffectBranchDraft[]; setBranches: (value: EffectBranchDraft[]) => void;
  organizationOptions: Array<{ id: string; code: string; name: string; nodeType: string }>;
}) {
  if (!enabled) return null;
  const addBranch = () => setBranches([...branches, { code: `BRANCH_${branches.length + 1}`, label: `Nhánh ${branches.length + 1}`, field: 'Ethnicity', value: '', amount: '0' }]);
  return <section className="pol-policy-parameters pol-effect-editor"><div className="eyebrow">ĐIỀU KIỆN VÀ OUTPUT CHÍNH SÁCH · CÓ KIỂM SOÁT</div><p className="text-sm text-slate-500">Mỗi nhánh là một điều kiện AND. Hệ thống ưu tiên nhánh có nhiều điều kiện hơn; nếu không khớp sẽ dùng giá trị mặc định. Không nhập mã nguồn tự do.</p><div className="pol-form-grid"><label className="pol-field"><span>Mã output *</span><input value={outputCode} onChange={event => setOutputCode(event.target.value.toUpperCase())} placeholder="BONUS_DEPARTMENT" /></label><label className="pol-field"><span>Tên khoản lương *</span><input value={displayName} onChange={event => setDisplayName(event.target.value)} placeholder="Thưởng theo phòng ban" /></label><label className="pol-field"><span>Nhóm khoản</span><select value={category} onChange={event => setCategory(event.target.value as PayrollEffectInput['category'])}><option value="Earning">Thu nhập</option><option value="Deduction">Khấu trừ</option><option value="EmployerCost">Chi phí công ty</option><option value="Information">Thông tin</option></select></label><label className="pol-field"><span>Đơn vị giá trị</span><select value={mode} onChange={event => setMode(event.target.value as PayrollEffectInput['mode'])}><option value="Money">Tiền (VND)</option><option value="Percent">Phần trăm trên lương cơ bản</option><option value="Factor">Hệ số × lương cơ bản</option></select></label><label className="pol-field"><span>Biến làm cơ sở</span><select value={baseVariableCode} onChange={event => setBaseVariableCode(event.target.value as PayrollEffectInput['baseVariableCode'])}><option value="BASE_SALARY">Lương cơ bản theo ngày công</option><option value="PAYABLE_DAYS">Ngày công trả lương</option></select></label><label className="pol-field"><span>Giá trị mặc định</span><input type="number" min="0" step="0.01" value={defaultValue} onChange={event => setDefaultValue(event.target.value)} /><small>Dùng khi nhân viên không khớp nhánh nào.</small></label></div><div className="mt-4 overflow-x-auto"><table className="pol-data-table"><thead><tr><th>Mã nhánh</th><th>Điều kiện</th><th>Giá trị cần khớp</th><th>Kết quả</th><th></th></tr></thead><tbody>{branches.map((branch, index) => <tr key={`${branch.code}-${index}`}><td><input className="table-input" value={branch.code} onChange={event => setBranches(branches.map((item, itemIndex) => itemIndex === index ? { ...item, code: event.target.value.toUpperCase() } : item))} /></td><td><select className="table-input" value={branch.field} onChange={event => setBranches(branches.map((item, itemIndex) => itemIndex === index ? { ...item, field: event.target.value as EffectBranchDraft['field'], value: '' } : item))}><option value="OrganizationNodeId">Đơn vị tổ chức</option><option value="Ethnicity">Dân tộc</option></select></td><td>{branch.field === 'OrganizationNodeId' ? <select className="table-input" value={branch.value} onChange={event => setBranches(branches.map((item, itemIndex) => itemIndex === index ? { ...item, value: event.target.value } : item))}><option value="">Chọn đơn vị</option>{organizationOptions.map(option => <option key={option.id} value={option.id}>{option.code} · {option.name}</option>)}</select> : <input className="table-input" value={branch.value} onChange={event => setBranches(branches.map((item, itemIndex) => itemIndex === index ? { ...item, value: event.target.value } : item))} placeholder="Ví dụ: Tày" />}</td><td><input className="table-input" type="number" min="0" step="0.01" value={branch.amount} onChange={event => setBranches(branches.map((item, itemIndex) => itemIndex === index ? { ...item, amount: event.target.value } : item))} /></td><td><button className="btn secondary compact" disabled={branches.length === 1} onClick={() => setBranches(branches.filter((_, itemIndex) => itemIndex !== index))}>Xóa</button></td></tr>)}</tbody></table></div><button className="btn secondary mt-3" onClick={addBranch}><Plus className="w-4 h-4" />Thêm nhánh</button></section>;
}

function serializePayrollEffect(enabled: boolean, effect: { outputCode: string; displayName: string; category: PayrollEffectInput['category']; mode: PayrollEffectInput['mode']; baseVariableCode: PayrollEffectInput['baseVariableCode']; defaultValue: string; branches: EffectBranchDraft[] }): PayrollEffectInput | null {
  if (!enabled) return null;
  return { schemaVersion: 1, outputCode: effect.outputCode.trim().toUpperCase(), displayName: effect.displayName.trim(), category: effect.category, mode: effect.mode, baseVariableCode: effect.baseVariableCode, defaultValue: Number(effect.defaultValue || 0), branches: effect.branches.map(branch => ({ code: branch.code.trim().toUpperCase(), label: branch.label.trim() || branch.code.trim(), value: Number(branch.amount || 0), conditions: [{ field: branch.field, operator: 'Equals', value: branch.value.trim() }] })) };
}

function parsePayrollEffect(raw: string | null | undefined): PayrollEffectInput | null {
  if (!raw) return null;
  try { return JSON.parse(raw) as PayrollEffectInput; } catch { return null; }
}

function PolicyModal({ open, onClose, templates, onSaved }: { open: boolean; onClose: () => void; templates: PolicyTemplate[]; onSaved: (input: { code: string; name: string; policyType: string; templateCode: string; effectiveFrom: string; effectiveTo: string | null; legalBasis: string | null; changeReason: string; parameters: Array<{ code: string; valueJson: string }>; payrollEffect?: PayrollEffectInput | null }) => Promise<void> }) {
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [policyType, setPolicyType] = useState('Attendance');
  const [templateCode, setTemplateCode] = useState('');
  const [effectiveFrom, setEffectiveFrom] = useState(dateToday());
  const [effectiveTo, setEffectiveTo] = useState('');
  const [legalBasis, setLegalBasis] = useState('');
  const [changeReason, setChangeReason] = useState('Tạo chính sách MVP');
  const [values, setValues] = useState<Record<string, string>>({});
  const [effectEnabled, setEffectEnabled] = useState(true);
  const [effectOutputCode, setEffectOutputCode] = useState('');
  const [effectDisplayName, setEffectDisplayName] = useState('');
  const [effectCategory, setEffectCategory] = useState<PayrollEffectInput['category']>('Earning');
  const [effectMode, setEffectMode] = useState<PayrollEffectInput['mode']>('Percent');
  const [effectBaseVariable, setEffectBaseVariable] = useState<PayrollEffectInput['baseVariableCode']>('BASE_SALARY');
  const [effectDefaultValue, setEffectDefaultValue] = useState('0');
  const [effectBranches, setEffectBranches] = useState<EffectBranchDraft[]>([{ code: 'BRANCH_1', label: 'Nhánh 1', field: 'OrganizationNodeId', value: '', amount: '0' }]);
  const [organizationOptions, setOrganizationOptions] = useState<Array<{ id: string; code: string; name: string; nodeType: string }>>([]);
  const [saving, setSaving] = useState(false);
  const available = useMemo(() => templates.filter((item) => item.policyType === policyType), [templates, policyType]);
  const template = available.find((item) => item.code === templateCode) ?? available[0];

  useEffect(() => {
    if (!open) return;
    setCode('');
    setName('');
    setPolicyType('Attendance');
    setTemplateCode('');
    setEffectiveFrom(dateToday());
    setEffectiveTo('');
    setLegalBasis('');
    setChangeReason('Tạo chính sách MVP');
    setValues({});
    setEffectEnabled(false);
    setEffectOutputCode(''); setEffectDisplayName(''); setEffectCategory('Earning'); setEffectMode('Percent'); setEffectBaseVariable('BASE_SALARY'); setEffectDefaultValue('0'); setEffectBranches([{ code: 'BRANCH_1', label: 'Nhánh 1', field: 'OrganizationNodeId', value: '', amount: '0' }]);
    setSaving(false);
    void hrmApi.organizationNodes().then(result => setOrganizationOptions(result.items)).catch(() => setOrganizationOptions([]));
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const syncDateInput = (event: Event) => {
      const target = event.target as HTMLInputElement;
      const root = target.closest('.pol-create-modal');
      if (target.type !== 'date' || !root) return;
      const dateInputs = Array.from(root.querySelectorAll<HTMLInputElement>('input[type="date"]'));
      const index = dateInputs.indexOf(target);
      if (index === 0) setEffectiveFrom(target.value);
      if (index === 1) setEffectiveTo(target.value);
    };
    document.addEventListener('input', syncDateInput);
    return () => document.removeEventListener('input', syncDateInput);
  }, [open]);
  useEffect(() => { if (template) { setTemplateCode(template.code); setValues(parameterDefaults(template)); } setEffectEnabled(payrollPolicyTypes.has(policyType)); }, [policyType, templates.length]);
  if (!open) return null;
  const submit = async () => {
    if (!code.trim() || !name.trim() || !template || !changeReason.trim()) { toast.error('Vui lòng nhập đủ mã, tên, template và lý do.'); return; }
    const payrollEffect = serializePayrollEffect(effectEnabled, { outputCode: effectOutputCode, displayName: effectDisplayName, category: effectCategory, mode: effectMode, baseVariableCode: effectBaseVariable, defaultValue: effectDefaultValue, branches: effectBranches });
    if (effectEnabled && (!effectOutputCode.trim() || !effectDisplayName.trim() || effectBranches.some(branch => !branch.code.trim() || !branch.value.trim()))) { toast.error('Nhập đủ output và giá trị cho từng nhánh chính sách.'); return; }
    try { setSaving(true); await onSaved({ code, name, policyType, templateCode: template.code, effectiveFrom, effectiveTo: effectiveTo || null, legalBasis: legalBasis || null, changeReason, parameters: serializeParameters(template, values), payrollEffect }); onClose(); } catch (error) { toast.error(errorText(error)); } finally { setSaving(false); }
  };
  return <div className="modal-backdrop" role="presentation" onClick={onClose}><div className="modal pol-create-modal" role="dialog" aria-modal="true" onClick={(event) => event.stopPropagation()}><div className="modal-head"><div><span className="eyebrow">POLICY DRAFT</span><h2>Tạo chính sách</h2></div><button className="icon-btn" aria-label="Đóng" onClick={onClose}><X /></button></div><div className="pol-form-grid"><label className="pol-field"><span>Mã chính sách *</span><input value={code} onChange={(event) => setCode(event.target.value.toUpperCase())} placeholder="ATT-2026" /></label><label className="pol-field"><span>Tên chính sách *</span><input value={name} onChange={(event) => setName(event.target.value)} placeholder="Quy tắc chấm công" /></label><label className="pol-field"><span>Loại chính sách *</span><select value={policyType} onChange={(event) => setPolicyType(event.target.value)}>{Object.entries(typeLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</select></label><label className="pol-field"><span>Template *</span><select value={template?.code ?? ''} onChange={(event) => { setTemplateCode(event.target.value); const next = available.find((item) => item.code === event.target.value); setValues(parameterDefaults(next)); }}>{available.map((item) => <option key={item.code} value={item.code}>{item.code} · {item.name}</option>)}</select></label><label className="pol-field"><span>Phạm vi áp dụng</span><input value="Toàn công ty" readOnly /></label><label className="pol-field"><span>Hiệu lực từ *</span><input type="date" value={effectiveFrom} onChange={(event) => setEffectiveFrom(event.target.value)} /></label><label className="pol-field"><span>Hiệu lực đến</span><input type="date" value={effectiveTo} onChange={(event) => setEffectiveTo(event.target.value)} /></label><label className="pol-field"><span>Căn cứ pháp lý/quy định</span><input value={legalBasis} onChange={(event) => setLegalBasis(event.target.value)} placeholder="Không bắt buộc trong demo" /></label><label className="pol-field full"><span>Lý do thay đổi *</span><input value={changeReason} onChange={(event) => setChangeReason(event.target.value)} /></label></div><div className="pol-policy-parameters"><div className="eyebrow">THAM SỐ ĐƯỢC KIỂM SOÁT BỞI TEMPLATE</div><div className="pol-form-grid">{template?.parameters.map((definition) => <ParameterEditor key={definition.code} definition={definition} value={values[definition.code] ?? ''} onChange={(value) => setValues((current) => ({ ...current, [definition.code]: value }))} />)}</div></div><PayrollEffectEditor enabled={effectEnabled} outputCode={effectOutputCode} setOutputCode={setEffectOutputCode} displayName={effectDisplayName} setDisplayName={setEffectDisplayName} category={effectCategory} setCategory={setEffectCategory} mode={effectMode} setMode={setEffectMode} baseVariableCode={effectBaseVariable} setBaseVariableCode={setEffectBaseVariable} defaultValue={effectDefaultValue} setDefaultValue={setEffectDefaultValue} branches={effectBranches} setBranches={setEffectBranches} organizationOptions={organizationOptions} /><div className="modal-actions"><button className="btn secondary" onClick={onClose}>Hủy</button><button className="btn primary" disabled={saving} onClick={() => void submit()}>{saving ? 'Đang lưu…' : 'Lưu bản nháp'}</button></div></div></div>;
}

export function HrPolicyCatalogPage() {
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState('');
  const [open, setOpen] = useState(false);
  const policies = usePolicies();
  const templates = usePolicyTemplates();
  const create = useCreatePolicy();
  const items = policies.data?.items ?? [];
  const filtered = items.filter((item) => (!status || item.status === status) && (!query || `${item.code} ${item.name} ${item.policyType}`.toLowerCase().includes(query.toLowerCase())));
  const createPolicy = async (input: Parameters<typeof create.mutateAsync>[0]) => { await create.mutateAsync(input); toast.success('Đã lưu bản nháp vào database.'); void policies.refetch(); };
  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <div className="position-header-badge"><ShieldCheck className="w-3.5 h-3.5" /> CẤU HÌNH POLICY · DỮ LIỆU THẬT</div>
          <h1>Quản lý Chính sách nghiệp vụ HR</h1>
          <p>Mọi nhóm Policy HR được theo dõi theo mã, loại, version, hiệu lực và trạng thái trên một bảng.</p>
        </div>
        <div className="header-actions"><button className="pol-btn success" onClick={() => setOpen(true)}><Plus className="w-4 h-4" />Tạo chính sách</button></div>
      </header>
      <section className="pol-metrics-grid">
        <Metric title="Đang áp dụng" value={items.filter((item) => item.status === 'Active').length.toString()} icon={<ShieldCheck />} />
        <Metric title="Bản nháp/chờ duyệt" value={items.filter((item) => item.status === 'Draft' || item.status === 'PendingApproval').length.toString()} icon={<AlertTriangle />} />
        <Metric title="Phạm vi" value="Toàn CT" icon={<Layers3 />} />
        <Metric title="Nguồn dữ liệu" value="API/DB" icon={<Check />} />
      </section>
      <section className="pol-toolbar">
        <div className="pol-search"><Search className="pol-search-icon w-4 h-4" /><input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm theo mã, tên chính sách…" /></div>
        <div className="pol-filter-pills">{['', 'Active', 'Draft', 'PendingApproval', 'Approved', 'Suspended'].map((item) => <button key={item || 'all'} className={`filter-pill ${status === item ? 'active' : ''}`} onClick={() => setStatus(item)}>{item || 'Tất cả'} <span className="filter-count">{item ? items.filter((policy) => policy.status === item).length : items.length}</span></button>)}</div>
      </section>
      <section className="pol-editor-card pol-table-card">
        <div className="card-head"><div><h2 className="text-base font-bold">Danh sách chính sách</h2><p className="text-sm text-slate-500">Dữ liệu lấy trực tiếp từ API/database; chọn một dòng để xem chi tiết và audit.</p></div><span className="pol-table-count">{filtered.length} chính sách</span></div>
        {policies.isLoading ? <div className="pol-empty">Đang tải dữ liệu chính sách…</div> : policies.isError ? <div className="pol-empty"><AlertTriangle className="w-8 h-8 text-rose-500" /><p>Không tải được dữ liệu chính sách.</p></div> : filtered.length === 0 ? <div className="pol-empty"><Layers3 className="w-10 h-10 text-slate-300" /><p>Chưa có chính sách phù hợp</p><p className="text-sm text-slate-400">Hãy xóa bộ lọc hoặc tạo bản nháp bằng template.</p></div> : <div className="pol-table-shell"><table className="pol-data-table policy-table"><thead><tr><th>Mã chính sách</th><th>Tên chính sách</th><th>Loại</th><th>Version</th><th>Hiệu lực</th><th>Trạng thái</th><th></th></tr></thead><tbody>{filtered.map((item) => <tr key={item.id} className="pol-table-row-clickable" onClick={() => navigate(`/manage/hr/policies/${item.id}`)}><td><code>{item.code}</code></td><td><strong>{item.name}</strong><small>Phạm vi: Toàn công ty</small></td><td>{typeLabels[item.policyType] ?? item.policyType}</td><td>v{item.currentVersion || 1}<small>Version bất biến</small></td><td>{item.effectiveFrom ?? 'Chưa có ngày'}<small>→ {item.effectiveTo ?? 'Không thời hạn'}</small></td><td><StatusBadge status={item.status} /></td><td><button className="btn secondary compact" onClick={(event) => { event.stopPropagation(); navigate(`/manage/hr/policies/${item.id}`); }}>Chi tiết</button></td></tr>)}</tbody></table></div>}
      </section>
      <PolicyModal open={open} onClose={() => setOpen(false)} templates={templates.data?.items ?? []} onSaved={createPolicy} />
    </main>
  );
}

function Metric({ title, value, icon }: { title: string; value: string; icon: React.ReactNode }) { return <article className="pol-metric-card"><div className="pol-metric-header"><span>{title}</span><div className="pol-metric-icon">{icon}</div></div><div className="pol-metric-value">{value}</div><div className="pol-metric-foot">Dữ liệu từ API và database</div></article>; }

export function HrPolicyEditorPage() {
  const { policyId = '' } = useParams();
  const navigate = useNavigate();
  const policyQuery = usePolicy(policyId === 'new' ? undefined : policyId);
  const templatesQuery = usePolicyTemplates();
  const updateDraft = useUpdatePolicyDraft();
  const createVersion = useCreatePolicyVersion();
  const submit = useSubmitPolicy(); const approve = useApprovePolicy(); const publish = usePublishPolicy(); const reject = useRejectPolicy(); const suspend = useSuspendPolicy(); const reactivate = useReactivatePolicy(); const simulate = useSimulatePolicy();
  const policy = policyQuery.data;
  const [mode, setMode] = useState<'edit' | 'version' | 'simulate' | null>(null);
  const [reasonAction, setReasonAction] = useState<string | null>(null);
  const [reason, setReason] = useState('');
  const sourceVersion = policy?.versions.find((item) => item.status === 'Draft' || item.status === 'Rejected') ?? policy?.versions.find((item) => item.status === 'Active' || item.status === 'Approved') ?? policy?.versions[0];
  const [name, setName] = useState(''); const [templateCode, setTemplateCode] = useState(''); const [effectiveFrom, setEffectiveFrom] = useState(''); const [effectiveTo, setEffectiveTo] = useState(''); const [legalBasis, setLegalBasis] = useState(''); const [changeReason, setChangeReason] = useState(''); const [values, setValues] = useState<Record<string, string>>({});
  useEffect(() => {
    const syncDateInput = (event: Event) => {
      const target = event.target as HTMLInputElement;
      const root = target.closest('.pol-editor-card');
      if (target.type !== 'date' || !root) return;
      const dateInputs = Array.from(root.querySelectorAll<HTMLInputElement>('input[type="date"]'));
      const index = dateInputs.indexOf(target);
      if (index === 0) setEffectiveFrom(target.value);
      if (index === 1) setEffectiveTo(target.value);
    };
    document.addEventListener('input', syncDateInput);
    return () => document.removeEventListener('input', syncDateInput);
  }, []);
  const template = templatesQuery.data?.items.find((item) => item.code === templateCode);
  useEffect(() => { if (!policy || !sourceVersion) return; setName(policy.name); setTemplateCode(sourceVersion.templateCode); setEffectiveFrom(sourceVersion.effectiveFrom); setEffectiveTo(sourceVersion.effectiveTo ?? ''); setLegalBasis(sourceVersion.legalBasis ?? ''); setChangeReason(sourceVersion.changeReason); const selected = templatesQuery.data?.items.find((item) => item.code === sourceVersion.templateCode); setValues(parameterDefaults(selected, sourceVersion)); }, [policy?.id, sourceVersion?.id, templatesQuery.data]);
  if (policyQuery.isLoading) return <main className="pol-page"><div className="pol-empty">Đang tải chính sách…</div></main>;
  if (policyQuery.isError || !policy) return <main className="pol-page"><div className="pol-empty">Không tìm thấy chính sách trong database.<button className="pol-btn secondary" onClick={() => navigate('/manage/hr/policies')}>Quay lại</button></div></main>;
  const version = sourceVersion;
  const isDraft = Boolean(version && (version.status === 'Draft' || version.status === 'Rejected'));
   const transitionPending = submit.isPending || approve.isPending || publish.isPending || reject.isPending || suspend.isPending || reactivate.isPending;
   const save = async () => { if (!version || !isDraft) return; try { await updateDraft.mutateAsync([policy.id, policy.version, { name, templateCode, effectiveFrom, effectiveTo: effectiveTo || null, legalBasis: legalBasis || null, changeReason, parameters: serializeParameters(template, values), payrollEffect: parsePayrollEffect(version.payrollEffectJson) }]); toast.success('Đã lưu bản nháp vào database.'); } catch (error) { toast.error(errorText(error)); } };
  const createNewVersion = async () => { if (!version) return; try { await createVersion.mutateAsync([policy.id, policy.version, { templateCode, effectiveFrom, effectiveTo: effectiveTo || null, legalBasis: legalBasis || null, changeReason: changeReason || 'Tạo version mới', parameters: serializeParameters(template, values), payrollEffect: parsePayrollEffect(version.payrollEffectJson) }]); toast.success('Đã tạo version mới.'); setMode(null); } catch (error) { toast.error(errorText(error)); } };
   const runAction = async () => { if (!version || !reasonAction || transitionPending) return; try { const payload = { versionId: version.id, version: version.version, reason: reason || undefined }; if (reasonAction === 'submit') await submit.mutateAsync(payload); if (reasonAction === 'approve') await approve.mutateAsync(payload); if (reasonAction === 'publish') await publish.mutateAsync(payload); if (reasonAction === 'reject') await reject.mutateAsync({ ...payload, reason: reason || 'Từ chối theo rà soát HR.' }); if (reasonAction === 'suspend') await suspend.mutateAsync({ ...payload, reason: reason || 'Tạm ngưng theo quyết định HR.' }); if (reasonAction === 'reactivate') await reactivate.mutateAsync(payload); toast.success(`Đã ${actionLabel[reasonAction].toLowerCase()} chính sách.`); setReasonAction(null); setReason(''); await policyQuery.refetch(); } catch (error) { if (error instanceof ApiProblem && error.status === 412) await policyQuery.refetch(); toast.error(errorText(error)); } };
  const runSimulation = async () => { try { const result = await simulate.mutateAsync({ id: policy.id, input: { policyVersionId: version?.id, businessDate: dateToday(), hours: 4, quantity: 1, lateMinutes: 10, earlyMinutes: 0, dayType: 'Normal' } }); toast.success(`Mô phỏng hoàn tất: ${JSON.stringify(result.outputs)}`); } catch (error) { toast.error(errorText(error)); } };
   return <main className="pol-page"><header className="page-header"><div><div className="position-header-badge">POLICY · {policy.code}</div><h1>{policy.name}</h1><p>{typeLabels[policy.policyType]} · Phạm vi toàn công ty · Version Active không sửa trực tiếp.</p></div><div className="header-actions"><button className="pol-btn secondary" onClick={() => navigate('/manage/hr/policies')}><ArrowLeft className="w-4 h-4" /> Quay lại</button><button className="pol-btn secondary" onClick={() => navigate(`/manage/hr/policies/${policy.id}/history`)}><History className="w-4 h-4" /> Lịch sử/audit</button></div></header><div className="pol-editor-grid"><article className="pol-editor-card"><div className="flex items-center justify-between"><div><h3 className="font-extrabold text-slate-900 text-lg m-0">Version {version?.versionNumber ?? 0}</h3><p className="text-sm text-slate-500 mt-1">{version?.templateCode ?? 'Chưa có version'}</p></div><StatusBadge status={version?.status ?? policy.status} /></div>{version && <><div className="pol-form-grid"><label className="pol-field"><span>Tên chính sách</span><input value={name} disabled={!isDraft} onChange={(event) => setName(event.target.value)} /></label><label className="pol-field"><span>Template</span><select value={templateCode} disabled={!isDraft} onChange={(event) => { setTemplateCode(event.target.value); const next = templatesQuery.data?.items.find((item) => item.code === event.target.value); setValues(parameterDefaults(next)); }}>{(templatesQuery.data?.items ?? []).filter((item) => item.policyType === policy.policyType).map((item) => <option key={item.code} value={item.code}>{item.code} · {item.name}</option>)}</select></label><label className="pol-field"><span>Hiệu lực từ</span><input type="date" value={effectiveFrom} disabled={!isDraft} onChange={(event) => setEffectiveFrom(event.target.value)} /></label><label className="pol-field"><span>Hiệu lực đến</span><input type="date" value={effectiveTo} disabled={!isDraft} onChange={(event) => setEffectiveTo(event.target.value)} /></label><label className="pol-field"><span>Phạm vi</span><input value="Toàn công ty" readOnly /></label><label className="pol-field"><span>Lý do thay đổi</span><input value={changeReason} disabled={!isDraft} onChange={(event) => setChangeReason(event.target.value)} /></label><label className="pol-field full"><span>Căn cứ pháp lý/quy định</span><input value={legalBasis} disabled={!isDraft} onChange={(event) => setLegalBasis(event.target.value)} /></label></div><div className="pol-policy-parameters"><div className="eyebrow">THAM SỐ TEMPLATE · KHÔNG NHẬP CÔNG THỨC TỰ DO</div><div className="pol-form-grid">{template?.parameters.map((definition) => <ParameterEditor key={definition.code} definition={definition} value={values[definition.code] ?? ''} onChange={(value) => setValues((current) => ({ ...current, [definition.code]: value }))} />)}</div></div><div className="pol-action-bar">{isDraft && <><button className="pol-btn secondary" onClick={() => void save()} disabled={updateDraft.isPending}>Lưu bản nháp</button><button className="pol-btn secondary" onClick={() => setReasonAction('submit')} disabled={transitionPending}><FileCheck2 className="w-4 h-4" /> Gửi duyệt</button></>}{version.status === 'PendingApproval' && <><button className="pol-btn success" onClick={() => setReasonAction('approve')} disabled={transitionPending}><Check className="w-4 h-4" /> Duyệt</button><button className="pol-btn secondary" onClick={() => setReasonAction('reject')} disabled={transitionPending}>Từ chối</button></>}{version.status === 'Approved' && <button className="pol-btn success" onClick={() => setReasonAction('publish')} disabled={transitionPending}><Check className="w-4 h-4" /> Ban hành</button>}{version.status === 'Active' && <button className="pol-btn secondary" onClick={() => setReasonAction('suspend')} disabled={transitionPending}>Tạm ngưng</button>}{version.status === 'Suspended' && <button className="pol-btn success" onClick={() => setReasonAction('reactivate')} disabled={transitionPending}>Kích hoạt lại</button>}<button className="pol-btn secondary" onClick={() => setMode('version')} disabled={transitionPending}><Plus className="w-4 h-4" /> Tạo version mới</button><button className="pol-btn secondary" onClick={runSimulation} disabled={transitionPending}> <Play className="w-4 h-4" /> Mô phỏng</button></div></>}</article><aside className="pol-side-card"><div className="eyebrow">KIỂM SOÁT</div><div className="pol-ownership-list"><div className="pol-ownership-row"><Check className="w-4 h-4 text-emerald-600" /><span>Template được kiểm soát</span></div><div className="pol-ownership-row"><Check className="w-4 h-4 text-emerald-600" /><span>Phạm vi toàn công ty</span></div><div className="pol-ownership-row"><Check className="w-4 h-4 text-emerald-600" /><span>Audit và version thật</span></div><div className="pol-ownership-row"><Check className="w-4 h-4 text-emerald-600" /><span>Không tính lại lịch sử</span></div></div><button className="w-full flex items-center justify-between p-3 rounded-xl bg-slate-50 border border-slate-200 text-sm" onClick={() => navigate(`/manage/hr/policies/${policy.id}/history`)}>Xem lịch sử <ChevronRight className="w-4 h-4" /></button></aside></div>{mode === 'version' && <ReasonModal title="Tạo version mới" initialReason="Điều chỉnh chính sách" onClose={() => setMode(null)} onConfirm={async () => { await createNewVersion(); }} reason={changeReason} setReason={setChangeReason} confirmLabel="Tạo version" />}{reasonAction && <ReasonModal title={actionLabel[reasonAction]} initialReason={reasonAction === 'submit' ? 'Gửi chính sách đi duyệt' : ''} onClose={() => setReasonAction(null)} onConfirm={runAction} reason={reason} setReason={setReason} confirmLabel={actionLabel[reasonAction]} required={reasonAction === 'reject' || reasonAction === 'suspend'} pending={transitionPending} />}</main>;
 }

 function ReasonModal({ title, initialReason, reason, setReason, onClose, onConfirm, confirmLabel, required = false, pending = false }: { title: string; initialReason: string; reason: string; setReason: (value: string) => void; onClose: () => void; onConfirm: () => Promise<void>; confirmLabel: string; required?: boolean; pending?: boolean }) { useEffect(() => { if (!reason && initialReason) setReason(initialReason); }, [initialReason]); return <div className="modal-backdrop" role="presentation" onClick={pending ? undefined : onClose}><div className="modal" role="dialog" aria-modal="true" onClick={(event) => event.stopPropagation()}><div className="modal-head"><h2>{title}</h2><button className="icon-btn" disabled={pending} onClick={onClose}><X /></button></div><label className="pol-field"><span>Lý do{required ? ' *' : ''}</span><textarea rows={4} value={reason} disabled={pending} onChange={(event) => setReason(event.target.value)} /></label><div className="modal-actions"><button className="btn secondary" disabled={pending} onClick={onClose}>Hủy</button><button className="btn primary" disabled={pending || (required && !reason.trim())} onClick={() => void onConfirm()}>{pending ? 'Đang xử lý…' : confirmLabel}</button></div></div></div>; }

export function HrPolicyHistoryPage() {
  const { policyId = '' } = useParams(); const navigate = useNavigate(); const policy = usePolicy(policyId); const history = usePolicyHistory(policyId);
  return <main className="pol-page"><header className="page-header"><div><div className="position-header-badge">AUDIT TRAIL · {policy.data?.code ?? policyId}</div><h1>Lịch sử chính sách</h1><p>Version và audit log được đọc từ database thật.</p></div><button className="pol-btn secondary" onClick={() => navigate(`/manage/hr/policies/${policyId}`)}><ArrowLeft className="w-4 h-4" /> Quay lại</button></header><div className="pol-editor-grid"><article className="pol-editor-card"><h3 className="font-extrabold text-slate-900 text-lg">Chuỗi version</h3>{policy.data?.versions.map((version) => <div key={version.id} className="pol-timeline-card my-3"><div><strong>v{version.versionNumber} · {version.templateCode}</strong><p className="text-xs text-slate-500">{version.effectiveFrom} → {version.effectiveTo ?? 'không thời hạn'}</p><p className="text-xs text-slate-600">{version.changeReason}</p></div><StatusBadge status={version.status} /></div>)}</article><aside className="pol-side-card"><div className="eyebrow">AUDIT LOG</div>{history.isLoading ? <p>Đang tải…</p> : history.data?.items.length ? <div className="space-y-2">{history.data.items.map((item, index) => <div key={index} className="border-b border-slate-100 pb-2"><strong className="text-xs">{String(item.transition ?? item.action ?? 'Event')}</strong><p className="text-xs text-slate-500">{String(item.occurredAtUtc ?? '')}</p><p className="text-xs text-slate-600">{String(item.safeReason ?? '')}</p></div>)}</div> : <p className="text-sm text-slate-500">Chưa có audit log.</p>}</aside></div></main>;
}
