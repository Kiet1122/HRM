import { useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  BrainCircuit,
  CheckCircle2,
  Clock3,
  RefreshCw,
  Send,
  ShieldCheck,
  Sparkles,
  UserRoundCheck,
  XCircle,
} from 'lucide-react';
import { toast } from 'sonner';
import { hrmApi, type AiAnalysisRun, type AiInsight } from '@/core/api/hrm-api';
import { ApiProblem } from '@/core/api/http-client';

type AiUseCase = { id: string; code: string; definitionVersion: number; purpose: string; modelClass: string; minimumCohort: number; status: string };
type AssistantAnswer = {
  answer: string;
  citations: Array<{ code: string; definitionVersion: number; sourceOwner: string }>;
  asOf: string;
  limitations: string[];
  safetyStatus: string;
  advisory: boolean;
  provider?: string;
  model?: string | null;
};
type InsightEvidence = { featureSchema?: string; values?: number[]; dateRange?: { From?: string; To?: string } };

const reviewLabels: Record<string, string> = { New: 'Chờ HR kiểm tra', Reviewed: 'Đã xem', AcceptedAsLead: 'Đang kiểm tra', Dismissed: 'Đã đóng' };
const metricLabels: Record<string, string> = {
  ActiveAccounts: 'Tài khoản đang hoạt động', ActiveHeadcount: 'Số nhân viên đang làm việc',
  ApprovedOvertimeHours: 'Giờ tăng ca đã duyệt', AttendancePresenceRate: 'Tỷ lệ có chấm công',
  LockedAccounts: 'Tài khoản đang khóa', OpenAttendanceExceptions: 'Ngoại lệ chấm công đang mở',
  PayrollNetCost: 'Tổng lương thực nhận',
};
const sourceLabels: Record<string, string> = { Attendance: 'Chấm công', Employee: 'Nhân viên', IAM: 'Tài khoản', Overtime: 'Tăng ca', Payroll: 'Tiền lương' };
const assistantQuestionGroups = [
  { label: 'Chấm công', questions: [
    'Tỷ lệ hiện diện được tính như thế nào?',
    'Đi muộn cộng dồn có nghĩa là gì?',
    'Ngoại lệ chấm công đang mở là gì?',
    'Thiếu chấm công cần kiểm tra theo trình tự nào?',
  ] },
  { label: 'Tăng ca', questions: [
    'Giờ tăng ca đã duyệt nghĩa là gì?',
    'Khi nào giờ tăng ca được ghi nhận?',
  ] },
  { label: 'Cách xử lý và sử dụng AI', questions: [
    'Khi nào chọn “Tôi sẽ kiểm tra”?',
    'Khi nào chọn “Không cần xử lý”?',
    'Trợ lý AI có tự sửa công hoặc duyệt yêu cầu không?',
  ] },
];

function readEvidence(value: string): InsightEvidence {
  try { return JSON.parse(value) as InsightEvidence; } catch { return {}; }
}

function formatDate(value: string) {
  const [year, month, day] = value.split('-');
  return year && month && day ? `${day}/${month}/${year}` : value;
}

function validateDateRange(from: string, to: string) {
  if (!from || !to) return 'Vui lòng chọn đầy đủ ngày bắt đầu và ngày kết thúc.';
  const start = Date.parse(`${from}T00:00:00Z`);
  const end = Date.parse(`${to}T00:00:00Z`);
  if (Number.isNaN(start) || Number.isNaN(end)) return 'Ngày phân tích không hợp lệ.';
  if (end < start) return 'Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.';
  if ((end - start) / 86_400_000 > 366) return 'Khoảng phân tích tối đa là 366 ngày.';
  return '';
}

