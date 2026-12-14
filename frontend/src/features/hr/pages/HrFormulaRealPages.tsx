import { useCallback, useEffect, useState } from 'react';
import { ArrowLeft, CheckCircle2, Play, Plus, RefreshCw, X } from 'lucide-react';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import { ApiProblem } from '@/core/api/http-client';
import { hrmApi } from '@/core/api/hrm-api';
import type { FormulaComponent, FormulaDefinition, FormulaDraftInput, FormulaReadiness, TotalPayrollFormula } from '@/core/api/hrm-api';
import type { PolicySummary } from '@/core/api/contracts';
import { EmptyState, ErrorState, LoadingState } from '@/shared/components/feedback/FeedbackStates';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';

const today = () => new Date().toISOString().slice(0, 10);
const message = (e: unknown) => e instanceof ApiProblem ? e.problem.detail ?? e.message : e instanceof Error ? e.message : 'Không thể hoàn tất thao tác.';
const emptyComponentForm = () => ({ code: '', name: '', category: 'Earning', outputUnit: 'VND', displayOrder: '0' });

function activePolicyVersions(policies: PolicySummary[]) {
  return policies.flatMap(policy => policy.versions.filter(version => version.status === 'Active').map(version => ({ id: version.id, label: `${policy.code} · v${version.versionNumber} · ${policy.name}`, policyType: policy.policyType })));
}

function policyTypeForComponent(componentCode: string) {
  const code = componentCode.toUpperCase();
  if (code.startsWith('OVERTIME')) return 'Overtime';
  if (code.startsWith('ALLOWANCE')) return 'Allowance';
  if (code.startsWith('BONUS')) return 'Bonus';
  if (code.startsWith('INSURANCE')) return 'Insurance';
  if (code.startsWith('DEDUCTION') || code.startsWith('DEDUCT')) return 'Deduction';
  if (code.startsWith('BENEFIT')) return 'Benefit';
  if (code.startsWith('TAX')) return 'Tax';
  if (code.startsWith('SALARY')) return 'Salary';
  return null;
}

function policyTypeLabel(policyType: string) {
  return ({ Attendance: 'Chấm công', Leave: 'Nghỉ phép', Overtime: 'Tăng ca', Salary: 'Lương', Bonus: 'Thưởng', Allowance: 'Phụ cấp', Deduction: 'Khấu trừ', Insurance: 'Bảo hiểm', Benefit: 'Phúc lợi', Tax: 'Thuế' } as Record<string, string>)[policyType] ?? policyType;
}

function FormulaSetupGuide({ components, formulas, activePolicies, onCreateComponent, onCreateFormula, onOpenPolicies }: { components: FormulaComponent[]; formulas: FormulaDefinition[]; activePolicies: PolicySummary[]; onCreateComponent: () => void; onCreateFormula: () => void; onOpenPolicies: () => void }) {
  const activePolicyCount = activePolicies.flatMap(policy => policy.versions).filter(version => version.status === 'Active' && Boolean(version.payrollEffectJson)).length;
  const steps = [
    { title: 'Có Policy có đầu ra', description: 'Khai báo điều kiện, tham số và output Payroll trong Chính sách trước.', done: activePolicyCount > 0, action: onOpenPolicies, actionLabel: 'Mở Chính sách' },
    { title: 'Tạo component đầu ra', description: 'Ví dụ: Phụ cấp ăn trưa, Thưởng KPI hoặc Khấu trừ bảo hiểm.', done: components.length > 0, action: onCreateComponent, actionLabel: 'Tạo component' },
    { title: 'Tạo công thức theo mẫu', description: 'Chọn component, Policy phù hợp và một template an toàn.', done: formulas.length > 0, action: onCreateFormula, actionLabel: 'Tạo công thức' },
    { title: 'Kiểm tra và kích hoạt', description: 'Kiểm tra → Duyệt → Kích hoạt; Payroll chỉ đọc công thức Active.', done: false, action: undefined, actionLabel: undefined },
  ];
  const currentStep = steps.findIndex(step => !step.done);
  return <section className="pol-editor-card border border-blue-100 bg-gradient-to-br from-blue-50/80 to-white">
    <div className="card-head mb-4"><div><span className="eyebrow">HƯỚNG DẪN NHANH</span><h2 className="text-base font-bold">Cấu hình một khoản lương như thế nào?</h2><p className="text-sm text-slate-500">Làm theo thứ tự dưới đây. Bạn không cần viết mã hay nhập công thức tự do.</p></div><span className="pol-link-status linked">Bước {Math.min(currentStep + 1, steps.length)}/{steps.length}</span></div>
    <div className="grid gap-3 md:grid-cols-4">{steps.map((step, index) => <div key={step.title} className={`rounded-xl border p-4 ${step.done ? 'border-emerald-200 bg-emerald-50/70' : index === currentStep ? 'border-blue-300 bg-white shadow-sm' : 'border-slate-200 bg-white/70'}`}><div className="flex items-center gap-2"><span className={`grid h-7 w-7 shrink-0 place-items-center rounded-full text-xs font-bold ${step.done ? 'bg-emerald-600 text-white' : index === currentStep ? 'bg-blue-600 text-white' : 'bg-slate-200 text-slate-500'}`}>{step.done ? '✓' : index + 1}</span><strong className="text-sm">{step.title}</strong></div><p className="mt-2 text-xs leading-5 text-slate-500">{step.description}</p>{step.action && !step.done && <button type="button" className="btn secondary compact mt-3 w-full" onClick={step.action}>{step.actionLabel}</button>}{step.done && <span className="mt-3 block text-xs font-semibold text-emerald-700">Đã sẵn sàng</span>}</div>)}</div>
  </section>;
}

