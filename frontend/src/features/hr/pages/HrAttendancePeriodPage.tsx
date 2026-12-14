import { useState } from 'react';
import { LockKeyhole, RefreshCw, ShieldCheck, Clock, AlertTriangle, Sparkles, Calendar, CheckCircle2, AlertCircle, X } from 'lucide-react';
import { toast } from 'sonner';
import { useNavigate, useParams } from 'react-router-dom';
import { ApiProblem } from '@/core/api/http-client';
import { AttendanceNavTabs } from './HrAttendancePages';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import {
  useAttendancePeriodReadiness,
  useAttendancePeriods,
  useCloseAttendancePeriod,
  useCreateAttendancePeriod,
  useReopenAttendancePeriod,
  useStartClosingAttendancePeriod,
} from '@/core/api/hooks';

const blockingReasonLabel = (reason: string) => ({
  MISSING_ATTENDANCE: 'Còn ngày chưa có dữ liệu chấm công. Vui lòng bổ sung hoặc xác nhận trạng thái vắng trước khi chốt công.',
  UNRESOLVED_ATTENDANCE_EXCEPTIONS: 'Còn ngoại lệ chấm công chưa được xử lý.',
  INVALID_ATTENDANCE_CHRONOLOGY: 'Có bản ghi chấm công sai thứ tự thời gian vào/ra.',
  PERIOD_CLOSED: 'Kỳ công đã được chốt.',
}[reason] ?? reason);