function InsightCard({ item, director, busy, onReview }: {
  item: AiInsight;
  director: boolean;
  busy: boolean;
  onReview: (item: AiInsight, outcome: 'AcceptedAsLead' | 'Dismissed') => void;
}) {
  const evidence = readEvidence(item.evidenceJson);
  const values = evidence.values ?? [];
  const features = [
    { label: 'Đi muộn cộng dồn', value: values[0], unit: 'phút' },
    { label: 'Lượt thiếu chấm công', value: values[1], unit: 'lượt' },
    { label: 'Lần điều chỉnh công', value: values[2], unit: 'lần' },
    { label: 'Thời gian tăng ca', value: values[3], unit: 'giờ' },
  ];
  const employeeNumber = item.summary.match(/\b[A-Z]{1,4}-?\d{2,}\b/i)?.[0];

  return <article className="ai-insight-card">
    <div className="ai-insight-main">
      <div className="ai-insight-icon"><AlertCircle aria-hidden="true" /></div>
      <div className="ai-insight-copy">
        <div className="ai-insight-heading"><strong>{employeeNumber ? `Nhân viên ${employeeNumber} có dấu hiệu cần đối chiếu` : 'Có dấu hiệu cần đối chiếu'}</strong><span className={`ai-review-badge status-${item.reviewStatus.toLowerCase()}`}>{reviewLabels[item.reviewStatus] ?? 'Chờ HR kiểm tra'}</span></div>
        <p>Đây là gợi ý kiểm tra, không xác nhận nhân viên vi phạm.</p>
        <small>{evidence.dateRange?.From && evidence.dateRange?.To ? `Khoảng ngày ${formatDate(evidence.dateRange.From)} – ${formatDate(evidence.dateRange.To)} · ` : ''}Ghi nhận lúc {new Date(item.asOf).toLocaleString('vi-VN')}</small>
      </div>
    </div>
    {values.length > 0 && <><strong className="ai-evidence-title">Số liệu cần đối chiếu</strong><div className="ai-evidence-grid">
      {features.map(feature => <div className="ai-evidence-item" key={feature.label}>
        <span>{feature.label}</span><strong>{Number(feature.value ?? 0).toLocaleString('vi-VN')} <small>{feature.unit}</small></strong>
      </div>)}
    </div></>}
    <div className="ai-insight-footer">
      <span className="ai-human-note"><ShieldCheck aria-hidden="true" /> Gợi ý để HR xác minh trên bản ghi chấm công</span>
      {!director && item.reviewStatus === 'New' && <div className="ai-review-actions">
        <button className="btn secondary" disabled={busy} onClick={() => onReview(item, 'AcceptedAsLead')}><UserRoundCheck aria-hidden="true" /> Tôi sẽ kiểm tra</button>
        <button className="btn ghost" disabled={busy} onClick={() => onReview(item, 'Dismissed')}><XCircle aria-hidden="true" /> Không cần xử lý</button>
      </div>}
    </div>
  </article>;
}

