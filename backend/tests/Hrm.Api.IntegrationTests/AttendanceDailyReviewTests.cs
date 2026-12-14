using Hrm.Application.Attendance;
using Hrm.Domain.Attendance;
using Hrm.Infrastructure.Demo;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hrm.Api.IntegrationTests;

public sealed class AttendanceDailyReviewTests(SqlServerJourneyFactory factory)
    : IClassFixture<SqlServerJourneyFactory>
{
    [Fact]
    public async Task Missing_checkout_is_opened_then_expired_and_marked_missing_idempotently()
    {
        await factory.EnsureCurrentAttendanceScenarioAsync();
        var employeeId = DemoScenarioIds.Employee(Hrm.Domain.Access.ActorType.Employee);
        var businessDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-2);
        Guid recordId;
        Guid scheduledDayId;
        DateTimeOffset dueAtUtc;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
            var period = await db.AttendancePeriodsSet.SingleAsync(item =>
                item.StartDate == new DateOnly(businessDate.Year, businessDate.Month, 1));
            var referenceDay = await db.ScheduledAttendanceDaysSet.SingleAsync(item =>
                item.PeriodId == period.Id && item.EmployeeId == employeeId
                && item.BusinessDate == businessDate.AddDays(2));
            var day = new ScheduledAttendanceDay(
                Guid.NewGuid(), period.Id, employeeId, businessDate,
                referenceDay.ShiftVersionId, referenceDay.AttendancePolicyVersionId,
                referenceDay.OrganizationAssignmentId,
                referenceDay.ExpectedStartAtUtc?.AddDays(-2),
                referenceDay.ExpectedEndAtUtc?.AddDays(-2),
                ScheduledAttendanceDayType.WorkDay);
            var record = new AttendanceRecord(
                Guid.NewGuid(), day.Id, period.Id, employeeId, businessDate,
                day.ShiftVersionId, day.AttendancePolicyVersionId,
                day.OrganizationAssignmentId, "Browser");
            record.CheckIn(new DateTimeOffset(
                businessDate.ToDateTime(new TimeOnly(23, 10)), TimeSpan.FromHours(7)).ToUniversalTime());
            db.ScheduledAttendanceDaysSet.Add(day);
            db.AttendanceRecordsSet.Add(record);
            await db.SaveChangesAsync();
            recordId = record.Id;
            scheduledDayId = day.Id;
            dueAtUtc = new DateTimeOffset(
                    businessDate.AddDays(1).ToDateTime(new TimeOnly(0, 0)).AddMinutes(-1),
                    TimeSpan.FromHours(7))
                .ToUniversalTime().AddHours(24);
        }

        var reviewAtUtc = dueAtUtc.AddHours(-12);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var synchronizer = scope.ServiceProvider.GetRequiredService<AttendanceDailyReviewSynchronizer>();
            Assert.True(await synchronizer.SynchronizeAsync(reviewAtUtc) >= 1);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
            var record = await db.AttendanceRecordsSet.SingleAsync(item => item.Id == recordId);
            var day = await db.ScheduledAttendanceDaysSet.SingleAsync(item => item.Id == scheduledDayId);
            var exception = await db.AttendanceExceptionsSet.SingleAsync(item => item.AttendanceRecordId == recordId);
            Assert.Equal(AttendanceRecordState.CheckedIn, record.State);
            Assert.Equal(AttendanceDayResult.ExceptionPending, record.DayResult);
            Assert.Equal(ScheduledAttendanceDayResult.ExceptionPending, day.Result);
            Assert.Equal(AttendanceExceptionState.Open, exception.ReviewState);
            Assert.Equal(dueAtUtc, exception.DueAtUtc);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var synchronizer = scope.ServiceProvider.GetRequiredService<AttendanceDailyReviewSynchronizer>();
            Assert.True(await synchronizer.SynchronizeAsync(dueAtUtc.AddMinutes(1)) >= 1);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrmDbContext>();
            var record = await db.AttendanceRecordsSet.SingleAsync(item => item.Id == recordId);
            var day = await db.ScheduledAttendanceDaysSet.SingleAsync(item => item.Id == scheduledDayId);
            var exception = await db.AttendanceExceptionsSet.SingleAsync(item => item.AttendanceRecordId == recordId);
            Assert.Equal(AttendanceRecordState.MissingAttendance, record.State);
            Assert.Equal(AttendanceDayResult.MissingAttendance, record.DayResult);
            Assert.Equal(ScheduledAttendanceDayResult.MissingAttendance, day.Result);
            Assert.Equal(AttendanceExceptionState.Expired, exception.ReviewState);
            Assert.Equal(1, await db.AttendanceExceptionsSet.CountAsync(item => item.AttendanceRecordId == recordId));
            Assert.Equal(2, await db.ActivityHistorySet.CountAsync(item =>
                item.AggregateType == nameof(AttendanceException) && item.AggregateId == exception.Id));
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var synchronizer = scope.ServiceProvider.GetRequiredService<AttendanceDailyReviewSynchronizer>();
            Assert.Equal(0, await synchronizer.SynchronizeAsync(dueAtUtc.AddHours(2)));
        }
    }
}
