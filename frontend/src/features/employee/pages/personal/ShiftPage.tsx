import { useCallback, useEffect, useMemo, useState } from 'react';
import { CalendarDays, ChevronLeft, ChevronRight, Clock3, RefreshCw } from 'lucide-react';
import { hrmApi, type CalendarShift } from '@/core/api/hrm-api';
import { useOwnAttendance, useOwnEmployee } from '@/core/api/hooks';
import type { AttendanceRecord } from '@/core/api/contracts';

type DaySchedule = {
  date: Date;
  schedule: Awaited<ReturnType<typeof hrmApi.resolveEmployeeShiftSchedule>> | null;
  error: string | null;
};

const weekdayNames = ['Chủ nhật', 'Thứ hai', 'Thứ ba', 'Thứ tư', 'Thứ năm', 'Thứ sáu', 'Thứ bảy'];
const asDate = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

function mondayOf(date: Date) {
  const result = new Date(date.getFullYear(), date.getMonth(), date.getDate());
  result.setDate(result.getDate() - ((result.getDay() + 6) % 7));
  return result;
}

export function EmployeeMyShiftPage() {
  const employee = useOwnEmployee();
  const [weekStart, setWeekStart] = useState(() => mondayOf(new Date()));
  const [days, setDays] = useState<DaySchedule[]>([]);
  const [shifts, setShifts] = useState<CalendarShift[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [reloadKey, setReloadKey] = useState(0);
  const weekDates = useMemo(() => Array.from({ length: 7 }, (_, index) => {
    const date = new Date(weekStart);
    date.setDate(date.getDate() + index);
    return date;
  }), [weekStart]);
  const attendance = useOwnAttendance(asDate(weekDates[0]), asDate(weekDates[6]));
  const attendanceByDate = useMemo(() => new Map((attendance.data?.items ?? []).map((record) => [record.businessDate.slice(0, 10), record])), [attendance.data?.items]);

  const loadSchedule = useCallback(async () => {
    if (!employee.data?.id) return;
    setLoading(true);
    setError('');
    try {
      const [shiftResult, resolvedDays] = await Promise.all([
        hrmApi.calendarShifts(),
        Promise.all(weekDates.map(async (date): Promise<DaySchedule> => {
          try {
            return { date, schedule: await hrmApi.resolveEmployeeShiftSchedule(employee.data!.id, asDate(date)), error: null };
          } catch (reason) {
            return { date, schedule: null, error: reason instanceof Error ? reason.message : 'Không tải được lịch ngày này.' };
          }
        })),
      ]);
      setShifts(shiftResult.items);
      setDays(resolvedDays);
      if (resolvedDays.every((day) => !day.schedule)) {
        setError(resolvedDays.find((day) => day.error)?.error ?? 'Chưa có lịch ca áp dụng cho tuần này.');
      }
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Không tải được lịch ca/kíp.');
      setDays([]);
    } finally {
      setLoading(false);
    }
  }, [employee.data?.id, weekDates]);

  useEffect(() => { void loadSchedule(); }, [loadSchedule, reloadKey]);

  const shiftVersionById = useMemo(() => {
    const versions = new Map<string, { shiftName: string; start: string; end: string; endDayOffset: number }>();
    for (const shift of shifts) for (const version of shift.versions) {
      versions.set(version.id, { shiftName: shift.name, start: version.startLocalTime, end: version.endLocalTime, endDayOffset: version.endDayOffset });
    }
    return versions;
  }, [shifts]);

  const weekLabel = `${weekStart.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' })} – ${weekDates[6]?.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' })}`;
  if (employee.isLoading) return <main className="mx-auto max-w-4xl p-5" aria-live="polite">Đang tải lịch cá nhân…</main>;
  if (employee.isError || !employee.data) return (
    <main className="mx-auto max-w-2xl p-5">
      <section className="rounded-2xl border border-rose-200 bg-white p-6 text-center">
        <h1 className="font-bold text-slate-900">Chưa tải được lịch cá nhân</h1>
        <p className="mt-2 text-sm text-slate-600">{employee.error instanceof Error ? employee.error.message : 'Kiểm tra kết nối rồi thử lại.'}</p>
        <button className="btn-primary-action mt-4" onClick={() => void employee.refetch()}>Thử lại</button>
      </section>
    </main>
  );

  return (
    <main className="mx-auto w-full max-w-4xl space-y-5 px-4 pb-10 sm:px-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <span className="text-xs font-bold tracking-wide text-blue-700">KHÔNG GIAN CÁ NHÂN</span>
          <h1 className="mt-1 text-2xl font-extrabold text-slate-950">Ca/kíp của tôi</h1>
          <p className="mt-1 text-sm text-slate-600">Lịch được áp dụng cho {employee.data.displayName} · {employee.data.organizationName ?? 'Đơn vị hiện tại'}.</p>
        </div>
        <button type="button" className="btn-secondary-action self-start" onClick={() => { setReloadKey((value) => value + 1); void attendance.refetch(); }} disabled={loading || attendance.isFetching}>
          <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} /> Làm mới
        </button>
      </header>

      <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        <div className="flex items-center justify-between gap-3 border-b border-slate-200 p-4">
          <button type="button" aria-label="Tuần trước" className="rounded-xl border border-slate-200 p-2 hover:bg-slate-50" onClick={() => setWeekStart((date) => { const next = new Date(date); next.setDate(next.getDate() - 7); return next; })}>
            <ChevronLeft className="h-5 w-5" />
          </button>
          <div className="text-center">
            <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Lịch trong tuần</p>
            <p className="mt-1 font-bold text-slate-900">{weekLabel}</p>
          </div>
          <button type="button" aria-label="Tuần sau" className="rounded-xl border border-slate-200 p-2 hover:bg-slate-50" onClick={() => setWeekStart((date) => { const next = new Date(date); next.setDate(next.getDate() + 7); return next; })}>
            <ChevronRight className="h-5 w-5" />
          </button>
        </div>

        {error && <div role="alert" className="m-4 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">{error}</div>}
        {loading && <div className="p-8 text-center text-sm text-slate-500" aria-live="polite">Đang tải lịch áp dụng…</div>}
        {!loading && days.length > 0 && <div className="divide-y divide-slate-100">
          {days.map(({ date, schedule, error: dayError }) => {
            const configuredDay = schedule?.days.find((item) => item.dayOfWeek === date.getDay());
            const shift = configuredDay?.shiftVersionId ? shiftVersionById.get(configuredDay.shiftVersionId) : null;
            const attendanceRecord: AttendanceRecord | undefined = attendanceByDate.get(asDate(date));
            const isToday = asDate(date) === asDate(new Date());
            return (
              <article key={asDate(date)} className={`flex items-center justify-between gap-4 px-4 py-4 ${isToday ? 'bg-blue-50/70' : ''}`}>
                <div className="flex min-w-0 items-center gap-3">
                  <div className="flex h-11 w-11 shrink-0 flex-col items-center justify-center rounded-xl bg-slate-100 text-slate-700">
                    <span className="text-[10px] font-semibold">{weekdayNames[date.getDay()]}</span>
                    <span className="text-sm font-extrabold">{date.getDate()}</span>
                  </div>
                  <div className="min-w-0">
                    <p className="font-bold text-slate-900">{weekdayNames[date.getDay()]}{isToday ? ' · Hôm nay' : ''}</p>
                    <p className="text-xs text-slate-500">{date.toLocaleDateString('vi-VN', { day: '2-digit', month: 'long', year: 'numeric' })}</p>
                  </div>
                </div>
                {!schedule || !configuredDay ? (
                  <span className="shrink-0 text-right text-sm text-slate-500">{dayError ? 'Chưa có lịch áp dụng' : 'Chưa được phân lịch'}</span>
                ) : configuredDay.dayType === 'DayOff' ? (
                  <span className="shrink-0 rounded-full bg-slate-100 px-3 py-1.5 text-xs font-semibold text-slate-600">Nghỉ theo lịch</span>
                ) : shift ? (
                  <div className="min-w-0 text-right">
                    <p className="font-bold text-blue-800">{shift.shiftName}</p>
                    <p className="mt-1 inline-flex items-center gap-1 text-xs text-slate-600"><Clock3 className="h-3.5 w-3.5" />{shift.start.slice(0, 5)} – {shift.end.slice(0, 5)}{shift.endDayOffset > 0 ? ' (+1 ngày)' : ''}</p>
                    <div className="mt-2">
                      {!attendanceRecord?.checkInAt ? (
                        <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-bold ${date < new Date(new Date().getFullYear(), new Date().getMonth(), new Date().getDate()) ? 'bg-amber-50 text-amber-800' : 'bg-slate-100 text-slate-600'}`}>
                          {date > new Date(new Date().getFullYear(), new Date().getMonth(), new Date().getDate()) ? 'Chưa đến ngày làm' : 'Chưa check-in'}
                        </span>
                      ) : (
                        <>
                          <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-bold ${attendanceRecord.lateMinutes > 0 ? 'bg-amber-50 text-amber-800' : 'bg-emerald-50 text-emerald-800'}`}>
                            {attendanceRecord.lateMinutes > 0 ? `Đã check-in trễ ${attendanceRecord.lateMinutes} phút` : 'Đã check-in đúng giờ'}
                          </span>
                          <p className="mt-1 text-xs font-medium text-slate-700">
                            Vào {new Date(attendanceRecord.checkInAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}
                            {attendanceRecord.checkOutAt ? ` · Ra ${new Date(attendanceRecord.checkOutAt).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' })}` : ' · Chưa check-out'}
                          </p>
                        </>
                      )}
                    </div>
                  </div>
                ) : (
                  <span className="inline-flex shrink-0 items-center gap-1 text-sm text-slate-500"><CalendarDays className="h-4 w-4" /> Ca chưa được cấu hình</span>
                )}
              </article>
            );
          })}
        </div>}
      </section>
      {attendance.isError && <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">Không tải được giờ chấm công thực tế. Lịch ca vẫn hiển thị, hãy thử làm mới hoặc kiểm tra quyền truy cập.</p>}
      <p className="text-xs leading-5 text-slate-500">Đây là lịch tham khảo theo ngày hiệu lực của đơn vị. Nếu lịch của bạn chưa đúng, vui lòng liên hệ HR; màn hình này không cho phép tự thay đổi ca.</p>
    </main>
  );
}
