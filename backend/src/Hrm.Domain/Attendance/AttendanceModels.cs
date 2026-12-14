using Hrm.Domain.Common;

namespace Hrm.Domain.Attendance;

public enum AttendancePeriodStatus { Open, Closing, Closed, Reopened }
public enum AttendanceRecordState { NotCheckedIn, CheckedIn, CheckedOut, Adjusted, MissingAttendance }
public enum AttendanceDayResult { Pending, Present, ExceptionPending, MissingAttendance, Adjusted }
public enum AttendanceExceptionState
{
    Open,
    Explained,
    EmployeeSubmitted = Explained,
    ManagerConfirmed,
    HRResolved,
    Returned,
    HRRejected,
    Expired,
    // Backward-compatible name for the terminal manager/HR resolution state.
    Resolved = HRResolved,
}
public enum VerificationStep { Wifi, Gps, Qr, Face, ReadyToCommit, Completed }

public sealed class AttendancePeriod : VersionedEntity
{
    private AttendancePeriod() { }

    public AttendancePeriod(
        Guid id, Guid scopeVersionId, DateOnly startDate, DateOnly endDate,
        Guid appliedWorkPolicyVersionId, Guid? appliedBusinessCalendarVersionId = null)
    {
        if (endDate < startDate)
            throw new DomainRuleException("INVALID_PERIOD", "Khoảng ngày kỳ công không hợp lệ.");
        Id = id;
        ScopeVersionId = scopeVersionId;
        StartDate = startDate;
        EndDate = endDate;
        AppliedWorkPolicyVersionId = appliedWorkPolicyVersionId;
        AppliedBusinessCalendarVersionId = appliedBusinessCalendarVersionId;
        Status = AttendancePeriodStatus.Open;
    }
    public Guid ScopeVersionId { get; private set; }
    public Guid? CompanyOrganizationNodeId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public AttendancePeriodStatus Status { get; private set; }
    public Guid AppliedWorkPolicyVersionId { get; private set; }
    public Guid? AppliedBusinessCalendarVersionId { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public DateTimeOffset? ReopenedAtUtc { get; private set; }
    public string? ReopenReason { get; private set; }

    public void StartClosing(DateTimeOffset instant)
    {
        if (Status is not (AttendancePeriodStatus.Open or AttendancePeriodStatus.Reopened))
            throw new DomainRuleException("INVALID_PERIOD_STATE", "Chỉ kỳ Open/Reopened mới được bắt đầu đóng.");
        Status = AttendancePeriodStatus.Closing;
        Touch();
    }

    public void SetCompanyOrganizationNode(Guid companyOrganizationNodeId) =>
        CompanyOrganizationNodeId = companyOrganizationNodeId;

    public void Close(DateTimeOffset instant)
    {
        if (Status != AttendancePeriodStatus.Closing)
            throw new DomainRuleException("INVALID_PERIOD_STATE", "Chỉ kỳ Closing mới được chốt.");
        Status = AttendancePeriodStatus.Closed;
        ClosedAtUtc = instant;
        Touch();
    }

    public void Reopen(string reason, DateTimeOffset instant)
    {
        if (Status != AttendancePeriodStatus.Closed)
            throw new DomainRuleException("INVALID_PERIOD_STATE", "Chỉ kỳ Closed mới được mở lại.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do mở lại kỳ công.");
        Status = AttendancePeriodStatus.Reopened;
        ReopenReason = reason.Trim();
        ReopenedAtUtc = instant;
        Touch();
    }
}

public enum ScheduledAttendanceDayType { WorkDay, DayOff, Holiday, ApprovedLeave, MissingConfiguration }
public enum ScheduledAttendanceDayResult { Pending, Present, ExceptionPending, MissingAttendance, Adjusted }

public sealed class ScheduledAttendanceDay : VersionedEntity
{
    private ScheduledAttendanceDay() { }

