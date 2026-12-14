import { useState } from 'react';
import { AlertTriangle, CheckCircle2, LockKeyhole, RefreshCw, ShieldCheck, X } from 'lucide-react';
import { toast } from 'sonner';
import { useAttendancePeriodReadiness, useAttendancePeriods, useCloseAttendancePeriod, useReopenAttendancePeriod, useStartClosingAttendancePeriod } from '@/core/api/hooks';

const monthLabel = (month: string) => {
  const [year, value] = month.split('-');
  return `Tháng ${value}/${year}`;
};

const blockingReasonLabel = (reason: string) => ({
  MISSING_ATTENDANCE: 'Còn ngày chưa có dữ liệu chấm công. Vui lòng bổ sung hoặc xác nhận trạng thái vắng trước khi chốt công.',
  UNRESOLVED_ATTENDANCE_EXCEPTIONS: 'Còn ngoại lệ chấm công chưa được xử lý.',
  INVALID_ATTENDANCE_CHRONOLOGY: 'Có bản ghi chấm công sai thứ tự thời gian vào/ra.',
  PERIOD_CLOSED: 'Kỳ công đã được chốt.',
}[reason] ?? reason);

export function HrAttendanceClosingPanel({ selectedMonth, autoMessage }: { selectedMonth: string; autoMessage?: string | null }) {
  const periods = useAttendancePeriods();
  const startClosing = useStartClosingAttendancePeriod();
  const closePeriod = useCloseAttendancePeriod();
  const reopenPeriod = useReopenAttendancePeriod();
  const [reopenReason, setReopenReason] = useState('');
  const [confirmAction, setConfirmAction] = useState<'start' | 'close' | 'reopen' | null>(null);
  const period = periods.data?.items.find((item) => item.startDate.startsWith(selectedMonth));
  const readiness = useAttendancePeriodReadiness(period?.id);
  const busy = periods.isFetching || readiness.isFetching || startClosing.isPending || closePeriod.isPending || reopenPeriod.isPending;

  const refresh = async () => {
    await periods.refetch();
    if (period?.id) await readiness.refetch();
  };

  const latest = async () => {
    const result = await periods.refetch();
    const current = result.data?.items.find((item) => item.startDate.startsWith(selectedMonth));
    if (!current) throw new Error(`Chưa có dữ liệu kỳ công ${monthLabel(selectedMonth)}.`);
    return current;
  };

  const execute = async () => {
    if (!confirmAction) return;
    const action = confirmAction;
    setConfirmAction(null);
    try {
      const current = await latest();
      if (action === 'start') {
        const check = await readiness.refetch();
        if (!check.data?.canClose) {
          toast.error('Kỳ công chưa đủ điều kiện chốt.');
          return;
        }
        await startClosing.mutateAsync([current.id, current.version]);
        toast.success('Kỳ công đã chuyển sang trạng thái đang chốt.');
      } else if (action === 'close') {
        if (current.status !== 'Closing') throw new Error('Kỳ công chưa ở trạng thái đang chốt.');
        await closePeriod.mutateAsync([current.id, current.version]);
        toast.success('Đã chốt công thành công.');
      } else {
        if (reopenReason.trim().length < 3) return;
        await reopenPeriod.mutateAsync([current.id, current.version, reopenReason.trim()]);
        setReopenReason('');
        toast.success('Đã mở lại kỳ công để xử lý bổ sung.');
      }
      await refresh();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể cập nhật trạng thái chốt công.');
    }
  };

  return (
    <section className="att-card attendance-closing-panel" aria-label="Chốt công tháng">
      <div className="att-card-header">
        <div className="att-card-title">
          <h2>Chốt công {monthLabel(selectedMonth)}</h2>
          <p>Hệ thống tự sinh một kỳ công duy nhất mỗi tháng. HR chỉ rà soát readiness và thực hiện chốt.</p>
        </div>
        <button className="att-btn-action secondary text-xs" type="button" disabled={busy} onClick={() => void refresh()}>
          <RefreshCw className={`w-4 h-4 ${busy ? 'animate-spin' : ''}`} /> Làm mới
        </button>
      </div>

      {autoMessage && <div className="p-3 rounded-xl bg-amber-50 border border-amber-200 text-sm text-amber-900"><AlertTriangle className="inline w-4 h-4 mr-1" />{autoMessage}</div>}

      {!period && !autoMessage && <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 text-sm text-slate-600">Kỳ công tháng này chưa sẵn sàng. Hệ thống sẽ tự sinh sau khi lịch doanh nghiệp, ca và chính sách đã được cấu hình.</div>}

      {period && <>
        <div className="grid grid-cols-2 md:grid-cols-4 gap-3 mb-4">
          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200"><small>Trạng thái</small><strong className="block mt-1 text-slate-900">{period.status}</strong></div>
          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200"><small>Ngày cần công</small><strong className="block mt-1 text-slate-900">{readiness.data?.scheduledDayCount ?? '—'}</strong></div>
          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200"><small>Ngoại lệ chờ xử lý</small><strong className="block mt-1 text-amber-700">{readiness.data?.pendingExceptionCount ?? '—'}</strong></div>
          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200"><small>Sẵn sàng chốt</small><strong className="block mt-1 text-slate-900">{readiness.data?.canClose ? 'Đủ điều kiện' : 'Chưa đủ điều kiện'}</strong></div>
        </div>

        {(readiness.data?.blockingReasons ?? []).map((reason) => <div key={reason} className="mb-2 p-3 rounded-xl bg-amber-50 border border-amber-200 text-sm text-amber-900"><AlertTriangle className="inline w-4 h-4 mr-1" />{blockingReasonLabel(reason)}</div>)}

        <div className="flex flex-wrap gap-2">
          {(period.status === 'Open' || period.status === 'Reopened') && <button className="att-btn-action primary" disabled={!readiness.data?.canClose || busy} onClick={() => setConfirmAction('start')}><LockKeyhole className="w-4 h-4" /> Bắt đầu chốt công</button>}
          {period.status === 'Closing' && <button className="att-btn-action primary" disabled={!readiness.data?.canClose || busy} onClick={() => setConfirmAction('close')}><CheckCircle2 className="w-4 h-4" /> Xác nhận chốt công</button>}
          {period.status === 'Closed' && <span className="inline-flex items-center gap-2 px-3 py-2 rounded-xl bg-emerald-50 border border-emerald-200 text-sm font-bold text-emerald-800"><ShieldCheck className="w-4 h-4" /> Đã chốt, Payroll chỉ được đọc</span>}
        </div>

        <div className="mt-4 pt-4 border-t border-slate-200 flex flex-col md:flex-row md:items-end gap-3">
          <label className="emp-field flex-1"><span>Lý do mở lại công (bắt buộc)</span><textarea rows={2} value={reopenReason} onChange={(event) => setReopenReason(event.target.value)} placeholder="Ghi rõ lý do nghiệp vụ…" /></label>
          <button className="att-btn-action secondary" disabled={period.status !== 'Closed' || reopenReason.trim().length < 3 || busy} onClick={() => setConfirmAction('reopen')}><RefreshCw className="w-4 h-4" /> Mở lại công</button>
        </div>
      </>}

      {confirmAction && <div className="shift-modal-overlay" role="presentation" onClick={() => setConfirmAction(null)}><div className="shift-modal-card" role="dialog" aria-modal="true" onClick={(event) => event.stopPropagation()}><div className="shift-modal-header"><div><h3>Xác nhận chốt công</h3><p>{confirmAction === 'reopen' ? 'Kỳ công sẽ được mở lại để xử lý bổ sung và ghi audit log.' : 'Hệ thống sẽ khóa trạng thái theo quy trình và giữ nguyên lịch sử dữ liệu.'}</p></div><button type="button" aria-label="Đóng xác nhận" onClick={() => setConfirmAction(null)}><X className="w-5 h-5" /></button></div><div className="shift-modal-footer"><button type="button" className="filter-pill" onClick={() => setConfirmAction(null)}>Hủy</button><button type="button" className="att-btn-action primary" onClick={() => void execute()}>Xác nhận</button></div></div></div>}
    </section>
  );
}
