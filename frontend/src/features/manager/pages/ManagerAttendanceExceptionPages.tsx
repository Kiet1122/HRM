import { useMemo, useState } from 'react';
import { Check, Clock3, RotateCcw, ShieldCheck } from 'lucide-react';
import { toast } from 'sonner';
import { useAttendanceExceptionDecision, useAttendanceExceptions, useScopedAttendance, useScopedEmployees } from '@/core/api/hooks';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { ManagerHeading } from '../components/ManagerHeading';

const monthRange = () => {
  const now = new Date();
  const from = new Date(now.getFullYear(), now.getMonth(), 1);
  const to = new Date(now.getFullYear(), now.getMonth() + 1, 0);
  const key = (date: Date) =>
    `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  return { from: key(from), to: key(to) };
};

export function ManagerAttendanceExceptionsPage() {
  const range = useMemo(monthRange, []);
  const [commentById, setCommentById] = useState<Record<string, string>>({});
  const exceptions = useAttendanceExceptions();
  const attendance = useScopedAttendance(range.from, range.to);
  const employees = useScopedEmployees();
  const decision = useAttendanceExceptionDecision();

  const employeeNames = new Map((employees.data?.items ?? []).map((item) => [item.id, item.displayName]));
  const recordById = new Map((attendance.data?.items ?? []).map((item) => [item.id, item]));
  const items = (exceptions.data?.items ?? []).filter((item) => item.reviewState === 'Explained');

  const decide = async (id: string, version: number, action: 'Confirm' | 'Return') => {
    try {
      await decision.mutateAsync([id, version, action, commentById[id]?.trim() || undefined]);
      toast.success(action === 'Confirm' ? 'Đã xác nhận ngoại lệ chấm công.' : 'Đã trả lại yêu cầu để bổ sung.');
      setCommentById((current) => ({ ...current, [id]: '' }));
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể xử lý ngoại lệ chấm công.');
    }
  };

  return (
    <main className="page manager-page">
      <ManagerHeading
        title="Xử lý ngoại lệ chấm công"
        description="Xem xét các log chấm công được nhân viên giải trình và xác nhận trong phạm vi quản lý."
        action={
          <button
            type="button"
            className="btn secondary"
            onClick={() => void exceptions.refetch()}
            disabled={exceptions.isFetching}
          >
            {exceptions.isFetching ? 'Đang cập nhật…' : 'Làm mới'}
          </button>
        }
      />

      <section className="manager-kpi-grid">
        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap warning">
            <Clock3 className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Tổng ngoại lệ</span>
            <strong className="kpi-value warning">{items.length} log</strong>
            <small className="kpi-subtext">Dữ liệu từ HRM API</small>
          </div>
        </article>

        <article className="manager-kpi-card">
          <div className="kpi-icon-wrap primary">
            <ShieldCheck className="w-5 h-5" />
          </div>
          <div className="kpi-info">
            <span className="kpi-label">Chờ xác nhận</span>
            <strong className="kpi-value primary">{items.filter((item) => item.reviewState === 'Explained').length} log</strong>
            <small className="kpi-subtext">Cần quản lý phản hồi</small>
          </div>
        </article>
      </section>

      <section className="card manager-list-card">
        {exceptions.isError ? (
          <div className="empty-state-box">
            <h2>Không thể tải ngoại lệ chấm công</h2>
            <p>{exceptions.error instanceof Error ? exceptions.error.message : 'Vui lòng thử lại.'}</p>
            <button type="button" className="btn secondary mt-4" onClick={() => void exceptions.refetch()}>
              Thử lại
            </button>
          </div>
        ) : exceptions.isLoading ? (
          <div className="empty-state-box">
            <h2>Đang tải ngoại lệ chấm công</h2>
            <p>Hệ thống đang lấy dữ liệu từ HRM API.</p>
          </div>
        ) : items.length === 0 ? (
          <div className="empty-state-box">
            <h2>Không có ngoại lệ cần xử lý</h2>
            <p>Các log chấm công trong phạm vi quản lý hiện chưa có yêu cầu giải trình.</p>
          </div>
        ) : (
          <div className="approvals-grid">
            {items.map((item) => {
              const record = recordById.get(item.recordId);
              const employeeName = record ? (employeeNames.get(record.employeeId) ?? record.employeeId) : 'Không xác định';
              const canDecide = item.reviewState === 'Explained';
              return (
                <article key={item.id} className="card manager-approval-card">
                  <div className="approval-card-main">
                    <div className="approval-icon-box">
                      <Clock3 className="w-5 h-5 text-primary" />
                    </div>
                    <div className="approval-meta">
                      <div className="meta-top-row">
                        <strong className="requester-name">{employeeName}</strong>
                        <span className="request-id-tag">{item.exceptionType.replace('LogProcessing:', '')}</span>
                      </div>
                      <p className="request-dates-text">
                        {record?.businessDate ?? 'Không rõ ngày'} · {item.explanation || 'Chưa có giải trình'}
                      </p>
                    </div>
                  </div>

                  <div className="approval-card-action">
                    <StatusBadge status={item.reviewState} />
                  </div>

                  <label className="field">
                    <span>Ghi chú phản hồi (bắt buộc khi trả lại)</span>
                    <textarea
                      rows={3}
                      value={commentById[item.id] ?? ''}
                      onChange={(event) => setCommentById((current) => ({ ...current, [item.id]: event.target.value }))}
                      placeholder="Nhập ghi chú cho nhân viên hoặc HR..."
                    />
                  </label>

                  <div className="approval-actions-bar">
                    <button
                      type="button"
                      className="btn secondary"
                      disabled={!canDecide || decision.isPending || !commentById[item.id]?.trim()}
                      onClick={() => decide(item.id, item.version, 'Return')}
                    >
                      <RotateCcw className="w-4 h-4" />
                      <span>Trả lại</span>
                    </button>
                    <button
                      type="button"
                      className="btn primary"
                      disabled={!canDecide || decision.isPending}
                      onClick={() => decide(item.id, item.version, 'Confirm')}
                    >
                      <Check className="w-4 h-4" />
                      <span>Xác nhận</span>
                    </button>
                  </div>
                </article>
              );
            })}
          </div>
        )}
      </section>
    </main>
  );
}