export function HrAttendancePeriodPage() {
  const { periodId } = useParams();
  const navigate = useNavigate();
  const periods = useAttendancePeriods();
  const createMutation = useCreateAttendancePeriod();
  const startClosingMutation = useStartClosingAttendancePeriod();
  const closeMutation = useCloseAttendancePeriod();
  const reopenMutation = useReopenAttendancePeriod();
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [reopenReason, setReopenReason] = useState('');
  const [confirmAction, setConfirmAction] = useState<'start' | 'close' | 'reopen' | null>(null);
  const createInputValid = Number.isInteger(year) && year >= 2000 && year <= 2100 && Number.isInteger(month) && month >= 1 && month <= 12;

  const errorText = (error: unknown, fallback: string) => {
    if (error instanceof ApiProblem) {
      const detail = error.problem.detail ?? error.message;
      if (error.problem.code === 'EMPLOYEE_ORGANIZATION_ASSIGNMENT_REQUIRED') {
        return `${detail} Không có dữ liệu nào được lưu; hãy bổ sung phân công tổ chức rồi thử lại.`;
      }
      return detail;
    }
    return error instanceof Error ? error.message : fallback;
  };

  const period = periods.data?.items.find((item) => item.id === periodId) ?? periods.data?.items[0];
  const readiness = useAttendancePeriodReadiness(period?.id);
  const refreshing = periods.isFetching || readiness.isFetching;

  const getLatestPeriod = async () => {
    const result = await periods.refetch();
    const latest = result.data?.items.find((item) => item.id === periodId) ?? result.data?.items[0];
    if (!latest || !Number.isInteger(latest.version)) {
      throw new Error('Không lấy được phiên bản mới nhất của kỳ công. Vui lòng tải lại trang.');
    }
    return latest;
  };

  const create = async () => {
    try {
      const result = await createMutation.mutateAsync({ year, month });
      toast.success(`Đã tạo kỳ ${result.period.startDate.slice(0, 7)} và sinh ${result.scheduledDayCount} ngày cần công.`);
      navigate(`/manage/hr/attendance/periods/${result.period.id}/closing`);
    } catch (error) {
      toast.error(errorText(error, 'Không thể tạo kỳ công.'));
    }
  };

  const startClosing = async () => {
    try {
      const latest = await getLatestPeriod();
      const latestReadiness = await readiness.refetch();
      if (!latestReadiness.data?.canClose) return;
      await startClosingMutation.mutateAsync([latest.id, latest.version]);
      toast.success('Kỳ công đã chuyển sang trạng thái đang đóng.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể bắt đầu đóng kỳ.');
    }
  };

  const close = async () => {
    try {
      const latest = await getLatestPeriod();
      if (latest.status !== 'Closing') {
        toast.error(`Kỳ công hiện ở trạng thái ${latest.status}, không thể đóng.`);
        return;
      }
      await closeMutation.mutateAsync([latest.id, latest.version]);
      toast.success('Đã đóng kỳ chấm công thành công.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể đóng kỳ công.');
    }
  };

  const reopen = async () => {
    if (reopenReason.trim().length < 3) return;
    try {
      const latest = await getLatestPeriod();
      await reopenMutation.mutateAsync([latest.id, latest.version, reopenReason.trim()]);
      setReopenReason('');
      toast.success('Đã mở lại kỳ chấm công.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể mở lại kỳ công.');
    }
  };

  const refresh = async () => {
    await periods.refetch();
    if (period?.id) await readiness.refetch();
  };

  const confirmPeriodAction = async () => {
    if (!confirmAction) return;
    const action = confirmAction;
    setConfirmAction(null);
    if (action === 'start') await startClosing();
    if (action === 'close') await close();
    if (action === 'reopen') await reopen();
  };

  return (
    <main className="att-page">
      {/* Brand-New Executive Hero Banner */}
      <section className="att-hero-banner">
        <div className="att-hero-title-group">
          <div className="att-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            ATTENDANCE PERIOD CLOSING CENTER
          </div>
          <h1>Chốt &amp; Đóng Kỳ Chấm Công Tháng</h1>
          <p>
            Kiểm tra điều kiện sẵn sàng (Readiness Server), rà soát tồn đọng công và thực hiện đóng kỳ bất biến trước khi bàn giao dữ liệu cho Payroll.
          </p>
        </div>

        <div className="flex items-center gap-3 flex-wrap">
          <button
            type="button"
            className="att-btn-action secondary text-xs"
            disabled={refreshing}
            onClick={() => void refresh()}
            title="Tải lại dữ liệu kỳ công"
          >
            <RefreshCw className={`w-4 h-4 ${refreshing ? 'animate-spin' : ''}`} />
            {refreshing ? 'Đang làm mới…' : 'Làm mới dữ liệu'}
          </button>
          <button
            className="att-btn-action primary text-xs"
            onClick={() => navigate('/manage/hr/attendance/records')}
          >
            <Clock className="w-4 h-4" /> Tra cứu bản ghi
          </button>
        </div>
      </section>

      {/* Navigation Tabs */}
      <AttendanceNavTabs currentKey="period" />

      {/* KPI Stat Ribbon */}
      <section className="att-metrics-grid">
        <article className="att-metric-card" style={{ '--att-accent': '#1e3a8a', '--att-icon-bg': '#eef2ff' } as React.CSSProperties}>
          <div className="att-metric-header">
            <span>Kỳ công hiện tại</span>
            <div className="att-metric-icon"><Calendar className="w-5 h-5 text-blue-900" /></div>
          </div>
          <div className="att-metric-value">{period ? period.startDate.slice(0, 7) : '—'}</div>
          <div className="att-metric-footer">Trạng thái: <strong className="ml-1 text-slate-800">{period?.status ?? 'Chưa có kỳ'}</strong></div>
        </article>

        <article className="att-metric-card" style={{ '--att-accent': '#16a34a', '--att-icon-bg': '#f0fdf4' } as React.CSSProperties}>
          <div className="att-metric-header">
            <span>Lịch cần công</span>
            <div className="att-metric-icon"><ShieldCheck className="w-5 h-5 text-emerald-600" /></div>
          </div>
          <div className="att-metric-value">{readiness.data?.scheduledDayCount ?? '—'}</div>
          <div className="att-metric-footer">Ngày làm việc: <span className="font-bold text-emerald-700 ml-1">{readiness.data?.workDayCount ?? '—'}</span></div>
        </article>

        <article className="att-metric-card" style={{ '--att-accent': '#d97706', '--att-icon-bg': '#fffbeb' } as React.CSSProperties}>
          <div className="att-metric-header">
            <span>Ngoại lệ chờ xử lý</span>
            <div className="att-metric-icon"><AlertTriangle className="w-5 h-5 text-amber-600" /></div>
          </div>
          <div className="att-metric-value">{readiness.data?.pendingExceptionCount ?? '—'}</div>
          <div className="att-metric-footer"><span className="font-bold text-amber-700">Cần xử lý trước khi chốt</span></div>
        </article>

        <article className="att-metric-card" style={{ '--att-accent': '#0369a1', '--att-icon-bg': '#f0f9ff' } as React.CSSProperties}>
          <div className="att-metric-header">
            <span>Trạng thái sẵn sàng</span>
            <div className="att-metric-icon"><CheckCircle2 className="w-5 h-5 text-sky-600" /></div>
          </div>
          <div className="att-metric-value text-lg font-bold text-sky-900">
            {readiness.data?.canClose ? 'Đủ điều kiện' : 'Chưa đủ điều kiện'}
          </div>
          <div className="att-metric-footer">Thiếu chấm công: {readiness.data?.missingAttendanceCount ?? '—'}</div>
        </article>
      </section>

      {/* Form Card 1: Khởi Tạo Kỳ Công Mới */}
      <section className="att-card">
        <div className="att-card-header">
          <div className="att-card-title">
            <h3>Tạo kỳ công toàn công ty</h3>
            <p>Mỗi tháng có một kỳ công duy nhất; hệ thống tự động sinh lịch cần công toàn bộ nhân viên.</p>
          </div>
        </div>

        <div className="grid grid-cols-2 gap-4 max-w-md">
          <div className="emp-field">
            <label htmlFor="period-year">Năm</label>
            <input
              id="period-year"
              type="number"
              min={2000}
              max={2100}
              value={year}
              onChange={(event) => setYear(Number(event.target.value))}
            />
          </div>

          <div className="emp-field">
            <label htmlFor="period-month">Tháng</label>
            <input
              id="period-month"
              type="number"
              min={1}
              max={12}
              value={month}
              onChange={(event) => setMonth(Number(event.target.value))}
            />
          </div>
        </div>

        {!createInputValid && (
          <p className="text-xs text-rose-600 font-semibold flex items-center gap-1">
            <AlertCircle className="w-3.5 h-3.5" /> Năm phải từ 2000 đến 2100 và tháng phải từ 1 đến 12.
          </p>
        )}

        <div>
          <button
            className="att-btn-action primary text-xs"
            disabled={!createInputValid || createMutation.isPending}
            onClick={() => void create()}
          >
            <LockKeyhole className="w-3.5 h-3.5" />
            {createMutation.isPending ? 'Đang sinh lịch…' : 'Tạo kỳ công & Sinh lịch'}
          </button>
        </div>
      </section>

      {/* Form Card 2: Danh Sách Các Kỳ Công */}
      <section className="att-table-container">
        <div className="att-table-head">
          <h2>Danh sách kỳ chấm công <span className="text-slate-400 font-normal text-sm">({periods.data?.items.length ?? 0})</span></h2>
        </div>

        <table className="att-table">
          <thead>
            <tr>
              <th>Kỳ công</th>
              <th>Thời gian áp dụng</th>
              <th>Trạng thái</th>
              <th>Phiên bản</th>
              <th className="text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {periods.isError && (
              <tr>
                <td colSpan={5} className="text-center py-8 text-rose-600">
                  <div className="flex flex-col items-center gap-2">
                    <span>Không thể tải danh sách kỳ công.</span>
                    <button className="att-btn-action secondary text-xs" onClick={() => void refresh()}>
                      Thử lại
                    </button>
                  </div>
                </td>
              </tr>
            )}

            {periods.isLoading && (
              <tr>
                <td colSpan={5} className="text-center py-8 text-slate-500 font-medium">
                  Đang tải danh sách kỳ công...
                </td>
              </tr>
            )}

            {!periods.isLoading && !periods.isError && (periods.data?.items ?? []).length === 0 && (
              <tr>
                <td colSpan={5} className="text-center py-10 text-slate-500 font-medium">
                  Chưa có kỳ công nào được tạo.
                </td>
              </tr>
            )}

            {!periods.isError &&
              (periods.data?.items ?? []).map((item) => (
                <tr key={item.id}>
                  <td>
                    <span className="font-mono font-bold text-sm text-indigo-900 bg-indigo-50 border border-indigo-100 px-2.5 py-1 rounded-md">
                      {item.startDate.slice(0, 7)}
                    </span>
                  </td>
                  <td>
                    <strong className="text-slate-800 text-sm font-semibold">
                      {item.startDate} – {item.endDate}
                    </strong>
                  </td>
                  <td>
                    <StatusBadge status={item.status} />
                  </td>
                  <td>
                    <span className="font-mono font-bold text-xs text-slate-600">v{item.version}</span>
                  </td>
                  <td className="text-right">
                    <button
                      className="att-btn-action secondary text-xs h-9 px-3.5"
                      onClick={() => navigate(`/manage/hr/attendance/periods/${item.id}/closing`)}
                    >
                      Kiểm tra &amp; Đóng kỳ
                    </button>
                  </td>
                </tr>
              ))}
          </tbody>
        </table>
      </section>

      {/* Section 3: Readiness Inspection & Closing Widget */}
      {period && (
        <section className="att-dashboard-grid">
          {/* Inspection Details */}
          <article className="att-card">
            <div className="att-card-header">
              <div className="att-card-title">
                <h2>Rà soát readiness kỳ {period.startDate.slice(0, 7)}</h2>
                <p>Khoảng thời gian: {period.startDate} – {period.endDate}</p>
              </div>
              <StatusBadge status={period.status} />
            </div>

            <div className="space-y-2.5">
              <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs font-semibold">
                <span className="flex items-center gap-2 text-slate-700">
                  <ShieldCheck className="w-4 h-4 text-emerald-600" /> Số ngày cần công theo lịch
                </span>
                <strong className="text-slate-900 font-mono text-sm">{readiness.data?.scheduledDayCount ?? '—'}</strong>
              </div>

              <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs font-semibold">
                <span className="flex items-center gap-2 text-slate-700">
                  <ShieldCheck className="w-4 h-4 text-emerald-600" /> Tổng số ngày làm việc
                </span>
                <strong className="text-slate-900 font-mono text-sm">{readiness.data?.workDayCount ?? '—'}</strong>
              </div>

              <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs font-semibold">
                <span className="flex items-center gap-2 text-slate-700">
                  <AlertTriangle className="w-4 h-4 text-amber-600" /> Ngoại lệ chấm công chờ xử lý
                </span>
                <strong className="text-amber-800 font-mono text-sm">{readiness.data?.pendingExceptionCount ?? '—'}</strong>
              </div>

              <div className="flex items-center justify-between p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-xs font-semibold">
                <span className="flex items-center gap-2 text-slate-700">
                  <Clock className="w-4 h-4 text-rose-600" /> Số trường hợp thiếu chấm công
                </span>
                <strong className="text-rose-700 font-mono text-sm">{readiness.data?.missingAttendanceCount ?? '—'}</strong>
              </div>

              {(readiness.data?.blockingReasons ?? []).map((reason) => (
                <div key={reason} className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-xs font-semibold text-amber-900 flex items-start gap-2">
                  <AlertTriangle className="w-4 h-4 text-amber-600 flex-shrink-0 mt-0.5" />
                  <span>Chưa đủ điều kiện đóng: {blockingReasonLabel(reason)}</span>
                </div>
              ))}
            </div>

            <div className="pt-2">
              {period.status === 'Open' || period.status === 'Reopened' ? (
                <button
                  className="att-btn-action primary w-full justify-center"
                  disabled={!readiness.data?.canClose || startClosingMutation.isPending}
                  onClick={() => setConfirmAction('start')}
                >
                  <LockKeyhole className="w-4 h-4" />
                  {startClosingMutation.isPending ? 'Đang chuyển trạng thái…' : 'Bắt đầu đóng kỳ công'}
                </button>
              ) : period.status === 'Closing' ? (
                <button
                  className="att-btn-action primary w-full justify-center"
                  disabled={!readiness.data?.canClose || closeMutation.isPending}
                  onClick={() => setConfirmAction('close')}
                >
                  <LockKeyhole className="w-4 h-4" />
                  {closeMutation.isPending ? 'Đang đóng…' : 'Xác nhận đóng kỳ công'}
                </button>
              ) : (
                <div className="p-3.5 rounded-xl bg-slate-100 border border-slate-200 text-xs text-slate-600 font-medium text-center">
                  Kỳ công đã chính thức đóng bất biến. Module Payroll chỉ được quyền đọc dữ liệu này.
                </div>
              )}
            </div>
          </article>

          {/* Reopen Control Side Card */}
          <aside className="att-card">
            <span className="eyebrow">MỞ LẠI KỲ CÔNG</span>
            <h3 className="text-base font-extrabold text-slate-900 mb-1">Kiểm soát mở lại kỳ công</h3>
            <p className="text-xs text-slate-500 leading-relaxed">
              Thao tác mở lại kỳ công đã đóng bắt buộc phải có lý do nghiệp vụ chính đáng và sẽ được lưu vết audit log.
            </p>

            <div className="emp-field mt-2">
              <label htmlFor="reopen-reason">Lý do mở lại kỳ công (bắt buộc)</label>
              <textarea
                id="reopen-reason"
                rows={3}
                value={reopenReason}
                onChange={(event) => setReopenReason(event.target.value)}
                placeholder="Ghi rõ lý do điều chỉnh sau đóng kỳ..."
              />
            </div>

            <button
              className="att-btn-action secondary w-full justify-center"
              disabled={period.status !== 'Closed' || reopenReason.trim().length < 3 || reopenMutation.isPending}
              onClick={() => setConfirmAction('reopen')}
            >
              <RefreshCw className={`w-4 h-4 ${reopenMutation.isPending ? 'animate-spin' : ''}`} />
              {reopenMutation.isPending ? 'Đang mở lại…' : 'Mở lại kỳ công'}
            </button>
          </aside>
        </section>
      )}
      {confirmAction && (
        <div className="shift-modal-overlay" role="presentation" onClick={() => setConfirmAction(null)}>
          <div className="shift-modal-card" role="dialog" aria-modal="true" onClick={(event) => event.stopPropagation()}>
            <div className="shift-modal-header">
              <div>
                <h3>Xác nhận thao tác kỳ công</h3>
                <p>
                  {confirmAction === 'reopen'
                    ? 'Kỳ công sẽ được mở lại để xử lý bổ sung và thao tác sẽ được ghi audit log.'
                    : 'Hệ thống sẽ ghi nhận thay đổi trạng thái kỳ công và giữ nguyên lịch sử dữ liệu.'}
                </p>
              </div>
              <button type="button" className="text-slate-300 hover:text-white p-1 rounded-lg" aria-label="Đóng xác nhận" onClick={() => setConfirmAction(null)}>
                <X className="w-5 h-5" />
              </button>
            </div>
            <div className="shift-modal-footer">
              <button type="button" className="filter-pill" onClick={() => setConfirmAction(null)}>Hủy</button>
              <button type="button" className="att-btn-action primary" disabled={confirmAction === 'reopen' && reopenReason.trim().length < 3} onClick={() => void confirmPeriodAction()}>
                Xác nhận
              </button>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}
