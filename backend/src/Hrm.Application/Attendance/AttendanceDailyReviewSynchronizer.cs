using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Hrm.Application.Abstractions;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.History;
using Hrm.Domain.Workflow;

namespace Hrm.Application.Attendance;

/// <summary>
/// Reconciles incomplete check-outs and expires overdue attendance exceptions.
/// It is safe to run repeatedly: existing exceptions and terminal states are retained.
/// </summary>
public sealed class AttendanceDailyReviewSynchronizer(IHrmDbContext db)
{
    private const string MissingCheckoutType = "MissingCheckOut";
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<int> SynchronizeAsync(
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        var now = nowUtc.ToUniversalTime();
        var periods = db.AttendancePeriods
            .Where(item => item.Status == AttendancePeriodStatus.Open
                || item.Status == AttendancePeriodStatus.Reopened)
            .ToList();
        var periodIds = periods.Select(item => item.Id).ToHashSet();
        if (periodIds.Count == 0) return 0;

        var days = db.ScheduledAttendanceDays
            .Where(item => periodIds.Contains(item.PeriodId)
                && item.DayType == ScheduledAttendanceDayType.WorkDay)
            .ToList();
        var records = db.AttendanceRecords
            .Where(item => periodIds.Contains(item.PeriodId))
            .ToList();
        var recordsByDay = records.ToDictionary(item => item.ScheduledAttendanceDayId);
        var daysById = days.ToDictionary(item => item.Id);
        var exceptions = db.AttendanceExceptions.ToList();
        var workflows = db.WorkflowVersions
            .Where(version => version.LifecycleStatus == WorkflowLifecycle.Active)
            .ToList();
        var definitions = db.WorkflowDefinitions.ToDictionary(item => item.Id);
        var changed = 0;

        foreach (var day in days)
        {
            if (now < ReviewAtUtc(day)) continue;

            if (!recordsByDay.TryGetValue(day.Id, out var absenceRecord))
            {
                absenceRecord = AttendanceRecord.CreateScheduledAbsence(
                    Guid.NewGuid(), day.Id, day.PeriodId, day.EmployeeId, day.BusinessDate,
                    day.ShiftVersionId, day.AttendancePolicyVersionId, day.OrganizationAssignmentId);
                db.Add(absenceRecord);
                recordsByDay[day.Id] = absenceRecord;
                records.Add(absenceRecord);
                AddAudit(
                    nameof(AttendanceRecord), absenceRecord.Id, "MissingAttendance",
                    new { state = (AttendanceRecordState?)null, dayResult = (AttendanceDayResult?)null },
                    new { absenceRecord.State, absenceRecord.DayResult, absenceRecord.BusinessDate }, now);
                changed++;
            }

            if (absenceRecord.CheckInAtUtc is null && absenceRecord.State == AttendanceRecordState.NotCheckedIn)
            {
                absenceRecord.MarkMissingAttendance();
                day.SetResult(ScheduledAttendanceDayResult.MissingAttendance);
                changed++;
            }
        }

        foreach (var record in records)
        {
            if (record.CheckInAtUtc is null || record.CheckOutAtUtc is not null || record.State != AttendanceRecordState.CheckedIn)
                continue;
            if (!daysById.TryGetValue(record.ScheduledAttendanceDayId, out var day)) continue;
            var reviewAt = ReviewAtUtc(day);
            if (now < reviewAt) continue;

            var exception = exceptions.FirstOrDefault(item =>
                item.AttendanceRecordId == record.Id && item.ExceptionType == MissingCheckoutType);
            if (exception is null)
            {
                var workflow = ResolveWorkflow(workflows, definitions, record.BusinessDate);
                exception = new AttendanceException(
                    DeterministicExceptionId(record.Id), record.Id, workflow.Id,
                    MissingCheckoutType, reviewAt.AddHours(24));
                db.Add(exception);
                exceptions.Add(exception);
                AddAudit(
                    nameof(AttendanceException), exception.Id, "MissingCheckoutDetected",
                    new { recordId = record.Id, businessDate = record.BusinessDate, reviewAtUtc = reviewAt },
                    new { exception.ReviewState, exception.DueAtUtc }, now);
                record.MarkExceptionPending();
                day.SetResult(ScheduledAttendanceDayResult.ExceptionPending);
                AddAudit(
                    nameof(AttendanceRecord), record.Id, "AttendanceExceptionPending",
                    new { state = AttendanceRecordState.CheckedIn, dayResult = AttendanceDayResult.Pending },
                    new { record.State, record.DayResult }, now);
                changed++;
            }

            if (exception.ReviewState is not (AttendanceExceptionState.Open
                    or AttendanceExceptionState.EmployeeSubmitted
                    or AttendanceExceptionState.Returned)
                || now < exception.DueAtUtc)
                continue;

            var beforeState = exception.ReviewState;
            exception.Expire(now);
            if (exception.ReviewState != AttendanceExceptionState.Expired) continue;

            var recordBefore = new { record.State, record.DayResult };
            record.MarkMissingAttendance();
            day.SetResult(ScheduledAttendanceDayResult.MissingAttendance);
            AddAudit(
                nameof(AttendanceException), exception.Id, "AttendanceExceptionExpired",
                new { reviewState = beforeState, dueAtUtc = exception.DueAtUtc },
                new { exception.ReviewState, recordId = record.Id }, now);
            AddAudit(
                nameof(AttendanceRecord), record.Id, "MissingAttendance",
                recordBefore,
                new { record.State, record.DayResult }, now);
            changed++;
        }

        // Expire other overdue, non-terminal explanations as well. A missing-checkout
        // exception was handled above so its attendance aggregate is updated together.
        foreach (var exception in exceptions.Where(item => item.ExceptionType != MissingCheckoutType
                     && (item.ReviewState is AttendanceExceptionState.Open
                         or AttendanceExceptionState.EmployeeSubmitted
                         or AttendanceExceptionState.Returned)
                     && item.DueAtUtc <= now))
        {
            var before = exception.ReviewState;
            exception.Expire(now);
            if (exception.ReviewState != AttendanceExceptionState.Expired) continue;
            AddAudit(
                nameof(AttendanceException), exception.Id, "AttendanceExceptionExpired",
                new { reviewState = before, dueAtUtc = exception.DueAtUtc },
                new { exception.ReviewState }, now);
            changed++;
        }

        if (changed > 0) await db.SaveChangesAsync(cancellationToken);
        return changed;
    }

