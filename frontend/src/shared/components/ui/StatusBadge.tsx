export function StatusBadge({ status }: { status: string }) {
  const statusLabels: Record<string, string> = {
    CheckedIn: 'Đang trong ca',
    CheckedOut: 'Đã ra ca',
    NotCheckedIn: 'Chưa vào ca',
    Adjusted: 'Đã điều chỉnh',
    MissingAttendance: 'Thiếu công',
    Submitted: 'Chờ duyệt',
    Approved: 'Đã duyệt',
    ManagerApproved: 'Quản lý đã duyệt',
    Rejected: 'Từ chối',
    Pending: 'Chờ xử lý',
    Published: 'Đã phát hành',
    Final: 'Đã chốt',
    Open: 'Đang mở',
    EmployeeSubmitted: 'Chờ quản lý xác nhận',
    Explained: 'Đã giải trình',
    ManagerConfirmed: 'Quản lý đã xác nhận',
    Returned: 'Trả lại bổ sung',
    HRRejected: 'HR từ chối',
    Expired: 'Đã hết hạn',
    HRResolved: 'HR đã xử lý',
    Resolved: 'Đã xử lý',
    Cancelled: 'Đã hủy',
  };
  const normalizedStatus = status.trim();
  const displayStatus = statusLabels[normalizedStatus] ?? normalizedStatus;
  const s = `${normalizedStatus} ${displayStatus}`.toLowerCase();

  let toneClass = 'bg-slate-100 text-slate-700 border-slate-200';
  let dotClass = 'text-slate-400';

  if (s.includes('làm việc') || s.includes('hoàn') || s.includes('đã duyệt') || s.includes('sẵn sàng') || s.includes('checkedin') || s.includes('approved') || s.includes('đang ở trong ca')) {
    toneClass = 'bg-emerald-50 text-emerald-700 border-emerald-200';
    dotClass = 'text-emerald-500';
  } else if (s.includes('chờ') || s.includes('submitted') || s.includes('pending') || s.includes('đang cập nhật')) {
    toneClass = 'bg-amber-50 text-amber-700 border-amber-200';
    dotClass = 'text-amber-500';
  } else if (s.includes('từ chối') || s.includes('lỗi') || s.includes('thiếu công') || s.includes('missingattendance') || s.includes('rejected') || s.includes('cancelled') || s.includes('vi phạm')) {
    toneClass = 'bg-rose-50 text-rose-700 border-rose-200';
    dotClass = 'text-rose-500';
  } else if (s.includes('bổ sung') || s.includes('yêu cầu') || s.includes('explained') || s.includes('information')) {
    toneClass = 'bg-sky-50 text-sky-700 border-sky-200';
    dotClass = 'text-sky-500';
  }

  return (
    <span className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold border ${toneClass}`}>
      <span className={`text-[8px] ${dotClass}`} aria-hidden="true">●</span>
      {displayStatus}
    </span>
  );
}
