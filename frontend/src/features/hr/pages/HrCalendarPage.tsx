import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  CalendarDays,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  FilePlus2,
  History,
  Plus,
  RefreshCw,
  Send,
  Trash2,
  Sparkles,
  Building2,
  Clock,
  Layers,
  X,
  Info,
} from 'lucide-react';
import { toast } from 'sonner';
import { ApiProblem } from '@/core/api/http-client';
import { hrmApi } from '@/core/api/hrm-api';
import type {
  CalendarDayInput,
  CalendarShift,
  CalendarShiftSchedule,
  CalendarVersionDetail,
  CalendarVersionSummary,
} from '@/core/api/hrm-api';
import type { OrganizationNode } from '@/core/api/contracts';
import { EmptyState, ErrorState, LoadingState } from '@/shared/components/feedback/FeedbackStates';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';

const currentYear = new Date().getFullYear();
const currentMonth = new Date().getMonth() + 1;
const vietnameseDayType: Record<CalendarDayInput['dayType'], string> = {
  WorkingDay: 'Ngày làm việc',
  WeeklyRestDay: 'Nghỉ hằng tuần',
  PublicHoliday: 'Lễ/Tết',
  CompanyHoliday: 'Nghỉ theo công ty',
  MakeupWorkingDay: 'Ngày làm bù',
};
const monthNames = [
  'Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6',
  'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12',
];
const weekdayNames = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];

const asMessage = (error: unknown) =>
  error instanceof ApiProblem
    ? error.problem.detail ?? error.message
    : error instanceof Error
    ? error.message
    : 'Không thể hoàn tất thao tác.';

function dateKey(year: number, month: number, day: number) {
  return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
}
function isoWeekday(year: number, month: number, day: number) {
  const weekday = new Date(Date.UTC(year, month - 1, day)).getUTCDay();
  return weekday === 0 ? 7 : weekday;
}
function monthDays(year: number, month: number) {
  return new Date(Date.UTC(year, month, 0)).getUTCDate();
}
function formatDate(value: string) {
  const [year, month, day] = value.split('-').map(Number);
  return `${String(day).padStart(2, '0')}/${String(month).padStart(2, '0')}/${year}`;
}
function formatTime(value: string) {
  return value.slice(0, 5);
}

function defaultDayType(
  version: CalendarVersionDetail,
  year: number,
  month: number,
  day: number
): CalendarDayInput['dayType'] {
  const date = dateKey(year, month, day);
  const override = version.days.find((item) => item.date === date);
  if (override) return override.dayType;
  try {
    const week = JSON.parse(version.defaultWorkingWeekJson) as Record<string, boolean>;
    const key = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'][
      isoWeekday(year, month, day) - 1
    ];
    return week[key] === false ? 'WeeklyRestDay' : 'WorkingDay';
  } catch {
    return isoWeekday(year, month, day) >= 6 ? 'WeeklyRestDay' : 'WorkingDay';
  }
}

function dayToneClass(type: CalendarDayInput['dayType']) {
  if (type === 'PublicHoliday') return 'public-holiday';
  if (type === 'CompanyHoliday') return 'company-holiday';
  if (type === 'MakeupWorkingDay') return 'makeup-day';
  if (type === 'WeeklyRestDay') return 'rest-day';
  return 'working-day';
}

function shiftForDay(
  schedule: CalendarShiftSchedule,
  shifts: CalendarShift[],
  year: number,
  month: number,
  day: number
) {
  const date = dateKey(year, month, day);
  if (
    schedule.status !== 'Active' ||
    schedule.effectiveFrom > date ||
    (schedule.effectiveTo && schedule.effectiveTo < date)
  )
    return null;
  const scheduleDay = schedule.days.find((item) => item.dayOfWeek === isoWeekday(year, month, day));
  if (!scheduleDay || scheduleDay.dayType === 'DayOff' || !scheduleDay.shiftVersionId)
    return { label: 'Nghỉ ca', isOff: true };
  const version = shifts
    .flatMap((item) => item.versions)
    .find((item) => item.id === scheduleDay.shiftVersionId);
  const shift = shifts.find((item) =>
    item.versions.some((versionItem) => versionItem.id === scheduleDay.shiftVersionId)
  );
  if (!version || !shift) return { label: 'Chưa xác định ca', isOff: false };
  const overnight = version.endDayOffset > 0 ? ' · qua đêm' : '';
  return {
    label: `${shift.name} (${formatTime(version.startLocalTime)}–${formatTime(
      version.endLocalTime
    )}${overnight})`,
    isOff: false,
  };
}