    private DateTimeOffset ReviewAtUtc(ScheduledAttendanceDay day)
    {
        if (day.ExpectedEndAtUtc is DateTimeOffset expectedEnd
            && expectedEnd.ToOffset(VietnamOffset).Date > day.BusinessDate.ToDateTime(TimeOnly.MinValue).Date)
            return expectedEnd.ToUniversalTime().AddMinutes(CheckoutAllowanceMinutes(day.AttendancePolicyVersionId));

        var localCutoff = day.BusinessDate.AddDays(1).ToDateTime(new TimeOnly(0, 0))
            .AddMinutes(-1);
        return new DateTimeOffset(localCutoff, VietnamOffset).ToUniversalTime();
    }

    private int CheckoutAllowanceMinutes(Guid attendancePolicyVersionId)
    {
        var parameter = db.PolicyParameters
            .Where(item => item.PolicyVersionId == attendancePolicyVersionId)
            .AsEnumerable()
            .FirstOrDefault(item => string.Equals(item.ParameterCode,
                "CHECKOUT_ALLOWANCE_MINUTES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.ParameterCode,
                    "CheckoutAllowanceMinutes", StringComparison.OrdinalIgnoreCase));
        return parameter?.ValueDecimal is decimal minutes
            ? Math.Clamp((int)Math.Ceiling(minutes), 0, 1440)
            : 0;
    }

    private static Guid DeterministicExceptionId(Guid recordId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"attendance:{recordId:N}:{MissingCheckoutType}"));
        return new Guid(bytes.AsSpan(0, 16));
    }

    private static WorkflowVersion ResolveWorkflow(
        IReadOnlyCollection<WorkflowVersion> workflows,
        IReadOnlyDictionary<Guid, WorkflowDefinition> definitions,
        DateOnly businessDate)
    {
        var candidates = workflows.Where(version => definitions.TryGetValue(version.WorkflowDefinitionId, out var definition)
                && definition.SourceType == "AttendanceAdjustment"
                && version.RouteTemplateCode == "ATTENDANCE_MANAGER_HR"
                && version.EffectiveFrom <= businessDate
                && (version.EffectiveTo is null || version.EffectiveTo >= businessDate))
            .Take(2).ToArray();
        return candidates.Length == 1
            ? candidates[0]
            : throw new InvalidOperationException("ATTENDANCE_WORKFLOW_REQUIRED");
    }

    private void AddAudit(
        string aggregateType,
        Guid aggregateId,
        string transition,
        object before,
        object after,
        DateTimeOffset occurredAtUtc)
    {
        db.Add(new ActivityHistoryEntry(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid().ToString("N"), 0,
            ActorType.Admin, "attendance.daily-review", aggregateType, aggregateId,
            transition, "Tự động rà soát và hết hạn theo quy tắc chấm công.",
            occurredAtUtc, JsonSerializer.Serialize(before), JsonSerializer.Serialize(after)));
    }
}