export function AiAnalyticsCenter({ director = false }: { director?: boolean }) {
  const now = new Date();
  const [from, setFrom] = useState(`${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-01`);
  const [to, setTo] = useState(now.toISOString().slice(0, 10));
  const [useCases, setUseCases] = useState<AiUseCase[]>([]);
  const [code, setCode] = useState('');
  const [insights, setInsights] = useState<AiInsight[]>([]);
  const [analysis, setAnalysis] = useState<AiAnalysisRun | null>(null);
  const [question, setQuestion] = useState('Giải thích các chỉ số chấm công cần HR kiểm tra.');
  const [answer, setAnswer] = useState<AssistantAnswer | null>(null);
  const [assistantError, setAssistantError] = useState('');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [runError, setRunError] = useState('');

  const latestRunInsights = useMemo(() => {
    if (insights.length === 0) return [];
    const latest = insights.reduce((current, candidate) => Date.parse(candidate.asOf) > Date.parse(current.asOf) ? candidate : current);
    return insights.filter(item => item.runId === latest.runId);
  }, [insights]);
  const pendingCount = latestRunInsights.filter(item => item.reviewStatus === 'New').length;
  const inProgressCount = latestRunInsights.filter(item => item.reviewStatus === 'AcceptedAsLead').length;
  const dateRangeError = validateDateRange(from, to);

  const load = async () => {
    setLoading(true);
    setError('');
    try {
      const [catalog, list] = await Promise.all([hrmApi.aiUseCases(), hrmApi.aiInsights()]);
      setUseCases(catalog.items);
      setCode(current => catalog.items.some(item => item.code === current) ? current : catalog.items[0]?.code ?? '');
      setInsights(list.items);
    } catch {
      setError('Chưa tải được dữ liệu. Hãy kiểm tra kết nối rồi chọn “Thử tải lại”.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  const run = async () => {
    setRunError(dateRangeError);
    if (dateRangeError || !code) return;

    setBusy(true);
    try {
      const result = await hrmApi.runAiAnalysis(code, from, to);
      setAnalysis(result);
      setInsights(result.insights);
      toast.success(`Đã kiểm tra xong. Có ${result.insights.length} dấu hiệu cần đối chiếu.`);
    } catch {
      const message = 'Chưa kiểm tra được dữ liệu. Hãy thử lại sau.';
      setRunError(message);
      toast.error(message);
    } finally {
      setBusy(false);
    }
  };

  const review = async (item: AiInsight, outcome: 'AcceptedAsLead' | 'Dismissed') => {
    setBusy(true);
    try {
      await hrmApi.reviewAiInsight(item.id, item.version, outcome, outcome === 'Dismissed' ? 'NOT_ACTIONABLE' : 'REQUIRES_HUMAN_CHECK');
      await load();
      toast.success('Đã lưu trạng thái kiểm tra. Dữ liệu chấm công không bị thay đổi.');
    } catch {
      toast.error('Chưa lưu được trạng thái. Hãy tải lại trang rồi thử lại.');
    } finally {
      setBusy(false);
    }
  };

  const ask = async () => {
    if (question.trim().length < 3) return;
    setAssistantError('');
    setBusy(true);
    try {
      setAnswer(await hrmApi.askAiAssistant(question));
    } catch (error) {
      const message = error instanceof ApiProblem && error.problem.detail
        ? error.problem.detail
        : 'Trợ lý chưa trả lời được. Hãy thử lại sau ít phút.';
      setAssistantError(message);
      toast.error(message);
    } finally {
      setBusy(false);
    }
  };

  return <main className="page ai-analytics-page">
    <header className="page-header ai-page-header">
      <div>
        <span className="eyebrow"><Sparkles aria-hidden="true" /> HỖ TRỢ KIỂM TRA CHẤM CÔNG</span>
        <h1>{director ? 'Tổng hợp tình hình nhân sự' : 'Trợ lý nhân sự'}</h1>
        <p>{director ? 'Xem thông tin tổng hợp để biết phần nào cần theo dõi.' : 'Tìm bản ghi chấm công cần kiểm tra và hỏi trợ lý khi cần giải thích.'}</p>
      </div>
      <button className="btn secondary" disabled={loading} onClick={() => void load()}><RefreshCw aria-hidden="true" /> Tải lại dữ liệu</button>
    </header>

    <section className="ai-safety-banner">
      <div className="ai-safety-icon"><ShieldCheck aria-hidden="true" /></div>
      <div><strong>AI chỉ gợi ý — HR quyết định</strong><p>Hệ thống không tự sửa công, duyệt yêu cầu hay kết luận nhân viên sai. Hãy mở bản ghi chấm công để xác minh trước khi xử lý.</p></div>
    </section>

    {error && <div className="inline-alert danger ai-load-error"><AlertCircle aria-hidden="true" /><span>{error}</span><button className="btn secondary" onClick={() => void load()}>Thử tải lại</button></div>}

    <section className="ai-howto" aria-label="Cách sử dụng">
      <div><span>1</span><p><strong>Chọn ngày</strong><small>Khoảng cần kiểm tra</small></p></div>
      <div><span>2</span><p><strong>Bấm kiểm tra</strong><small>Chờ hệ thống đối chiếu</small></p></div>
      <div><span>3</span><p><strong>Xác minh kết quả</strong><small>Mở bản ghi gốc trước khi xử lý</small></p></div>
    </section>

    <section className="ai-overview-grid" aria-label="Tình trạng kiểm tra">
      <div className="ai-overview-card"><span className="ai-overview-icon amber"><AlertCircle aria-hidden="true" /></span><div><small>Chờ HR kiểm tra · đợt mới nhất</small><strong>{loading ? '…' : pendingCount}</strong></div></div>
      <div className="ai-overview-card"><span className="ai-overview-icon blue"><UserRoundCheck aria-hidden="true" /></span><div><small>Đang kiểm tra · đợt mới nhất</small><strong>{loading ? '…' : inProgressCount}</strong></div></div>
      <div className="ai-overview-card ai-overview-explain"><span className="ai-overview-icon green"><ShieldCheck aria-hidden="true" /></span><div><small>Ai xem được kết quả</small><strong>{director ? 'Chỉ số tổng hợp' : 'Người có quyền HR'}</strong></div></div>
    </section>

    <div className="ai-content-grid">
      <section className="card ai-run-card">
        <div className="ai-section-heading">
          <span className="ai-step-number">1</span><div><h2>Chọn thời gian cần kiểm tra</h2><p>Hệ thống xem giờ đi muộn, lượt thiếu chấm công, điều chỉnh công và thời gian tăng ca.</p></div>
        </div>
        <div className="ai-form-grid">
          {useCases.length > 1
            ? <label className="field ai-field-wide">Nội dung kiểm tra
              <select value={code} onChange={event => { setCode(event.target.value); setRunError(''); setAnalysis(null); }} disabled={loading || busy}>
                {useCases.map(item => <option key={item.code} value={item.code}>{item.purpose}</option>)}
              </select>
            </label>
            : <div className="ai-check-type"><strong>Đang kiểm tra</strong><span>Chấm công và tăng ca</span><small>Hệ thống chỉ đưa ra gợi ý; không chấm điểm nhân viên.</small></div>}
          <label className="field">Từ ngày<input type="date" lang="vi-VN" value={from} max={to || undefined} onChange={event => { setFrom(event.target.value); setRunError(''); setAnalysis(null); }} /></label>
          <label className="field">Đến ngày<input type="date" lang="vi-VN" value={to} min={from || undefined} onChange={event => { setTo(event.target.value); setRunError(''); setAnalysis(null); }} /></label>
        </div>
        <div className="ai-run-bottom">
          <span><Clock3 aria-hidden="true" /> Tối đa 366 ngày mỗi lần</span>
          <button className="btn primary" disabled={busy || loading || !code || !!dateRangeError} onClick={() => void run()}>
            <BrainCircuit aria-hidden="true" /> {busy ? 'Đang kiểm tra…' : 'Kiểm tra dữ liệu'}
          </button>
        </div>
        {(runError || (dateRangeError && from && to)) && <div className="ai-inline-error" role="alert"><AlertCircle aria-hidden="true" />{runError || dateRangeError}</div>}
        {analysis && <div className="ai-run-receipt"><CheckCircle2 aria-hidden="true" /><span><strong>Đã kiểm tra xong</strong> · {formatDate(analysis.from)} – {formatDate(analysis.to)} · Có {analysis.insights.length} dấu hiệu cần HR đối chiếu.</span></div>}
      </section>

      <section className="card ai-insights-panel">
        <div className="ai-section-heading ai-insights-heading">
          <span className="ai-step-number">2</span><div><h2>Kết quả cần đối chiếu</h2><p>Chỉ hiển thị kết quả của đợt kiểm tra mới nhất; mỗi dòng là gợi ý cần xác minh.</p></div><span className="ai-count-pill">{loading ? '…' : latestRunInsights.length}</span>
        </div>
        <div className="ai-human-review-note"><UserRoundCheck aria-hidden="true" /><span>Không phải kết luận sai phạm, không phải căn cứ kỷ luật.</span></div>
        {loading ? <div className="ai-empty-state"><RefreshCw className="ai-spin" aria-hidden="true" /><strong>Đang tải tín hiệu…</strong></div>
          : latestRunInsights.length === 0 ? <div className="ai-empty-state"><CheckCircle2 aria-hidden="true" /><strong>Chưa thấy dấu hiệu cần ưu tiên</strong><p>Điều này không thay thế việc kiểm tra công thường xuyên.</p></div>
            : <div className="ai-insight-list">{latestRunInsights.map(item => <InsightCard key={item.id} item={item} director={director} busy={busy} onReview={(candidate, outcome) => void review(candidate, outcome)} />)}</div>}
      </section>
    </div>

    <section className="card ai-assistant-card">
      <div className="ai-assistant-intro">
        <span className="ai-assistant-icon"><BrainCircuit aria-hidden="true" /></span>
        <div><span className="eyebrow">3 · KHI CẦN GIẢI THÍCH</span><h2>Hỏi trợ lý nhân sự</h2><p>Hỏi về cách hiểu dữ liệu hoặc quy trình. Trợ lý không xem hồ sơ cá nhân và không thao tác thay bạn.</p></div>
        <span className="ai-prototype-pill">AI giải thích · HR quyết định</span>
      </div>
      <div className="ai-question-suggestions" aria-label="Câu hỏi có sẵn">
        <p className="ai-question-suggestions-help">Chọn câu hỏi để điền nhanh, hoặc tự nhập câu hỏi trong các chủ đề này.</p>
        {assistantQuestionGroups.map(group => <div className="ai-question-group" key={group.label}>
          <strong>{group.label}</strong>
          <div>{group.questions.map(suggestion => <button className="btn ghost" key={suggestion} onClick={() => { setQuestion(suggestion); setAssistantError(''); }}>{suggestion}</button>)}</div>
        </div>)}
      </div>
      <label className="field ai-question-field">Câu hỏi của bạn
        <textarea rows={3} maxLength={300} value={question} onChange={event => setQuestion(event.target.value)} placeholder="Hỏi về chấm công, ngoại lệ hoặc tăng ca…" />
        <small>{question.length}/300 ký tự · Chỉ hỏi về chấm công, ngoại lệ, tăng ca hoặc cách dùng AI. Câu hỏi được gửi tới dịch vụ AI bên ngoài. Không nhập dữ liệu cá nhân.</small>
      </label>
      <div className="ai-ask-actions"><button className="btn primary" disabled={busy || question.trim().length < 3} onClick={() => void ask()}><Send aria-hidden="true" /> {busy ? 'Đang trả lời…' : 'Gửi câu hỏi'}</button></div>
      {assistantError && <div className="ai-inline-error" role="alert"><AlertCircle aria-hidden="true" />{assistantError}<button className="btn secondary" disabled={busy} onClick={() => void ask()}>Thử lại</button></div>}
      {answer && <div className={`ai-answer-card ${answer.safetyStatus === 'Refused' ? 'is-refused' : ''}`}>
        <div className="ai-answer-heading">{answer.safetyStatus === 'Refused' ? <AlertCircle aria-hidden="true" /> : <Sparkles aria-hidden="true" />}<strong>{answer.safetyStatus === 'Refused' ? 'Không thể trả lời yêu cầu này' : 'Câu trả lời tham khảo'}</strong>{answer.provider === 'Groq' && <span className="ai-provider-badge">Trợ lý AI</span>}</div>
        <p>{answer.answer}</p>
        {answer.citations.length > 0 && <div className="ai-citations"><strong>Thông tin tham khảo</strong>{answer.citations.map(source => <span key={`${source.code}-${source.definitionVersion}`}>{metricLabels[source.code] ?? source.code} · {sourceLabels[source.sourceOwner] ?? source.sourceOwner}</span>)}</div>}
        <p className="ai-answer-warning">Trợ lý có thể nhầm. Hãy kiểm tra hướng dẫn và dữ liệu trong hệ thống trước khi xử lý.</p>
        <details className="ai-answer-details"><summary>Về quyền riêng tư</summary><ul>{answer.limitations.map(limit => <li key={limit}>{limit}</li>)}</ul></details>
        <small>Trả lời lúc {new Date(answer.asOf).toLocaleString('vi-VN')} · Chỉ để tham khảo</small>
      </div>}
    </section>
  </main>;
}
