import { useEffect, useMemo, useState } from 'react';
import { CheckCircle2, Clock3, FilePenLine, ChevronRight } from 'lucide-react';
import { Link, useSearchParams } from 'react-router-dom';
import { toast } from 'sonner';
import { useOwnAttendance, useOwnAttendanceLogProcessingRequests, useSubmitAttendanceLogProcessingRequest } from '@/core/api/hooks';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';

const dateKey = (value: Date) =>
  `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`;

export function EmployeeAttendanceLogProcessingPage() {
  const now = new Date();
  const [searchParams] = useSearchParams();
  const requestedDate = searchParams.get('date');
  const focusDate = requestedDate ? new Date(`${requestedDate}T00:00:00`) : now;
  const from = dateKey(new Date(focusDate.getFullYear(), focusDate.getMonth(), 1));
  const to = dateKey(new Date(focusDate.getFullYear(), focusDate.getMonth() + 1, 0));

  const attendance = useOwnAttendance(from, to);
  const requests = useOwnAttendanceLogProcessingRequests();
  const submit = useSubmitAttendanceLogProcessingRequest();
  const requestedRecordId = searchParams.get('recordId') ?? '';

  const records = useMemo(() => attendance.data?.items ?? [], [attendance.data?.items]);
  const [recordId, setRecordId] = useState(requestedRecordId);
  const [requestType, setRequestType] = useState('Sai thời điểm chấm công');
  const [explanation, setExplanation] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');

  const selectedRecord = useMemo(() => records.find((item) => item.id === recordId), [records, recordId]);
  const requestItems = useMemo(() => {
    const items = requests.data?.items ?? [];
    return statusFilter === 'all' ? items : items.filter((item) => item.reviewState === statusFilter);
  }, [requests.data?.items, statusFilter]);

  useEffect(() => {
    if (requestedRecordId) setRecordId(requestedRecordId);
  }, [requestedRecordId]);

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!recordId) return toast.error('Hãy chọn log chấm công cần xử lý.');
    if (explanation.trim().length < 10) return toast.error('Hãy nêu rõ nội dung xử lý (ít nhất 10 ký tự).');
    try {
      if (!selectedRecord) return toast.error('Không tìm thấy phiên bản mới nhất của lượt chấm công. Vui lòng tải lại trang.');
      await submit.mutateAsync({ recordId, version: selectedRecord.version, requestType, explanation: explanation.trim() });
      setExplanation('');
      toast.success('Đã gửi yêu cầu xử lý log đến quản lý.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể gửi yêu cầu.');
    }
  };

  return (
    <main className="w-full max-w-[1400px] mx-auto pb-10 space-y-6">
      {/* Page Header */}
      <div className="personal-page-header flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-4 border-b border-slate-200">
        <div className="min-w-0">
          <nav className="personal-breadcrumb flex items-center gap-1.5 text-xs text-slate-500 mb-1.5" aria-label="Breadcrumb">
            <Link to="/personal/dashboard" className="hover:text-slate-900 transition-colors">Trang chủ</Link>
            <ChevronRight className="w-3 h-3 text-slate-400" />
            <Link to="/personal/attendance/history" className="hover:text-slate-900 transition-colors">Lịch sử chấm công</Link>
            <ChevronRight className="w-3 h-3 text-slate-400" />
            <span className="font-semibold text-slate-700">Xử lý log</span>
          </nav>
          <span className="text-[11px] font-bold tracking-wider text-slate-900 uppercase">CHẤM CÔNG CÁ NHÂN</span>
          <h1 className="text-2xl font-extrabold text-slate-900 tracking-tight mt-0.5">Yêu cầu xử lý log chấm công</h1>
          <p className="text-xs sm:text-sm text-slate-500 mt-1">Gửi giải trình hoặc yêu cầu điều chỉnh cho một lượt chấm công cần xem xét.</p>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Form Box */}
        <form onSubmit={handleSubmit} className="lg:col-span-2 bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-5">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <span className="text-[11px] font-bold text-slate-500 uppercase">NỘI DUNG XỬ LÝ</span>
              <h2 className="text-base font-bold text-slate-900">Chọn log chấm công cần xử lý</h2>
            </div>
            <FilePenLine className="w-5 h-5 text-slate-900" />
          </div>

          <div className="space-y-1">
            <label className="block text-xs font-bold text-slate-900">Log chấm công</label>
            <select
              value={recordId}
              onChange={(event) => setRecordId(event.target.value)}
              disabled={attendance.isLoading}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
            >
              <option value="">-- Chọn lượt chấm công --</option>
              {records.map((record) => (
                <option value={record.id} key={record.id}>
                  {new Date(`${record.businessDate}T00:00:00`).toLocaleDateString('vi-VN')} · Vào{' '}
                  {record.checkInAt ? new Date(record.checkInAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : '—'} · Ra{' '}
                  {record.checkOutAt ? new Date(record.checkOutAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' }) : '—'}
                </option>
              ))}
            </select>
          </div>

          {selectedRecord && (
            <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 text-xs">
              <div>
                <span className="text-slate-500 block">Ngày làm việc:</span>
                <strong className="text-slate-900">{new Date(`${selectedRecord.businessDate}T00:00:00`).toLocaleDateString('vi-VN')}</strong>
              </div>
              <div>
                <span className="text-slate-500 block">Trạng thái hiện tại:</span>
                <StatusBadge status={selectedRecord.state} />
              </div>
            </div>
          )}

          <div className="space-y-1">
            <label className="block text-xs font-bold text-slate-900">Loại yêu cầu</label>
            <select
              value={requestType}
              onChange={(event) => setRequestType(event.target.value)}
              className="w-full px-3 py-2 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
            >
              <option>Sai thời điểm chấm công</option>
              <option>Thiếu lượt vào hoặc ra</option>
              <option>Trùng hoặc sai nguồn chấm công</option>
              <option>Khác</option>
            </select>
          </div>

          <div className="space-y-1">
            <label className="block text-xs font-bold text-slate-900">Nội dung giải trình (Tối thiểu 10 ký tự)</label>
            <textarea
              rows={4}
              value={explanation}
              onChange={(event) => setExplanation(event.target.value)}
              placeholder="Mô tả log đang không chính xác, thời điểm đúng và lý do..."
              className="w-full p-3 rounded-xl border border-slate-300 text-xs font-medium focus:ring-2 focus:ring-slate-900 outline-none"
            />
          </div>

          <div className="pt-2 flex justify-end gap-3">
            <Link to="/personal/attendance/history" className="px-5 py-2.5 rounded-xl bg-white border border-slate-300 text-xs font-bold text-slate-700">
              Hủy
            </Link>
            <button
              type="submit"
              disabled={submit.isPending}
              className="px-6 py-2.5 rounded-xl bg-slate-900 text-white font-bold text-xs hover:bg-slate-800 disabled:opacity-50 transition-all shadow"
            >
              {submit.isPending ? 'Đang gửi...' : 'Gửi yêu cầu'}
            </button>
          </div>
        </form>

        {/* Status Queue Sidebar */}
        <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-4">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <span className="text-[11px] font-bold text-slate-500 uppercase">HÀNG ĐỢI XỬ LÝ</span>
              <h3 className="text-sm font-bold text-slate-900">Trạng thái yêu cầu đã gửi</h3>
            </div>
            <Clock3 className="w-4 h-4 text-slate-900" />
          </div>

          <select
            value={statusFilter}
            onChange={(event) => setStatusFilter(event.target.value)}
            className="w-full px-3 py-2 rounded-xl border border-slate-300 bg-white text-xs font-bold text-slate-700"
            aria-label="Lọc yêu cầu xử lý log theo trạng thái"
          >
            <option value="all">Tất cả trạng thái</option>
            <option value="Explained">Chờ xử lý</option>
            <option value="ManagerConfirmed">Quản lý đã xác nhận</option>
            <option value="Resolved">Đã xử lý</option>
            <option value="Open">Mới tạo</option>
          </select>

          {requestItems.length === 0 ? (
            <p className="text-xs text-slate-500 py-4 text-center">Chưa có yêu cầu xử lý log nào.</p>
          ) : (
            <div className="space-y-3 divide-y divide-slate-100">
              {requestItems.map((request) => (
                <div key={request.id} className="pt-3 first:pt-0 space-y-1">
                  <strong className="block text-xs text-slate-900">{request.exceptionType.replace('LogProcessing:', '')}</strong>
                  <p className="text-[11px] text-slate-500">{request.explanation}</p>
                  <StatusBadge status={request.reviewState === 'Explained' ? 'Pending' : request.reviewState} />
                </div>
              ))}
            </div>
          )}

          <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs text-slate-600 flex items-start gap-2 pt-3">
            <CheckCircle2 className="w-4 h-4 text-slate-900 shrink-0 mt-0.5" />
            <span>Chỉ người có thẩm quyền mới được phê duyệt điều chỉnh log sau khi xác nhận.</span>
          </div>
        </div>
      </div>
    </main>
  );
}
