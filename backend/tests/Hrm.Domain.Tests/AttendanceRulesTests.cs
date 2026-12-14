using Hrm.Domain.Attendance;
using Hrm.Domain.Common;

namespace Hrm.Domain.Tests;

public sealed class AttendanceRulesTests
{
    [Fact]
    public void Check_out_requires_prior_check_in()
    {
        var record = NewRecord();
        var error = Assert.Throws<DomainRuleException>(() => record.CheckOut(DateTimeOffset.UtcNow));
        Assert.Equal("CHECK_OUT_WITHOUT_CHECK_IN", error.Code);
    }

    [Fact]
    public void Check_in_then_check_out_is_a_valid_transition()
    {
        var record = NewRecord();
        var checkIn = new DateTimeOffset(2026, 7, 25, 1, 0, 0, TimeSpan.Zero);

        record.CheckIn(checkIn);
        record.CheckOut(checkIn.AddHours(8));

        Assert.Equal(AttendanceRecordState.CheckedOut, record.State);
        Assert.Equal(3, record.Version);
    }

    [Fact]
    public void Repeated_punches_follow_the_latest_action()
    {
        var record = NewRecord();
        var instant = DateTimeOffset.UtcNow;
        record.CheckIn(instant);

        record.CheckOut(instant.AddMinutes(1));
        record.CheckOut(instant.AddMinutes(1));
        record.CheckIn(instant.AddMinutes(2));
        Assert.Equal(AttendanceRecordState.CheckedIn, record.State);
        Assert.Null(record.CheckOutAtUtc);
    }

    [Fact]
    public void Scheduled_absence_can_be_marked_missing_and_later_reused_for_check_in()
    {
        var record = AttendanceRecord.CreateScheduledAbsence(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 11, 20), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(AttendanceRecordState.NotCheckedIn, record.State);

        record.MarkMissingAttendance();
        Assert.Equal(AttendanceRecordState.MissingAttendance, record.State);

        record.CheckIn(new DateTimeOffset(2026, 11, 20, 1, 0, 0, TimeSpan.Zero));
        Assert.Equal(AttendanceRecordState.CheckedIn, record.State);
    }

    [Fact]
    public void Closed_period_requires_reason_before_reopen()
    {
        var period = new AttendancePeriod(
            Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 31),
            Guid.NewGuid());
        period.StartClosing(DateTimeOffset.UtcNow);
        period.Close(DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainRuleException>(() =>
            period.Reopen("", DateTimeOffset.UtcNow));

        Assert.Equal("REASON_REQUIRED", error.Code);
    }

    [Fact]
    public void Exception_requires_explanation_before_manager_decision()
    {
        var exception = new AttendanceException(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "MissingCheckOut");

        var error = Assert.Throws<DomainRuleException>(() =>
            exception.ManagerDecide(true));

        Assert.Equal("INVALID_EXCEPTION_STATE", error.Code);
    }

    [Fact]
    public void New_verification_session_moves_from_gps_directly_to_face()
    {
        var now = new DateTimeOffset(2026, 10, 9, 8, 0, 0, TimeSpan.Zero);
        var session = new AttendanceVerificationSession(
            Guid.NewGuid(), Guid.NewGuid(), "CheckIn", string.Empty,
            now, now.AddMinutes(10));

        session.VerifyWifi("192.168.2.100", now.AddSeconds(1));
        session.VerifyGps(11.060585m, 106.697455m, 0, 5m, now.AddSeconds(2));

        Assert.Equal(VerificationStep.Face, session.CurrentStep);

        session.VerifyFace("test-face-reference", 0.99m, 0.99m, 0.8m, "test-v1", now.AddSeconds(3));
        Assert.Equal(VerificationStep.ReadyToCommit, session.CurrentStep);
    }

    private static AttendanceRecord NewRecord() =>
        new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 7, 25), null, Guid.NewGuid(), Guid.NewGuid(), "Browser");
}