    public ScheduledAttendanceDay(
        Guid id, Guid periodId, Guid employeeId, DateOnly businessDate,
        Guid? shiftVersionId, Guid attendancePolicyVersionId,
        Guid organizationAssignmentId, DateTimeOffset? expectedStartUtc,
        DateTimeOffset? expectedEndUtc, ScheduledAttendanceDayType dayType)
    {
        Id = id;
        PeriodId = periodId;
        EmployeeId = employeeId;
        BusinessDate = businessDate;
        ShiftVersionId = shiftVersionId;
        AttendancePolicyVersionId = attendancePolicyVersionId;
        OrganizationAssignmentId = organizationAssignmentId;
        ExpectedStartAtUtc = expectedStartUtc;
        ExpectedEndAtUtc = expectedEndUtc;
        DayType = dayType;
        Result = ScheduledAttendanceDayResult.Pending;
    }

    public Guid PeriodId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateOnly BusinessDate { get; private set; }
    public Guid? ShiftVersionId { get; private set; }
    public Guid AttendancePolicyVersionId { get; private set; }
    public Guid OrganizationAssignmentId { get; private set; }
    public DateTimeOffset? ExpectedStartAtUtc { get; private set; }
    public DateTimeOffset? ExpectedEndAtUtc { get; private set; }
    public ScheduledAttendanceDayType DayType { get; private set; }
    public ScheduledAttendanceDayResult Result { get; private set; }

    public void SetResult(ScheduledAttendanceDayResult result)
    {
        if (Result == result) return;
        Result = result;
        Touch();
    }
}

public sealed class AttendanceRecord : VersionedEntity
{
    private AttendanceRecord() { }