export function HrFormulaLibraryRealPage() {
  const navigate = useNavigate();
  const [items, setItems] = useState<FormulaDefinition[]>([]);
  const [components, setComponents] = useState<FormulaComponent[]>([]);
  const [totalFormula, setTotalFormula] = useState<TotalPayrollFormula | null>(null);
  const [activePolicies, setActivePolicies] = useState<PolicySummary[]>([]);
  const [compositeError, setCompositeError] = useState<string | null>(null);
  const [variables, setVariables] = useState<Array<{ code: string; unit: string; sourceType: string }>>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [componentOpen, setComponentOpen] = useState(false);
  const [componentSaving, setComponentSaving] = useState(false);
  const [componentForm, setComponentForm] = useState(emptyComponentForm);
  const openComponentModal = () => { setComponentForm(emptyComponentForm()); setComponentOpen(true); };

  const load = useCallback(async () => {
    setLoading(true); setError(null);
    try {
      const [formulas, catalog, componentCatalog, policies] = await Promise.all([hrmApi.formulas(), hrmApi.formulaVariables(), hrmApi.formulaComponents(), hrmApi.activePolicies()]);
      setItems(formulas.items); setVariables(catalog.items); setComponents(componentCatalog.items);
      setActivePolicies(policies.items);
      try { setTotalFormula(await hrmApi.totalFormula()); setCompositeError(null); }
      catch (composite) { setTotalFormula(null); setCompositeError(message(composite)); }
    } catch (e) { setError(message(e)); } finally { setLoading(false); }
  }, []);
  useEffect(() => { void load(); }, [load]);

  const saveComponent = async () => {
    if (!componentForm.code.trim() || !componentForm.name.trim()) { toast.error('Nhập mã và tên component.'); return; }
    try {
      setComponentSaving(true);
      await hrmApi.createFormulaComponent({ code: componentForm.code.trim().toUpperCase(), name: componentForm.name.trim(), category: componentForm.category, outputUnit: componentForm.outputUnit, displayOrder: Number(componentForm.displayOrder) || 0 });
      toast.success('Đã tạo component bản nháp trong database.'); setComponentOpen(false); await load();
    } catch (e) { toast.error(message(e)); } finally { setComponentSaving(false); }
  };

  return (
    <main className="pol-page">
      <header className="page-header">
        <div>
          <span className="position-header-badge">CẤU HÌNH TÍNH LƯƠNG · DỮ LIỆU THẬT</span>
          <h1>Công thức tính lương</h1>
          <p>Nơi nối Policy với cách tính các khoản thu nhập, khấu trừ và phúc lợi trong Payroll.</p>
        </div>
        <div className="header-actions">
          <button className="btn secondary" onClick={() => void load()}><RefreshCw className="w-4 h-4" />Làm mới</button>
          <button className="btn secondary" onClick={openComponentModal}><Plus className="w-4 h-4" />Tạo khoản đầu ra</button>
          <button className="btn primary" onClick={() => navigate('/manage/hr/formulas/new')}><Plus className="w-4 h-4" />Tạo công thức theo mẫu</button>
        </div>
      </header>
      {loading ? <LoadingState /> : error ? <ErrorState retry={() => void load()} /> : <>
        <FormulaSetupGuide components={components} formulas={items} activePolicies={activePolicies} onCreateComponent={openComponentModal} onCreateFormula={() => navigate('/manage/hr/formulas/new')} onOpenPolicies={() => navigate('/manage/hr/policies')} />
        {totalFormula ? <section className="pol-editor-card formula-total-card"><div className="card-head"><div><span className="eyebrow">CÔNG THỨC TỔNG HỢP TỰ SINH</span><h2 className="text-base font-bold">{totalFormula.name}</h2><p className="formula-total-equation">{totalFormula.expression}</p></div><span className="pol-link-status linked">Đọc từ Policy Active</span></div><p className="text-sm text-slate-500">Formula Engine sẽ duyệt nhánh điều kiện của từng Policy tại thời điểm tính Payroll, rồi cộng/khấu trừ các output đã chọn. Không cần tạo một công thức rời cho từng chính sách.</p>{totalFormula.policies.length > 0 ? <div className="pol-table-shell mt-4"><table className="pol-data-table"><thead><tr><th>Policy</th><th>Output</th><th>Cách tính</th><th>Nhánh</th><th>Hiệu lực</th></tr></thead><tbody>{totalFormula.policies.map(item => <tr key={item.policyVersionId}><td><strong>{item.policyCode}</strong><small>{item.policyName}</small></td><td><code>{item.outputCode}</code><small>{item.displayName}</small></td><td>{item.mode} · {item.baseVariableCode}</td><td>{item.branchCount} nhánh</td><td>{item.effectiveFrom} → {item.effectiveTo ?? 'Không thời hạn'}</td></tr>)}</tbody></table></div> : <div className="pol-empty mt-4">Chưa có Policy Payroll Active có output điều kiện.</div>}{(totalFormula.policyErrors?.length ?? 0) > 0 && <div className="inline-alert warning mt-4"><strong>{totalFormula.policyErrors?.length} Policy bị chặn</strong><p>Cấu hình Payroll Effect không hợp lệ nên chưa được đưa vào công thức tổng hợp.</p>{totalFormula.policyErrors?.map(item => <small key={item.policyVersionId} className="block">{item.policyCode}: {item.message}</small>)}</div>}</section> : compositeError ? <section className="inline-alert warning"><div><strong>Chưa tải được công thức tổng hợp</strong><p>{compositeError}</p><button className="btn secondary" onClick={() => void load()}>Thử lại</button></div></section> : null}
        <section className="pol-editor-card">
          <div className="card-head">
            <div><h2 className="text-base font-bold">Danh mục component đầu ra</h2><p className="text-sm text-slate-500">Các khoản lương được công thức xuất ra, không tạo thêm cột database.</p></div>
            <span className="pol-table-count">{components.length} component</span>
          </div>
          {components.length === 0 ? <EmptyState /> : <div className="pol-table-shell"><table className="pol-data-table"><thead><tr><th>Mã component</th><th>Tên khoản</th><th>Nhóm</th><th>Đơn vị</th><th>Trạng thái</th></tr></thead><tbody>{components.map(item => <tr key={item.id}><td><code>{item.code}</code></td><td><strong>{item.name}</strong></td><td>{item.category}</td><td>{item.outputUnit}</td><td><StatusBadge status={item.status} /></td></tr>)}</tbody></table></div>}
        </section>
        <section className="pol-editor-card">
          <div className="card-head">
            <div><h2 className="text-base font-bold">Công thức đã đăng ký</h2><p className="text-sm text-slate-500">Công thức chưa liên kết Policy sẽ không được sử dụng khi tính Payroll.</p></div>
            <span className="pol-table-count">{items.length} công thức</span>
          </div>
          {items.length === 0 ? <EmptyState /> : <div className="pol-table-shell"><table className="pol-data-table formula-table"><thead><tr><th>Công thức</th><th>Component đầu ra</th><th>Template</th><th>Policy áp dụng</th><th>Hiệu lực</th><th>Trạng thái</th><th></th></tr></thead><tbody>{items.map(item => { const version = item.versions[0]; const linked = version?.policyLinkStatus === 'Linked'; return <tr key={item.id} className="pol-table-row-clickable" onClick={() => navigate(`/manage/hr/formulas/${item.id}`)}><td><strong>{item.name}</strong><small><code>{item.code}</code> · v{version?.versionNumber ?? 0}</small></td><td><code>{item.component.code}</code><small>{item.component.name}</small></td><td>{version?.templateCode ?? 'Chưa có version'}<small>{version?.outputUnit ?? '—'}</small></td><td><span className={`pol-link-status ${linked ? 'linked' : 'missing'}`}>{linked ? 'Đã liên kết' : 'Chưa liên kết'}</span><small>{linked ? `${version.policy?.code} · v${version.policy?.versionNumber}` : 'Không dùng khi tính lương'}</small></td><td>{version?.effectiveFrom ?? '—'}<small>→ {version?.effectiveTo ?? 'Không thời hạn'}</small></td><td><StatusBadge status={version?.status ?? 'Draft'} /></td><td><span className="pol-row-arrow">Xem ›</span></td></tr>; })}</tbody></table></div>}
        </section>
        <section className="pol-editor-card">
          <div className="card-head"><div><h2 className="text-base font-bold">Biến đầu vào được phép</h2><p className="text-sm text-slate-500">Catalog do backend kiểm soát; UI không gửi property path tùy ý.</p></div><span className="pol-table-count">{variables.length} biến</span></div>
          {variables.length === 0 ? <EmptyState /> : <div className="pol-table-shell"><table className="pol-data-table"><thead><tr><th>Mã biến</th><th>Đơn vị</th><th>Nguồn dữ liệu</th></tr></thead><tbody>{variables.map(item => <tr key={item.code}><td><code>{item.code}</code></td><td>{item.unit}</td><td>{item.sourceType}</td></tr>)}</tbody></table></div>}
        </section>
      </>}
      {componentOpen && <div className="modal-backdrop" role="presentation" onClick={() => setComponentOpen(false)}><div className="modal" role="dialog" aria-modal="true" aria-labelledby="formula-component-title" onClick={event => event.stopPropagation()}><div className="modal-head"><div><span className="eyebrow">FORMULA CATALOG</span><h2 id="formula-component-title">Tạo component đầu ra</h2></div><button className="icon-btn" aria-label="Đóng" onClick={() => setComponentOpen(false)}><X /></button></div><p className="text-sm text-slate-500">Component là khoản sẽ xuất hiện trong kết quả tính lương.</p><div className="pol-form-grid"><label className="pol-field"><span>Mã component *</span><input value={componentForm.code} onChange={event => setComponentForm({ ...componentForm, code: event.target.value.toUpperCase() })} placeholder="ALLOWANCE_MEAL" /></label><label className="pol-field"><span>Tên component *</span><input value={componentForm.name} onChange={event => setComponentForm({ ...componentForm, name: event.target.value })} placeholder="Phụ cấp ăn trưa" /></label><label className="pol-field"><span>Nhóm khoản *</span><select value={componentForm.category} onChange={event => setComponentForm({ ...componentForm, category: event.target.value })}><option value="Earning">Thu nhập</option><option value="Deduction">Khấu trừ</option><option value="EmployerCost">Chi phí công ty</option><option value="Information">Thông tin</option></select></label><label className="pol-field"><span>Đơn vị kết quả *</span><select value={componentForm.outputUnit} onChange={event => setComponentForm({ ...componentForm, outputUnit: event.target.value })}><option value="VND">Tiền (VND)</option><option value="Percent">Phần trăm</option><option value="Factor">Hệ số</option><option value="Quantity">Số lượng</option></select></label><label className="pol-field"><span>Thứ tự hiển thị</span><input type="number" min="0" value={componentForm.displayOrder} onChange={event => setComponentForm({ ...componentForm, displayOrder: event.target.value })} /></label></div><div className="modal-actions"><button className="btn secondary" onClick={() => setComponentOpen(false)}>Hủy</button><button className="btn primary" disabled={componentSaving} onClick={() => void saveComponent()}>{componentSaving ? 'Đang lưu…' : 'Lưu component bản nháp'}</button></div></div></div>}
    </main>
  );
}