export function HrCalendarPage() {
  const [year, setYear] = useState(currentYear);
  const [month, setMonth] = useState(currentMonth);
  const [items, setItems] = useState<CalendarVersionSummary[]>([]);
  const [selected, setSelected] = useState<CalendarVersionDetail | null>(null);
  const [shifts, setShifts] = useState<CalendarShift[]>([]);
  const [schedules, setSchedules] = useState<CalendarShiftSchedule[]>([]);
  const [nodes, setNodes] = useState<OrganizationNode[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [loadingShiftData, setLoadingShiftData] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [shiftError, setShiftError] = useState<string | null>(null);
  const [actionBusy, setActionBusy] = useState(false);
  const [createOpen, setCreateOpen] = useState(false);
  const [newName, setNewName] = useState(`Lịch doanh nghiệp ${currentYear}`);
  const [reason, setReason] = useState('Thiết lập lịch doanh nghiệp theo năm.');
  const [day, setDay] = useState<CalendarDayInput & { date: string }>({
    date: dateKey(currentYear, 1, 1),
    dayType: 'PublicHoliday',
    name: '',
    description: '',
    isPaidDayOff: true,
    makeupForDate: null,
  });
  const [history, setHistory] = useState<Array<Record<string, unknown>>>([]);
  const [historyOpen, setHistoryOpen] = useState(false);

  const loadDetail = useCallback(async (id: string) => {
    setLoadingDetail(true);
    try {
      setSelected(await hrmApi.calendarVersion(id));
    } catch (caught) {
      toast.error(asMessage(caught));
    } finally {
      setLoadingDetail(false);
    }
  }, []);

  const loadShiftData = useCallback(async () => {
    setLoadingShiftData(true);
    setShiftError(null);
    try {
      const [shiftResponse, scheduleResponse, nodeResponse] = await Promise.all([
        hrmApi.calendarShifts(),
        hrmApi.calendarShiftSchedules(),
        hrmApi.organizationNodes(),
      ]);
      setShifts(shiftResponse.items ?? []);
      setSchedules(scheduleResponse.items ?? []);
      setNodes(nodeResponse.items ?? []);
    } catch (caught) {
      setShiftError(asMessage(caught));
      setShifts([]);
      setSchedules([]);
      setNodes([]);
    } finally {
      setLoadingShiftData(false);
    }
  }, []);

  const loadVersions = useCallback(
    async (targetYear = year) => {
      setLoading(true);
      setError(null);
      try {
        const response = await hrmApi.calendarVersions(targetYear);
        setItems(response.items);
        const preferred =
          response.items.find((item) => item.status === 'Draft') ??
          response.items.find((item) => item.status === 'Published') ??
          response.items[0] ??
          null;
        if (preferred) await loadDetail(preferred.id);
        else setSelected(null);
      } catch (caught) {
        setError(asMessage(caught));
        setItems([]);
        setSelected(null);
      } finally {
        setLoading(false);
      }
    },
    [loadDetail, year]
  );

  useEffect(() => {
    void loadVersions(year);
  }, [loadVersions, year]);
  useEffect(() => {
    void loadShiftData();
  }, [loadShiftData]);
  useEffect(() => {
    setDay((current) => ({ ...current, date: dateKey(year, 1, 1) }));
    setNewName(`Lịch doanh nghiệp ${year}`);
  }, [year]);

  const refresh = async () => {
    await Promise.all([loadVersions(year), loadShiftData()]);
  };

  const runAction = async (work: () => Promise<unknown>, success: string) => {
    try {
      setActionBusy(true);
      await work();
      toast.success(success);
      await refresh();
    } catch (caught) {
      toast.error(asMessage(caught));
    } finally {
      setActionBusy(false);
    }
  };

  const createVersion = () => {
    if (!newName.trim() || !reason.trim()) {
      toast.error('Nhập tên lịch và lý do tạo.');
      return;
    }
    void runAction(async () => {
      await hrmApi.createCalendarVersion(year, { name: newName.trim(), reason: reason.trim() });
      setCreateOpen(false);
    }, 'Đã tạo bản nháp lịch trong database.');
  };

  const saveDay = () => {
    if (!selected || !day.name.trim()) {
      toast.error('Chọn version Draft và nhập tên ngày cấu hình.');
      return;
    }
    if (day.date.slice(0, 4) !== String(selected.year)) {
      toast.error('Ngày cấu hình phải thuộc đúng năm của version.');
      return;
    }
    if (day.dayType === 'MakeupWorkingDay' && !day.makeupForDate) {
      toast.error('Ngày làm bù phải tham chiếu ngày nghỉ.');
      return;
    }
    void runAction(
      () =>
        hrmApi.saveCalendarDay(selected.id, day.date, selected.version, {
          ...day,
          name: day.name.trim(),
          description: day.description?.trim() || null,
        }),
      'Đã lưu ngày cấu hình.'
    );
  };

  const removeDay = (date: string) => {
    if (selected)
      void runAction(
        () => hrmApi.removeCalendarDay(selected.id, date, selected.version, 'Gỡ ngày cấu hình theo rà soát HR.'),
        'Đã gỡ ngày cấu hình khỏi bản nháp.'
      );
  };

  const openHistory = async () => {
    if (!selected) return;
    try {
      setHistory(await hrmApi.calendarHistory(selected.id).then((response) => response.items));
      setHistoryOpen(true);
    } catch (caught) {
      toast.error(asMessage(caught));
    }
  };

  const publishedVersion = items.find((item) => item.status === 'Published');
  const activeSchedules = schedules.filter((schedule) => schedule.status === 'Active');
  const nodeName = (id: string) => nodes.find((node) => node.id === id)?.name ?? 'Khối chưa xác định';

  return (
    <main className="cal-page">
      {/* Executive Hero Banner */}
      <section className="cal-hero-banner">
        <div className="cal-hero-title-group">
          <div className="cal-hero-badge">
            <Sparkles className="w-3.5 h-3.5" />
            CẤU HÌNH DOANH NGHIỆP · ENTERPRISE CALENDAR
          </div>
          <h1>Lịch Doanh Nghiệp &amp; Quy Định Ngày Công</h1>
          <p>
            Thiết lập lịch làm việc, quy định ngày lễ/Tết, ngày nghỉ công ty và ngày làm bù theo từng phiên bản (version) chính thức. Ca/kíp được đồng bộ thời gian thực từ module Khối.
          </p>
        </div>

        <div className="flex items-center gap-3 flex-wrap">
          <button
            className="cal-btn secondary text-xs"
            onClick={() => void refresh()}
            disabled={loading || actionBusy}
          >
            <RefreshCw className={`w-4 h-4 ${loading || actionBusy ? 'animate-spin' : ''}`} />
            Làm mới dữ liệu
          </button>
          <button className="cal-btn primary-glass text-xs" onClick={() => setCreateOpen(true)}>
            <Plus className="w-4 h-4" /> Tạo version mới
          </button>
        </div>
      </section>

      {/* Control Ribbon & Year Selector */}
      <section className="cal-control-card">
        <div className="flex items-center gap-3 flex-wrap">
          <div className="emp-field min-w-[160px]">
            <label htmlFor="cal-year-select" className="text-[11px] font-bold text-slate-500 uppercase tracking-wider block mb-1">
              NĂM ÁP DỤNG
            </label>
            <div className="flex items-center gap-2">
              <input
                id="cal-year-select"
                type="number"
                min="2020"
                max="2100"
                className="h-[42px] px-3 border border-slate-300 rounded-xl bg-slate-50 font-extrabold text-slate-900 w-32 focus:bg-white focus:border-indigo-600 outline-none transition text-sm"
                value={year}
                onChange={(event) => setYear(Number(event.target.value) || currentYear)}
              />
              <button
                className="cal-btn secondary text-xs h-[42px]"
                onClick={() => void refresh()}
              >
                <CalendarDays className="w-4 h-4 text-indigo-700" /> Xem lịch năm {year}
              </button>
            </div>
          </div>
        </div>

        {/* Quick KPI Stat Ribbon */}
        <div className="flex items-center gap-3 flex-wrap text-xs">
          <div className="flex items-center gap-2 px-3.5 py-2.5 rounded-xl bg-blue-50 border border-blue-200 font-semibold text-blue-900">
            <Layers className="w-4 h-4 text-blue-700" />
            <span>Version ban hành: <strong>{publishedVersion ? `v${publishedVersion.versionNumber}` : 'Chưa có'}</strong></span>
          </div>

          <div className="flex items-center gap-2 px-3.5 py-2.5 rounded-xl bg-indigo-50 border border-indigo-200 font-semibold text-indigo-900">
            <Building2 className="w-4 h-4 text-indigo-700" />
            <span>Lịch theo Khối: <strong>{activeSchedules.length} lịch active</strong></span>
          </div>

          <div className="flex items-center gap-2 px-3.5 py-2.5 rounded-xl bg-slate-100 border border-slate-200 font-semibold text-slate-700">
            <Clock className="w-4 h-4 text-slate-600" />
            <span>Danh mục ca: <strong>{shifts.length} ca kíp</strong></span>
          </div>
        </div>
      </section>

      {/* Main Content Workspace Grid */}
      {loading ? (
        <LoadingState />
      ) : error ? (
        <section className="cal-card">
          <ErrorState retry={() => void refresh()} />
          <p className="text-center text-sm text-rose-600 font-semibold">{error}</p>
        </section>
      ) : (
        <div className="cal-workspace-grid">
          {/* Left Sidebar: Version List & Applied Schedules */}
          <div className="space-y-5">
            {/* Version List Card */}
            <section className="cal-card">
              <div className="cal-card-head">
                <div className="cal-card-title">
                  <h2>Version Lịch {year}</h2>
                  <p>Mỗi năm có tối đa một version Published chính thức.</p>
                </div>
              </div>

              {items.length === 0 ? (
                <EmptyState />
              ) : (
                <div className="space-y-2.5">
                  {items.map((item) => {
                    const isSelected = selected?.id === item.id;
                    return (
                      <button
                        key={item.id}
                        className={`cal-version-item ${isSelected ? 'active' : ''}`}
                        onClick={() => void loadDetail(item.id)}
                      >
                        <div className="flex items-center justify-between gap-2">
                          <strong className="text-sm text-slate-900 font-bold">
                            v{item.versionNumber} · {item.name}
                          </strong>
                          <StatusBadge status={item.status} />
                        </div>
                        <p className="text-xs text-slate-500 mt-1">
                          {item.previousVersionId ? 'Revision từ version trước' : 'Version khởi tạo'} · Token: v{item.version}
                        </p>
                      </button>
                    );
                  })}
                </div>
              )}
            </section>

            {/* Shift Schedules Applied Card */}
            <section className="cal-card">
              <div className="cal-card-head">
                <div className="cal-card-title">
                  <h3>Nguồn ca/kíp theo Khối</h3>
                  <p>{loadingShiftData ? 'Đang tải...' : `${activeSchedules.length} lịch active`}</p>
                </div>
                {shiftError && (
                  <button className="cal-btn secondary text-xs h-8 px-2.5" onClick={() => void loadShiftData()}>
                    Thử lại
                  </button>
                )}
              </div>

              {shiftError ? (
                <p className="text-xs font-semibold text-rose-600">{shiftError}</p>
              ) : activeSchedules.length === 0 && !loadingShiftData ? (
                <p className="text-xs text-slate-500 bg-slate-50 p-3 rounded-xl border border-slate-200">
                  Chưa có lịch ca theo phạm vi tổ chức trong database.
                </p>
              ) : (
                <div className="space-y-2">
                  {activeSchedules.map((schedule) => (
                    <div key={schedule.id} className="p-3 rounded-xl border border-slate-200 bg-slate-50/80 text-xs space-y-1">
                      <div className="flex items-center justify-between gap-2">
                        <strong className="text-slate-900 font-bold">{nodeName(schedule.organizationNodeId)}</strong>
                        <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded border border-emerald-200">
                          Active
                        </span>
                      </div>
                      <p className="text-slate-500 text-[11px]">
                        {formatDate(schedule.effectiveFrom)} → {schedule.effectiveTo ? formatDate(schedule.effectiveTo) : 'Vô thời hạn'} · v{schedule.version}
                      </p>
                    </div>
                  ))}
                </div>
              )}
            </section>
          </div>

          {/* Right Main Area: Calendar Version Inspector & Month Grid */}
          <section className="cal-card">
            {loadingDetail ? (
              <LoadingState />
            ) : !selected ? (
              <EmptyState />
            ) : (
              <CalendarVersionEditor
                selected={selected}
                actionBusy={actionBusy}
                day={day}
                setDay={setDay}
                onSaveDay={saveDay}
                onRemoveDay={removeDay}
                onValidate={() =>
                  void runAction(
                    () => hrmApi.validateCalendarVersion(selected.id, selected.version, 'Kiểm tra lịch trước khi ban hành.'),
                    'Lịch đã được kiểm tra hợp lệ.'
                  )
                }
                onPublish={() =>
                  void runAction(
                    () => hrmApi.publishCalendarVersion(selected.id, selected.version, 'Ban hành lịch doanh nghiệp.'),
                    'Đã ban hành lịch doanh nghiệp thành công.'
                  )
                }
                onRevision={() =>
                  void runAction(
                    () => hrmApi.createCalendarRevision(selected.id, selected.version, 'Tạo revision để điều chỉnh lịch đã ban hành.'),
                    'Đã tạo bản nháp Revision từ lịch đang ban hành.'
                  )
                }
                onHistory={() => void openHistory()}
                month={month}
                onMonthChange={setMonth}
                shifts={shifts}
                schedules={schedules}
                nodes={nodes}
              />
            )}
          </section>
        </div>
      )}

      {/* Modal: Create Version */}
      {createOpen && (
        <Modal title={`Tạo version lịch năm ${year}`} onClose={() => setCreateOpen(false)}>
          <div className="space-y-4">
            <div className="emp-field">
              <label htmlFor="new-version-name" className="text-xs font-bold text-slate-700 block mb-1">
                Tên version lịch <span className="text-rose-500">*</span>
              </label>
              <input
                id="new-version-name"
                className="w-full h-11 px-3.5 border border-slate-300 rounded-xl bg-slate-50 font-bold text-slate-900 focus:bg-white focus:border-indigo-600 outline-none transition text-sm"
                value={newName}
                onChange={(event) => setNewName(event.target.value)}
              />
            </div>

            <div className="emp-field">
              <label htmlFor="new-version-reason" className="text-xs font-bold text-slate-700 block mb-1">
                Lý do khởi tạo <span className="text-rose-500">*</span>
              </label>
              <textarea
                id="new-version-reason"
                rows={3}
                className="w-full p-3 border border-slate-300 rounded-xl bg-slate-50 font-medium text-slate-900 focus:bg-white focus:border-indigo-600 outline-none transition text-sm"
                value={reason}
                onChange={(event) => setReason(event.target.value)}
              />
            </div>

            <div className="flex items-center justify-end gap-2 pt-3 border-t border-slate-100">
              <button className="cal-btn secondary text-xs" onClick={() => setCreateOpen(false)}>
                Hủy
              </button>
              <button
                className="cal-btn primary text-xs"
                disabled={actionBusy}
                onClick={createVersion}
              >
                <FilePlus2 className="w-4 h-4" /> Lưu bản nháp
              </button>
            </div>
          </div>
        </Modal>
      )}

      {/* Modal: Version History */}
      {historyOpen && (
        <Modal title="Nhật ký lịch sử version" onClose={() => setHistoryOpen(false)}>
          <div className="max-h-80 space-y-3 overflow-y-auto pr-1">
            {history.length === 0 ? (
              <p className="text-sm text-slate-500 text-center py-4">Chưa có nhật ký lịch sử.</p>
            ) : (
              history.map((item, index) => (
                <div key={index} className="p-3 rounded-xl bg-slate-50 border border-slate-200 text-xs space-y-1">
                  <strong className="text-slate-900 font-bold block text-sm">
                    {String(item.transition ?? item.action ?? item.eventType ?? 'Thao tác lịch')}
                  </strong>
                  <p className="text-slate-500 text-[11px] font-mono">
                    {String(item.occurredAtUtc ?? item.createdAtUtc ?? '')}
                  </p>
                  <p className="text-slate-700 font-medium">{String(item.safeReason ?? item.reason ?? '')}</p>
                </div>
              ))
            )}
          </div>
        </Modal>
      )}
    </main>
  );
}

/* ==========================================================================
   Calendar Version Editor Component
   ========================================================================== */
function CalendarVersionEditor({
  selected,
  actionBusy,
  day,
  setDay,
  onSaveDay,
  onRemoveDay,
  onValidate,
  onPublish,
  onRevision,
  onHistory,
  month,
  onMonthChange,
  shifts,
  schedules,
  nodes,
}: {
  selected: CalendarVersionDetail;
  actionBusy: boolean;
  day: CalendarDayInput & { date: string };
  setDay: React.Dispatch<React.SetStateAction<CalendarDayInput & { date: string }>>;
  onSaveDay: () => void;
  onRemoveDay: (date: string) => void;
  onValidate: () => void;
  onPublish: () => void;
  onRevision: () => void;
  onHistory: () => void;
  month: number;
  onMonthChange: (month: number) => void;
  shifts: CalendarShift[];
  schedules: CalendarShiftSchedule[];
  nodes: OrganizationNode[];
}) {
  const canEdit = selected.status === 'Draft';
  const cells = useMemo(() => {
    const leading = isoWeekday(selected.year, month, 1) - 1;
    return [
      ...Array(leading).fill(null),
      ...Array.from({ length: monthDays(selected.year, month) }, (_, index) => index + 1),
    ];
  }, [month, selected.year]);

  const activeSchedules = schedules.filter((schedule) => schedule.status === 'Active');
  const configuredCount = selected.days.filter((item) => item.date.startsWith(`${selected.year}-`)).length;

  return (
    <div className="space-y-6">
      {/* Editor Card Header */}
      <div className="cal-card-head">
        <div className="cal-card-title">
          <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
            VERSION {selected.versionNumber}
          </span>
          <h2>{selected.name}</h2>
          <div className="flex items-center gap-2 mt-1">
            <StatusBadge status={selected.status} />
            <span className="text-xs text-slate-500 font-mono font-medium">· Token dữ liệu: v{selected.version}</span>
          </div>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          <button className="cal-btn secondary text-xs" onClick={onHistory}>
            <History className="w-4 h-4 text-slate-600" /> Lịch sử
          </button>
          {selected.status === 'Draft' && (
            <button className="cal-btn secondary text-xs" disabled={actionBusy} onClick={onValidate}>
              <CheckCircle2 className="w-4 h-4 text-blue-600" /> Kiểm tra (Validate)
            </button>
          )}
          {selected.status === 'Validated' && (
            <button className="cal-btn primary text-xs" disabled={actionBusy} onClick={onPublish}>
              <Send className="w-4 h-4" /> Ban hành chính thức
            </button>
          )}
          {selected.status === 'Published' && (
            <button className="cal-btn primary text-xs" disabled={actionBusy} onClick={onRevision}>
              <FilePlus2 className="w-4 h-4" /> Tạo Revision mới
            </button>
          )}
        </div>
      </div>

      {/* Alert Notice Bar */}
      <div
        className={`p-3.5 rounded-2xl border text-xs font-semibold flex items-center gap-2.5 ${
          canEdit
            ? 'bg-blue-50 border-blue-200 text-blue-900'
            : selected.status === 'Published'
            ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
            : 'bg-amber-50 border-amber-200 text-amber-900'
        }`}
      >
        <Info className="w-4 h-4 flex-shrink-0" />
        <span>
          {canEdit
            ? 'Bạn đang chỉnh sửa bản nháp Draft. Sau khi kiểm tra (Validate), version sẽ được khóa để sẵn sàng ban hành.'
            : selected.status === 'Published'
            ? 'Lịch đang được ban hành chính thức. Tạo Revision mới nếu cần điều chỉnh quy định ngày công.'
            : 'Version đã kiểm tra thành công và đang chờ ban hành chính thức.'}
        </span>
      </div>

      {/* Month Interactive Calendar Grid Container */}
      <section className="cal-month-card">
        {/* Month Switcher Header */}
        <div className="flex items-center justify-between gap-3 flex-wrap pb-3 border-b border-slate-200">
          <div>
            <h3 className="text-lg font-extrabold text-slate-900">
              Lịch {monthNames[month - 1]} / {selected.year}
            </h3>
            <p className="text-xs text-slate-500">
              Màu sắc hiển thị từ quy định lịch doanh nghiệp; ca kíp hiển thị tự động từ Khối đang hiệu lực.
            </p>
          </div>

          <div className="flex items-center gap-2">
            <button
              className="cal-icon-btn"
              aria-label="Tháng trước"
              onClick={() => onMonthChange(month === 1 ? 12 : month - 1)}
            >
              <ChevronLeft className="w-4 h-4" />
            </button>
            <select
              className="h-[38px] px-3 border border-slate-300 rounded-xl bg-white text-xs font-bold text-slate-800 outline-none"
              value={month}
              onChange={(event) => onMonthChange(Number(event.target.value))}
            >
              {monthNames.map((name, index) => (
                <option key={name} value={index + 1}>
                  {name}
                </option>
              ))}
            </select>
            <button
              className="cal-icon-btn"
              aria-label="Tháng sau"
              onClick={() => onMonthChange(month === 12 ? 1 : month + 1)}
            >
              <ChevronRight className="w-4 h-4" />
            </button>
          </div>
        </div>

        {/* 7-Weekday Name Headers */}
        <div className="cal-grid-header">
          {weekdayNames.map((name) => (
            <div key={name}>{name}</div>
          ))}
        </div>

        {/* Calendar Days Cells Grid */}
        <div className="cal-days-grid">
          {cells.map((value, index) =>
            value === null ? (
              <div key={`empty-${index}`} className="min-h-[112px] rounded-2xl border border-transparent" />
            ) : (
              <CalendarDayCell
                key={value}
                day={value}
                year={selected.year}
                month={month}
                version={selected}
                schedules={activeSchedules}
                shifts={shifts}
                nodes={nodes}
              />
            )
          )}
        </div>

        {/* Color Legend Bar */}
        <div className="cal-legend-bar">
          <div className="cal-legend-item">
            <div className="cal-legend-box bg-white border-slate-300" />
            <span>Ngày làm việc</span>
          </div>
          <div className="cal-legend-item">
            <div className="cal-legend-box bg-slate-100 border-slate-300" />
            <span>Nghỉ hằng tuần</span>
          </div>
          <div className="cal-legend-item">
            <div className="cal-legend-box bg-rose-100 border-rose-300" />
            <span>Lễ/Tết</span>
          </div>
          <div className="cal-legend-item">
            <div className="cal-legend-box bg-amber-100 border-amber-300" />
            <span>Nghỉ công ty</span>
          </div>
          <div className="cal-legend-item">
            <div className="cal-legend-box bg-violet-100 border-violet-300" />
            <span>Ngày làm bù</span>
          </div>
        </div>
      </section>

      {/* Configured Days List Table & Form Drawer */}
      <div className="grid gap-6 xl:grid-cols-[minmax(0,1fr)_340px]">
        {/* Table of Custom Configured Days */}
        <div>
          <h3 className="text-sm font-extrabold text-slate-900 mb-3">
            Các ngày đã cấu hình quy định ({configuredCount})
          </h3>
          {selected.days.length === 0 ? (
            <EmptyState />
          ) : (
            <div className="att-table-container">
              <table className="att-table">
                <thead>
                  <tr>
                    <th>Ngày áp dụng</th>
                    <th>Loại ngày</th>
                    <th>Tên quy định</th>
                    <th>Hưởng lương</th>
                    {canEdit && <th className="text-right">Thao tác</th>}
                  </tr>
                </thead>
                <tbody>
                  {selected.days.map((item) => (
                    <tr key={item.id}>
                      <td>
                        <strong className="font-mono font-bold text-slate-900 text-xs">
                          {formatDate(item.date)}
                        </strong>
                      </td>
                      <td>
                        <span className="text-xs font-semibold text-slate-700">
                          {vietnameseDayType[item.dayType]}
                        </span>
                      </td>
                      <td>
                        <strong className="text-slate-900 text-xs">{item.name}</strong>
                        {item.makeupForDate && (
                          <span className="block text-[11px] text-indigo-700 font-medium mt-0.5">
                            Làm bù cho ngày {formatDate(item.makeupForDate)}
                          </span>
                        )}
                      </td>
                      <td>
                        <span className={`text-xs font-bold ${item.isPaidDayOff ? 'text-emerald-700' : 'text-slate-500'}`}>
                          {item.isPaidDayOff ? 'Có' : 'Không'}
                        </span>
                      </td>
                      {canEdit && (
                        <td className="text-right">
                          <button
                            className="btn-icon-soft text-rose-600 hover:bg-rose-50"
                            title="Gỡ ngày cấu hình"
                            aria-label={`Gỡ ${item.date}`}
                            onClick={() => onRemoveDay(item.date)}
                          >
                            <Trash2 className="w-4 h-4" />
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {/* Add/Edit Day Sidebar Form (Visible only in Draft state) */}
        {canEdit && (
          <aside className="p-4 rounded-2xl border border-slate-200 bg-slate-50 space-y-3.5">
            <h3 className="font-extrabold text-slate-900 text-sm">Thêm / Sửa ngày cấu hình</h3>

            <div className="space-y-3">
              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Ngày áp dụng <span className="text-rose-500">*</span>
                </label>
                <input
                  type="date"
                  className="w-full h-10 px-3 border border-slate-300 rounded-xl bg-white font-bold text-slate-900 text-xs outline-none"
                  value={day.date}
                  onChange={(event) => setDay((value) => ({ ...value, date: event.target.value }))}
                />
              </div>

              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Loại ngày <span className="text-rose-500">*</span>
                </label>
                <select
                  className="w-full h-10 px-3 border border-slate-300 rounded-xl bg-white font-bold text-slate-900 text-xs outline-none"
                  value={day.dayType}
                  onChange={(event) =>
                    setDay((value) => ({
                      ...value,
                      dayType: event.target.value as CalendarDayInput['dayType'],
                      isPaidDayOff: event.target.value === 'PublicHoliday' || event.target.value === 'CompanyHoliday',
                    }))
                  }
                >
                  {Object.entries(vietnameseDayType).map(([value, label]) => (
                    <option key={value} value={value}>
                      {label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">
                  Tên ngày quy định <span className="text-rose-500">*</span>
                </label>
                <input
                  className="w-full h-10 px-3 border border-slate-300 rounded-xl bg-white font-bold text-slate-900 text-xs outline-none"
                  value={day.name}
                  onChange={(event) => setDay((value) => ({ ...value, name: event.target.value }))}
                  placeholder="Ví dụ: Quốc khánh 02/09"
                />
              </div>

              {day.dayType === 'MakeupWorkingDay' && (
                <div className="emp-field">
                  <label className="text-xs font-bold text-slate-700 block mb-1">
                    Ngày nghỉ được làm bù <span className="text-rose-500">*</span>
                  </label>
                  <input
                    type="date"
                    className="w-full h-10 px-3 border border-slate-300 rounded-xl bg-white font-bold text-slate-900 text-xs outline-none"
                    value={day.makeupForDate ?? ''}
                    onChange={(event) => setDay((value) => ({ ...value, makeupForDate: event.target.value || null }))}
                  />
                </div>
              )}

              <label className="flex items-center gap-2 text-xs font-semibold text-slate-700 cursor-pointer pt-1">
                <input
                  type="checkbox"
                  className="w-4 h-4 rounded border-slate-300 text-indigo-600"
                  checked={day.isPaidDayOff}
                  onChange={(event) => setDay((value) => ({ ...value, isPaidDayOff: event.target.checked }))}
                />
                Nghỉ vẫn hưởng nguyên lương
              </label>

              <div className="emp-field">
                <label className="text-xs font-bold text-slate-700 block mb-1">Ghi chú</label>
                <textarea
                  rows={2}
                  className="w-full p-2.5 border border-slate-300 rounded-xl bg-white font-medium text-slate-900 text-xs outline-none"
                  value={day.description ?? ''}
                  onChange={(event) => setDay((value) => ({ ...value, description: event.target.value }))}
                />
              </div>

              <button
                className="cal-btn primary w-full justify-center text-xs"
                disabled={actionBusy}
                onClick={onSaveDay}
              >
                Lưu ngày cấu hình
              </button>
            </div>
          </aside>
        )}
      </div>
    </div>
  );
}

/* ==========================================================================
   Calendar Day Cell Component
   ========================================================================== */
function CalendarDayCell({
  day,
  year,
  month,
  version,
  schedules,
  shifts,
  nodes,
}: {
  day: number;
  year: number;
  month: number;
  version: CalendarVersionDetail;
  schedules: CalendarShiftSchedule[];
  shifts: CalendarShift[];
  nodes: OrganizationNode[];
}) {
  const date = dateKey(year, month, day);
  const type = defaultDayType(version, year, month, day);
  const override = version.days.find((item) => item.date === date);
  const today = new Date();
  const isToday = today.getFullYear() === year && today.getMonth() + 1 === month && today.getDate() === day;
  const companyDayOff = type === 'PublicHoliday' || type === 'CompanyHoliday';

  const shiftItems = companyDayOff ? [] : schedules
    .map((schedule) => {
      const item = shiftForDay(schedule, shifts, year, month, day);
      if (!item) return null;
      const node = nodes.find((entry) => entry.id === schedule.organizationNodeId);
      return { ...item, nodeName: node?.name ?? 'Khối' };
    })
    .filter((item): item is { label: string; isOff: boolean; nodeName: string } => item !== null)
    .slice(0, 2);

  return (
    <article
      className={`cal-day-cell ${dayToneClass(type)} ${isToday ? 'is-today' : ''}`}
      aria-label={`${formatDate(date)} - ${vietnameseDayType[type]}`}
    >
      <div className="flex items-start justify-between gap-1">
        <span className="cal-day-num">{day}</span>
        {override ? (
          <span className="cal-tag-override">Cấu hình</span>
        ) : type === 'WeeklyRestDay' ? (
          <span className="cal-tag-rest">Nghỉ tuần</span>
        ) : null}
      </div>

      <div className="cal-day-content">
        {override?.name ? (
          <p className="cal-day-event-name truncate" title={override.name}>
            {override.name}
          </p>
        ) : (
          <p className="cal-day-type-label">{vietnameseDayType[type]}</p>
        )}
      </div>

      {companyDayOff ? (
        <div className="cal-shift-list">
          <div className="cal-shift-pill off" title="Ngày nghỉ theo Lịch doanh nghiệp">
            <span className="truncate">Nghỉ theo lịch doanh nghiệp</span>
          </div>
        </div>
      ) : shiftItems.length > 0 ? (
        <div className="cal-shift-list">
          {shiftItems.map((item) => (
            <div
              key={item.nodeName}
              className={`cal-shift-pill ${item.isOff ? 'off' : 'active'}`}
              title={`${item.nodeName}: ${item.label}`}
            >
              <span className="truncate"><strong>{item.nodeName}:</strong> {item.label}</span>
            </div>
          ))}
        </div>
      ) : (
        <div className="h-4" />
      )}
    </article>
  );
}

/* ==========================================================================
   Modal Dialog Component
   ========================================================================== */
function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: React.ReactNode }) {
  return (
    <div className="cal-modal-backdrop" role="presentation" onClick={onClose}>
      <div
        className="cal-modal-card"
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(event) => event.stopPropagation()}
      >
        <div className="cal-modal-header">
          <h3>{title}</h3>
          <button
            className="w-8 h-8 rounded-full hover:bg-slate-100 flex items-center justify-center text-slate-500 transition"
            aria-label="Đóng"
            onClick={onClose}
          >
            <X className="w-5 h-5" />
          </button>
        </div>
        {children}
      </div>
    </div>
  );
}