    public AttendanceRecord(
        Guid id, Guid scheduledAttendanceDayId, Guid periodId, Guid employeeId, DateOnly businessDate,
        Guid? shiftVersionId, Guid attendancePolicyVersionId, Guid organizationAssignmentId,
        string sourceType)
    {
        Id = id;
        ScheduledAttendanceDayId = scheduledAttendanceDayId;
        PeriodId = periodId;
        EmployeeId = employeeId;
        BusinessDate = businessDate;
        ShiftVersionId = shiftVersionId;
        AttendancePolicyVersionId = attendancePolicyVersionId;
        OrganizationAssignmentId = organizationAssignmentId;
        SourceType = ValidateSource(sourceType);
        State = AttendanceRecordState.NotCheckedIn;
        DayResult = AttendanceDayResult.Pending;
        CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public static AttendanceRecord CreateScheduledAbsence(
        Guid id, Guid scheduledAttendanceDayId, Guid periodId, Guid employeeId, DateOnly businessDate,
        Guid? shiftVersionId, Guid attendancePolicyVersionId, Guid organizationAssignmentId)
    {
        var record = new AttendanceRecord(
            id, scheduledAttendanceDayId, periodId, employeeId, businessDate,
            shiftVersionId, attendancePolicyVersionId, organizationAssignmentId, "System");
        return record;
    }
    public Guid ScheduledAttendanceDayId { get; private set; }
    public Guid PeriodId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public DateOnly BusinessDate { get; private set; }
    public Guid? ShiftVersionId { get; private set; }
    public Guid AttendancePolicyVersionId { get; private set; }
    public Guid OrganizationAssignmentId { get; private set; }
    public DateTimeOffset? CheckInAtUtc { get; private set; }
    public DateTimeOffset? CheckOutAtUtc { get; private set; }
    public AttendanceRecordState State { get; private set; }
    public AttendanceDayResult DayResult { get; private set; }
    public int LateMinutes { get; private set; }
    public int EarlyLeaveMinutes { get; private set; }
    public string SourceType { get; private set; } = "Browser";
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void CheckIn(DateTimeOffset instant, DateTimeOffset? expectedStartAtUtc = null)
    {
        CheckInAtUtc = instant;
        CheckOutAtUtc = null;
        State = AttendanceRecordState.CheckedIn;
        DayResult = AttendanceDayResult.Pending;
        LateMinutes = expectedStartAtUtc is DateTimeOffset expected && instant > expected
            ? Math.Max(0, (int)Math.Ceiling((instant - expected).TotalMinutes))
            : 0;
        TouchAndUpdate();
    }

    public void CheckOut(DateTimeOffset instant, DateTimeOffset? expectedEndAtUtc = null)
    {
        if (CheckInAtUtc is null)
            throw new DomainRuleException("CHECK_OUT_WITHOUT_CHECK_IN", "Không thể check-out khi chưa check-in.");
        if (instant <= CheckInAtUtc)
            throw new DomainRuleException("INVALID_ATTENDANCE_TIME", "Giờ ra phải sau giờ vào.");
        CheckOutAtUtc = instant;
        State = AttendanceRecordState.CheckedOut;
        DayResult = AttendanceDayResult.Present;
        EarlyLeaveMinutes = expectedEndAtUtc is DateTimeOffset expected && instant < expected
            ? Math.Max(0, (int)Math.Ceiling((expected - instant).TotalMinutes))
            : 0;
        TouchAndUpdate();
    }

    public void Adjust(DateTimeOffset? checkIn, DateTimeOffset? checkOut)
    {
        if (checkIn is not null && checkOut is not null && checkOut <= checkIn)
            throw new DomainRuleException("INVALID_ATTENDANCE_TIME", "Giờ ra phải sau giờ vào.");
        CheckInAtUtc = checkIn;
        CheckOutAtUtc = checkOut;
        State = AttendanceRecordState.Adjusted;
        DayResult = AttendanceDayResult.Adjusted;
        TouchAndUpdate();
    }

    public void MarkExceptionPending()
    {
        if (CheckInAtUtc is null || CheckOutAtUtc is not null || State != AttendanceRecordState.CheckedIn)
            throw new DomainRuleException("ATTENDANCE_RECORD_NOT_MISSING_CHECKOUT", "Bản ghi không còn thiếu giờ ra.");
        if (DayResult == AttendanceDayResult.ExceptionPending) return;
        DayResult = AttendanceDayResult.ExceptionPending;
        TouchAndUpdate();
    }

    public void MarkMissingAttendance()
    {
        if (CheckOutAtUtc is not null || State is AttendanceRecordState.CheckedOut or AttendanceRecordState.Adjusted)
            throw new DomainRuleException("ATTENDANCE_RECORD_NOT_MISSING_CHECKOUT", "Bản ghi không còn thiếu giờ ra.");
        if (State == AttendanceRecordState.MissingAttendance && DayResult == AttendanceDayResult.MissingAttendance) return;
        State = AttendanceRecordState.MissingAttendance;
        DayResult = AttendanceDayResult.MissingAttendance;
        TouchAndUpdate();
    }

    private void TouchAndUpdate()
    {
        Touch();
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string ValidateSource(string value) =>
        value is "Browser" or "System" or "SimulatedWifi" or "SimulatedGps" or "SimulatedQr"
            ? value
            : throw new DomainRuleException("INVALID_SOURCE_TYPE", "Nguồn chấm công không hợp lệ.");
}

public sealed class AttendancePunch : Entity
{
    private AttendancePunch() { }

    public AttendancePunch(
        Guid id, Guid attendanceRecordId, Guid employeeId,
        string action, DateTimeOffset occurredAtUtc, string sourceType,
        Guid verificationSessionId)
    {
        Id = id;
        AttendanceRecordId = attendanceRecordId;
        EmployeeId = employeeId;
        Action = action is "CheckIn" or "CheckOut"
            ? action
            : throw new DomainRuleException("INVALID_ATTENDANCE_ACTION", "Action chấm công không hợp lệ.");
        OccurredAtUtc = occurredAtUtc;
        SourceType = sourceType;
        VerificationSessionId = verificationSessionId;
    }

    public Guid AttendanceRecordId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string SourceType { get; private set; } = string.Empty;
    public Guid VerificationSessionId { get; private set; }
}

public sealed class AttendanceException : VersionedEntity
{
    private AttendanceException() { }

    public AttendanceException(Guid id, Guid attendanceRecordId, Guid appliedWorkflowVersionId, string exceptionType, DateTimeOffset? dueAtUtc = null)
    {
        Id = id;
        AttendanceRecordId = attendanceRecordId;
        AppliedWorkflowVersionId = appliedWorkflowVersionId == Guid.Empty
            ? throw new DomainRuleException("WORKFLOW_REQUIRED", "Chưa xác định được Workflow xử lý ngoại lệ.")
            : appliedWorkflowVersionId;
        ExceptionType = string.IsNullOrWhiteSpace(exceptionType)
            ? throw new DomainRuleException("INVALID_EXCEPTION_TYPE", "Loại ngoại lệ không hợp lệ.")
            : exceptionType.Trim();
        ReviewState = AttendanceExceptionState.Open;
        DueAtUtc = dueAtUtc ?? DateTimeOffset.UtcNow.AddHours(24);
    }
    public Guid AttendanceRecordId { get; private set; }
    public Guid AppliedWorkflowVersionId { get; private set; }
    public string ExceptionType { get; private set; } = string.Empty;
    public string? Explanation { get; private set; }
    public AttendanceExceptionState ReviewState { get; private set; }
    public DateTimeOffset DueAtUtc { get; private set; }

    public void Explain(string explanation)
    {
        if (ReviewState is not (AttendanceExceptionState.Open or AttendanceExceptionState.Returned))
            throw new DomainRuleException("INVALID_EXCEPTION_STATE", "Ngoại lệ không còn ở trạng thái chờ giải trình.");
        if (string.IsNullOrWhiteSpace(explanation))
            throw new DomainRuleException("EXPLANATION_REQUIRED", "Phải nhập nội dung giải trình.");
        Explanation = explanation.Trim();
        ReviewState = AttendanceExceptionState.EmployeeSubmitted;
        Touch();
    }

    public void ManagerDecide(bool confirm)
    {
        if (ReviewState != AttendanceExceptionState.Explained)
            throw new DomainRuleException("INVALID_EXCEPTION_STATE", "Ngoại lệ chưa sẵn sàng để quản lý xem xét.");
        ReviewState = confirm
            ? AttendanceExceptionState.ManagerConfirmed
            : AttendanceExceptionState.Returned;
        Touch();
    }

    public void HrResolve()
    {
        if (ReviewState != AttendanceExceptionState.ManagerConfirmed)
            throw new DomainRuleException("INVALID_EXCEPTION_STATE", "Exception is not manager-confirmed.");
        ReviewState = AttendanceExceptionState.HRResolved;
        Touch();
    }

    public void HrReject()
    {
        if (ReviewState is not (AttendanceExceptionState.EmployeeSubmitted or AttendanceExceptionState.ManagerConfirmed))
            throw new DomainRuleException("INVALID_EXCEPTION_STATE", "Exception is not ready for HR rejection.");
        ReviewState = AttendanceExceptionState.HRRejected;
        Touch();
    }

    public void Expire(DateTimeOffset now)
    {
        if (now < DueAtUtc || ReviewState is not (AttendanceExceptionState.Open or AttendanceExceptionState.EmployeeSubmitted or AttendanceExceptionState.Returned))
            return;
        ReviewState = AttendanceExceptionState.Expired;
        Touch();
    }
}

public sealed class AttendanceAdjustment : Entity
{
    private AttendanceAdjustment() { }

    public AttendanceAdjustment(
        Guid id, Guid attendanceRecordId,
        DateTimeOffset? previousCheckIn, DateTimeOffset? previousCheckOut,
        DateTimeOffset? correctedCheckIn, DateTimeOffset? correctedCheckOut,
        string reason, long actorContextRevision, DateTimeOffset createdAtUtc,
        Guid activityHistoryId)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainRuleException("REASON_REQUIRED", "Phải có lý do điều chỉnh.");
        Id = id;
        AttendanceRecordId = attendanceRecordId;
        PreviousCheckInAtUtc = previousCheckIn;
        PreviousCheckOutAtUtc = previousCheckOut;
        CorrectedCheckInAtUtc = correctedCheckIn;
        CorrectedCheckOutAtUtc = correctedCheckOut;
        Reason = reason.Trim();
        ActorContextRevision = actorContextRevision;
        CreatedAtUtc = createdAtUtc;
        ActivityHistoryId = activityHistoryId;
    }
    public Guid AttendanceRecordId { get; private set; }
    public DateTimeOffset? PreviousCheckInAtUtc { get; private set; }
    public DateTimeOffset? PreviousCheckOutAtUtc { get; private set; }
    public DateTimeOffset? CorrectedCheckInAtUtc { get; private set; }
    public DateTimeOffset? CorrectedCheckOutAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public long ActorContextRevision { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid ActivityHistoryId { get; private set; }
}

public sealed class AttendanceExceptionDecision : Entity
{
    private AttendanceExceptionDecision() { }

    public AttendanceExceptionDecision(
        Guid id, Guid exceptionId, long actorContextRevision, string action,
        string? comment, DateTimeOffset decidedAtUtc, Guid activityHistoryId)
    {
        Id = id;
        AttendanceExceptionId = exceptionId;
        ActorContextRevision = actorContextRevision;
        Action = action;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        DecidedAtUtc = decidedAtUtc;
        ActivityHistoryId = activityHistoryId;
    }

    public Guid AttendanceExceptionId { get; private set; }
    public long ActorContextRevision { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? Comment { get; private set; }
    public DateTimeOffset DecidedAtUtc { get; private set; }
    public Guid ActivityHistoryId { get; private set; }
}

public sealed class AttendanceVerificationSession : VersionedEntity
{
    private AttendanceVerificationSession() { }

    public AttendanceVerificationSession(
        Guid id, Guid employeeId, string action, string qrTokenHash,
        DateTimeOffset createdAtUtc, DateTimeOffset expiresAtUtc)
    {
        if (action is not ("CheckIn" or "CheckOut"))
            throw new DomainRuleException("INVALID_ATTENDANCE_ACTION", "Hành động chấm công không hợp lệ.");
        Id = id;
        EmployeeId = employeeId;
        Action = action;
        QrTokenHash = qrTokenHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        CurrentStep = VerificationStep.Wifi;
    }

    public Guid EmployeeId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public VerificationStep CurrentStep { get; private set; }
    public string QrTokenHash { get; private set; } = string.Empty;
    public string? VerifiedNetworkReference { get; private set; }
    public DateTimeOffset? WifiVerifiedAtUtc { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public int? DistanceMeters { get; private set; }
    public decimal? GpsAccuracyMeters { get; private set; }
    public DateTimeOffset? GpsVerifiedAtUtc { get; private set; }
    public DateTimeOffset? QrVerifiedAtUtc { get; private set; }
    public string? FaceProviderReference { get; private set; }
    public decimal? FaceMatchScore { get; private set; }
    public decimal? FaceLivenessScore { get; private set; }
    public decimal? FaceDecisionThreshold { get; private set; }
    public string? FaceProviderVersion { get; private set; }
    public DateTimeOffset? FaceVerifiedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public void VerifyWifi(string networkReference, DateTimeOffset now)
    {
        Require(VerificationStep.Wifi, now);
        VerifiedNetworkReference = networkReference;
        WifiVerifiedAtUtc = now;
        CurrentStep = VerificationStep.Gps;
        Touch();
    }

    public void VerifyGps(decimal latitude, decimal longitude, int distanceMeters, decimal accuracyMeters, DateTimeOffset now)
    {
        Require(VerificationStep.Gps, now);
        Latitude = latitude;
        Longitude = longitude;
        DistanceMeters = distanceMeters;
        GpsAccuracyMeters = accuracyMeters;
        GpsVerifiedAtUtc = now;
        CurrentStep = VerificationStep.Face;
        Touch();
    }

    public void VerifyQr(DateTimeOffset now)
    {
        Require(VerificationStep.Qr, now);
        QrVerifiedAtUtc = now;
        CurrentStep = VerificationStep.Face;
        Touch();
    }

    public void VerifyFace(
        string providerReference,
        decimal? matchScore,
        decimal? livenessScore,
        decimal? decisionThreshold,
        string? providerVersion,
        DateTimeOffset now)
    {
        Require(VerificationStep.Face, now);
        FaceProviderReference = providerReference;
        FaceMatchScore = matchScore;
        FaceLivenessScore = livenessScore;
        FaceDecisionThreshold = decisionThreshold;
        FaceProviderVersion = providerVersion;
        FaceVerifiedAtUtc = now;
        CurrentStep = VerificationStep.ReadyToCommit;
        Touch();
    }

    public void Complete(DateTimeOffset now)
    {
        Require(VerificationStep.ReadyToCommit, now);
        CurrentStep = VerificationStep.Completed;
        CompletedAtUtc = now;
        Touch();
    }

    private void Require(VerificationStep expected, DateTimeOffset now)
    {
        if (now > ExpiresAtUtc)
            throw new DomainRuleException("VERIFICATION_SESSION_EXPIRED", "Phiên xác minh đã hết hạn.");
        if (CurrentStep != expected)
            throw new DomainRuleException("VERIFICATION_STEP_OUT_OF_ORDER", "Bước xác minh không đúng thứ tự.");
    }
}