export function HrFormulaBuilderRealPage() {
  const { formulaId } = useParams();
  const navigate = useNavigate();
  const [detail, setDetail] = useState<FormulaDefinition | null>(null);
  const [components, setComponents] = useState<FormulaComponent[]>([]);
  const [policies, setPolicies] = useState<PolicySummary[]>([]);
  const [readiness, setReadiness] = useState<FormulaReadiness | null>(null);
  const [saving, setSaving] = useState(false);
  const [loading, setLoading] = useState(Boolean(formulaId));
  const [creatingVersion, setCreatingVersion] = useState(false);
  const [form, setForm] = useState({ code: '', name: '', componentCode: '', policyVersionId: '', templateCode: 'FIXED_AMOUNT', constantValue: '0', primaryVariableCode: 'BASE_SALARY', secondaryVariableCode: 'PAYABLE_DAYS', effectiveFrom: today(), effectiveTo: '', changeReason: 'Tạo công thức theo template an toàn.' });

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [comps, activePolicies] = await Promise.all([hrmApi.formulaComponents(), hrmApi.activePolicies()]);
      setComponents(comps.items);
      setPolicies(activePolicies.items);
      if (formulaId) {
        const value = await hrmApi.formula(formulaId);
        const version = value.versions[0];
        setDetail(value);
        setCreatingVersion(false);
        setReadiness(null);
        setForm({ code: value.code, name: value.name, componentCode: value.component.code, policyVersionId: version?.policyVersionId ?? '', templateCode: version?.templateCode ?? 'FIXED_AMOUNT', constantValue: '0', primaryVariableCode: version?.bindings[0]?.code ?? 'BASE_SALARY', secondaryVariableCode: version?.bindings[1]?.code ?? 'PAYABLE_DAYS', effectiveFrom: version?.effectiveFrom ?? today(), effectiveTo: version?.effectiveTo ?? '', changeReason: 'Tạo version mới theo thay đổi đã duyệt.' });
      }
    } catch (e) { toast.error(message(e)); }
    finally { setLoading(false); }
  }, [formulaId]);

  useEffect(() => { void load(); }, [load]);

  const selectedPolicyType = policyTypeForComponent(form.componentCode);
  const allActivePolicyVersions = activePolicyVersions(policies);
  const policyVersions = !form.componentCode ? [] : selectedPolicyType ? allActivePolicyVersions.filter(policy => policy.policyType === selectedPolicyType) : allActivePolicyVersions;
  const version = detail?.versions[0];
  const editable = !detail || creatingVersion;
  const buildInput = (): FormulaDraftInput => ({
    policyVersionId: form.policyVersionId || null,
    templateCode: form.templateCode,
    constantValue: Number(form.constantValue),
    primaryVariableCode: form.templateCode === 'FIXED_AMOUNT' ? null : form.primaryVariableCode,
    secondaryVariableCode: form.templateCode === 'PRORATE_BY_DAYS' ? form.secondaryVariableCode : null,
    effectiveFrom: form.effectiveFrom,
    effectiveTo: form.effectiveTo || null,
    negativePolicy: 'Error',
    operationBudget: 20,
    changeReason: form.changeReason,
    bindings: [...(form.templateCode === 'FIXED_AMOUNT' ? [] : [{ variableCode: form.primaryVariableCode, isRequired: true, defaultValueJson: null }]), ...(form.templateCode === 'PRORATE_BY_DAYS' ? [{ variableCode: form.secondaryVariableCode, isRequired: true, defaultValueJson: null }] : [])]
  });

  const submit = async () => {
    if (!form.name.trim() || !form.componentCode || !form.policyVersionId || (!formulaId && !form.code.trim()) || !form.effectiveFrom || !form.changeReason.trim()) {
      toast.error('Nhập đủ mã, tên, component, Policy, ngày hiệu lực và lý do.');
      return;
    }
    try {
      setSaving(true);
      if (detail && formulaId) {
        await hrmApi.createFormulaVersion(detail.id, detail.version, buildInput());
        toast.success('Đã tạo version công thức mới trong database.');
        await load();
        return;
      }
      const created = await hrmApi.createFormula({ ...buildInput(), code: form.code, name: form.name, componentCode: form.componentCode, ruleKey: 'DEFAULT' });
      toast.success('Đã lưu bản nháp công thức vào database.');
      navigate(`/manage/hr/formulas/${created.id}`);
    } catch (e) { toast.error(message(e)); }
    finally { setSaving(false); }
  };

  const startVersion = () => {
    if (!detail || !version) return;
    setCreatingVersion(true);
    setReadiness(null);
    setForm({ ...form, policyVersionId: version.policyVersionId ?? '', templateCode: version.templateCode, effectiveFrom: version.effectiveFrom, effectiveTo: version.effectiveTo ?? '', changeReason: 'Tạo version mới theo thay đổi đã duyệt.' });
  };

  if (loading) return <LoadingState />;
  if (formulaId && !detail) return <ErrorState retry={() => void load()} />;

  const lifecycle = async (action: 'validate' | 'approve' | 'activate' | 'inactivate' | 'cancel') => {
    if (!detail || !version) return;
    try {
      if (action === 'validate') await hrmApi.validateFormula(detail.id, version.id, version.version);
      if (action === 'approve') await hrmApi.approveFormula(detail.id, version.id, version.version, 'Duyệt công thức.');
      if (action === 'activate') await hrmApi.activateFormula(detail.id, version.id, version.version, 'Kích hoạt công thức.');
      if (action === 'inactivate') await hrmApi.inactivateFormula(detail.id, version.id, version.version, 'Ngừng áp dụng để thay version mới.');
      if (action === 'cancel') await hrmApi.cancelFormula(detail.id, version.id, version.version, 'Hủy bản nháp không còn sử dụng.');
      toast.success('Đã cập nhật vòng đời công thức.');
      await load();
    } catch (e) { toast.error(message(e)); }
  };

  const checkReadiness = async () => {
    if (!detail || !version) return;
    try { setReadiness(await hrmApi.formulaReadiness(detail.id, version.id)); }
    catch (e) { toast.error(message(e)); }
  };

  return <main className="pol-page"><header className="page-header"><div><span className="position-header-badge">CẤU HÌNH CÔNG THỨC · CÓ KIỂM SOÁT</span><h1>{detail ? detail.name : 'Tạo công thức tính khoản lương'}</h1><p>Chọn mẫu có sẵn; hệ thống tự kiểm tra biến, đơn vị, Policy và thời gian hiệu lực.</p></div><button className="btn secondary" onClick={() => navigate('/manage/hr/formulas')}><ArrowLeft className="w-4 h-4" />Quay lại thư viện</button></header><section className="pol-editor-card"><div className="mb-5 rounded-xl border border-blue-100 bg-blue-50/70 p-4 text-sm text-blue-900"><strong>Công thức dùng để làm gì?</strong><p className="mt-1 leading-6">Ví dụ: Policy “Phụ cấp ăn trưa” cung cấp điều kiện và mức tiền; công thức này quyết định cách đưa khoản đó vào kết quả Payroll. Không nhập chuỗi công thức tự do.</p></div><div className="pol-form-grid"><label className="pol-field"><span>Mã công thức *</span><input disabled={Boolean(detail)} value={form.code} onChange={e => setForm({ ...form, code: e.target.value.toUpperCase() })} placeholder="Ví dụ: MEAL_ALLOWANCE" /></label><label className="pol-field"><span>Tên dễ hiểu *</span><input disabled={Boolean(detail)} value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} placeholder="Ví dụ: Tính phụ cấp ăn trưa" /></label><label className="pol-field"><span>Khoản tiền đầu ra *</span><select disabled={Boolean(detail)} value={form.componentCode} onChange={e => { setForm({ ...form, componentCode: e.target.value, policyVersionId: '' }); }}><option value="">Chọn khoản cần tính</option>{components.map(c => <option key={c.id} value={c.code}>{c.name} · {c.code}</option>)}</select><small className="text-xs font-normal text-slate-500">Khoản này sẽ xuất hiện trong chi tiết phiếu lương.</small></label><label className="pol-field"><span>Chính sách cung cấp điều kiện *</span><select disabled={!editable} value={form.policyVersionId} onChange={e => setForm({ ...form, policyVersionId: e.target.value })}><option value="">{selectedPolicyType ? `Chọn Policy ${policyTypeLabel(selectedPolicyType)} đang Active` : 'Chọn khoản tiền trước'}</option>{policyVersions.map(policy => <option key={policy.id} value={policy.id}>{policy.label} · {policyTypeLabel(policy.policyType)}</option>)}</select><small className="text-xs font-normal text-slate-500">Chỉ hiển thị Policy tương thích với khoản tiền đã chọn.</small></label><label className="pol-field"><span>Mẫu tính *</span><select disabled={!editable} value={form.templateCode} onChange={e => setForm({ ...form, templateCode: e.target.value })}><option value="FIXED_AMOUNT">Số tiền cố định</option><option value="MULTIPLY">Hệ số × biến</option><option value="PRORATE_BY_DAYS">Phân bổ theo ngày</option></select><small className="text-xs font-normal text-slate-500">Chọn mẫu thay vì viết công thức thủ công.</small></label><label className="pol-field"><span>Giá trị hoặc hệ số</span><input disabled={!editable} type="number" value={form.constantValue} onChange={e => setForm({ ...form, constantValue: e.target.value })} /><small className="text-xs font-normal text-slate-500">Đơn vị được kiểm tra theo khoản đầu ra.</small></label>{form.templateCode !== 'FIXED_AMOUNT' && <label className="pol-field"><span>Biến chính</span><select disabled={!editable} value={form.primaryVariableCode} onChange={e => setForm({ ...form, primaryVariableCode: e.target.value })}><option>BASE_SALARY</option><option>POLICY_AMOUNT</option><option>POLICY_RATE</option></select></label>}{form.templateCode === 'PRORATE_BY_DAYS' && <label className="pol-field"><span>Biến số ngày</span><select disabled={!editable} value={form.secondaryVariableCode} onChange={e => setForm({ ...form, secondaryVariableCode: e.target.value })}><option>PAYABLE_DAYS</option><option>PAID_LEAVE_DAYS</option></select></label>}<label className="pol-field"><span>Hiệu lực từ *</span><input disabled={!editable} type="date" value={form.effectiveFrom} onChange={e => setForm({ ...form, effectiveFrom: e.target.value })} /></label><label className="pol-field"><span>Hiệu lực đến</span><input disabled={!editable} type="date" value={form.effectiveTo} onChange={e => setForm({ ...form, effectiveTo: e.target.value })} /></label><label className="pol-field full"><span>Lý do thay đổi *</span><input disabled={!editable} value={form.changeReason} onChange={e => setForm({ ...form, changeReason: e.target.value })} /></label></div>{!detail || creatingVersion ? <><p className="text-sm text-amber-600 mt-3">{creatingVersion ? 'Đây là version mới; version cũ vẫn giữ nguyên để truy vết.' : 'Thứ tự bắt buộc: tạo Policy có output → tạo khoản tiền đầu ra → tạo công thức theo mẫu.'}</p><div className="modal-actions"><button className="btn secondary" onClick={() => creatingVersion ? setCreatingVersion(false) : navigate('/manage/hr/formulas')}>Hủy</button><button className="btn primary" disabled={saving || !form.policyVersionId || !form.componentCode} onClick={() => void submit()}>{saving ? 'Đang lưu…' : creatingVersion ? 'Tạo version mới' : 'Lưu bản nháp'}</button></div></> : <div className="pol-action-bar"><StatusBadge status={version?.status ?? 'Draft'} />{version?.policyLinkStatus === 'Linked' ? <span className="text-sm text-emerald-600">Policy: {version.policy?.code} · v{version.policy?.versionNumber}</span> : <span className="text-sm text-amber-600">Chưa liên kết Policy · không được kích hoạt</span>}{version?.status === 'Draft' && <button className="btn secondary" onClick={() => void lifecycle('validate')}><CheckCircle2 className="w-4 h-4" />Kiểm tra</button>}{version?.status === 'Validated' && <button className="btn secondary" onClick={() => void lifecycle('approve')}>Duyệt</button>}{version?.status === 'Approved' && <button className="btn primary" onClick={() => void lifecycle('activate')}>Kích hoạt</button>}{version?.status === 'Active' && <button className="btn secondary" onClick={() => void lifecycle('inactivate')}>Ngừng áp dụng</button>}{(version?.status === 'Draft' || version?.status === 'Validated' || version?.status === 'Approved') && <button className="btn secondary" onClick={() => void lifecycle('cancel')}>Hủy version</button>}<button className="btn secondary" onClick={startVersion}><Plus className="w-4 h-4" />Tạo version mới</button><button className="btn secondary" onClick={() => void checkReadiness()}>Kiểm tra sẵn sàng</button><button className="btn secondary" onClick={() => navigate(`/manage/hr/formulas/${detail.id}/simulate`)}><Play className="w-4 h-4" />Mô phỏng</button></div>}{readiness && <div className="mt-4 rounded-xl border border-slate-200 bg-slate-50 p-4"><div className="flex items-center justify-between"><strong>Readiness version hiện tại</strong><StatusBadge status={readiness.canActivate ? 'Ready' : 'Blocked'} /></div>{readiness.checks.map(check => <div key={check.code} className="mt-2 flex gap-2 text-sm"><span>{check.passed ? '✓' : '⚠'}</span><span>{check.message}</span></div>)}</div>}</section></main>;
}

export function HrFormulaSimulationRealPage() { const { formulaId = '' } = useParams(); const navigate = useNavigate(); const [formula, setFormula] = useState<FormulaDefinition | null>(null); const [base, setBase] = useState('10000000'); const [result, setResult] = useState<{ value: number; unit: string; trace: string[] } | null>(null); useEffect(() => { void hrmApi.formula(formulaId).then(setFormula).catch(e => toast.error(message(e))); }, [formulaId]); const run = async () => { if (!formula) return; try { setResult(await hrmApi.simulateFormula(formula.id, formula.versions[0].id, { BASE_SALARY: Number(base), PAYABLE_DAYS: 22, STANDARD_WORKING_DAYS: 22 })); } catch (e) { toast.error(message(e)); } }; return <main className="pol-page"><header className="page-header"><div><span className="position-header-badge">SIMULATION · KHÔNG GHI PAYROLL</span><h1>Mô phỏng công thức</h1><p>Chạy bằng input mẫu; không tạo dòng lương hay thay đổi dữ liệu nghiệp vụ.</p></div><button className="btn secondary" onClick={() => navigate(`/manage/hr/formulas/${formulaId}`)}><ArrowLeft className="w-4 h-4" />Quay lại</button></header>{!formula ? <LoadingState /> : <section className="pol-editor-card"><label className="pol-field max-w-sm"><span>Base salary mẫu (VND)</span><input type="number" value={base} onChange={e => setBase(e.target.value)} /></label><button className="btn primary mt-4" onClick={() => void run()}><Play className="w-4 h-4" />Chạy mô phỏng</button>{result && <div className="mt-5 rounded-xl bg-emerald-50 p-4"><strong>Kết quả: {result.value.toLocaleString('vi-VN')} {result.unit}</strong>{result.trace.map(x => <p key={x} className="text-sm">{x}</p>)}</div>}</section>}</main>; }

export function HrFormulaComparisonRealPage() { return <main className="pol-page"><h1>So sánh version công thức</h1><p>Chức năng so sánh cần tối thiểu hai version. Hãy tạo version mới từ công thức để so sánh dữ liệu thật.</p></main>; }
