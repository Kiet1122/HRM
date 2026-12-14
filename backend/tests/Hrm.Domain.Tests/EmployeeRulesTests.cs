using Hrm.Domain.Employees;
using Hrm.Domain.Common;
using Hrm.Domain.Access;

namespace Hrm.Domain.Tests;

public sealed class EmployeeRulesTests
{
    [Fact]
    public void Face_enrollment_is_one_time_and_cannot_be_overwritten()
    {
        var identity = new FictionalIdentity(Guid.NewGuid(), "NV-001", Guid.NewGuid());
        var enrolledAt = DateTimeOffset.UtcNow;

        identity.EnrollFace("provider-reference-v1", enrolledAt);

        Assert.Equal("provider-reference-v1", identity.FaceEnrollmentReference);
        Assert.Equal(enrolledAt, identity.FaceEnrolledAtUtc);
        Assert.Equal(2, identity.Version);
        var exception = Assert.Throws<DomainRuleException>(() =>
            identity.EnrollFace("provider-reference-v2", enrolledAt.AddMinutes(1)));

        Assert.Equal("FACE_ALREADY_ENROLLED", exception.Code);
        Assert.Equal("provider-reference-v1", identity.FaceEnrollmentReference);
        Assert.Equal(enrolledAt, identity.FaceEnrolledAtUtc);
        Assert.Equal(2, identity.Version);
    }

    [Fact]
    public void Simulated_face_enrollment_can_only_be_upgraded_to_real_once()
    {
        var identity = new FictionalIdentity(Guid.NewGuid(), "NV-001", Guid.NewGuid());
        var enrolledAt = DateTimeOffset.UtcNow;
        identity.EnrollFace("dev-face:legacy", enrolledAt);

        identity.UpgradeSimulatedFaceEnrollment("face-v1-real-embedding", enrolledAt.AddMinutes(1));

        Assert.Equal("face-v1-real-embedding", identity.FaceEnrollmentReference);
        Assert.Equal(enrolledAt.AddMinutes(1), identity.FaceEnrolledAtUtc);
        Assert.Throws<DomainRuleException>(() =>
            identity.UpgradeSimulatedFaceEnrollment("face-v1-replacement", enrolledAt.AddMinutes(2)));
        Assert.Throws<DomainRuleException>(() =>
            identity.EnrollFace("face-v1-replacement", enrolledAt.AddMinutes(2)));
    }

    [Fact]
    public void Fixed_field_update_increments_concurrency_version()
    {
        var employee = new EmployeeRecord(
            Guid.NewGuid(), "NV-001", "Minh Trần", "Kỹ sư", "FullTime",
            new DateOnly(2025, 1, 1), "Active", Guid.NewGuid());

        employee.UpdateFixedFields(
            "Minh", "Minh Trần", "minh@example.invalid", null, "Kỹ sư cao cấp",
            "FullTime", "Hà Nội", new DateOnly(2025, 1, 1), "Active");

        Assert.Equal(2, employee.Version);
        Assert.Equal("Kỹ sư cao cấp", employee.JobTitle);
    }

    [Fact]
    public void Deactivation_requires_date_and_reason_and_preserves_history_fields()
    {
        var employee = new EmployeeRecord(
            Guid.NewGuid(), "NV-002", "Lan Phạm", "Chuyên viên", "FullTime",
            new DateOnly(2025, 1, 1), "Active", Guid.NewGuid());

        employee.Deactivate(new DateOnly(2026, 8, 8), "Nghỉ việc");

        Assert.Equal("Inactive", employee.EmploymentStatus);
        Assert.Equal(new DateOnly(2026, 8, 8), employee.EmploymentEndDate);
        Assert.Equal("Nghỉ việc", employee.InactiveReason);
        Assert.Throws<DomainRuleException>(() =>
            employee.Deactivate(new DateOnly(2026, 8, 8), ""));
    }

    [Fact]
    public void Position_assignment_closes_previous_assignment_without_deleting_history()
    {
        var employeeId = Guid.NewGuid();
        var first = new EmployeePositionAssignment(
            Guid.NewGuid(), employeeId, Guid.NewGuid(),
            new DateOnly(2025, 1, 1), "Bổ nhiệm ban đầu");
        var secondStart = new DateOnly(2026, 8, 1);

        first.Close(secondStart.AddDays(-1));

        Assert.Equal(new DateOnly(2026, 7, 31), first.EffectiveTo);
        Assert.Equal(employeeId, first.EmployeeId);
    }

    [Fact]
    public void Ethnicity_must_be_from_the_controlled_catalog()
    {
        var employee = new EmployeeRecord(
            Guid.NewGuid(), "NV-003", "Huy Nguyen", "Chuyen vien", "FullTime",
            new DateOnly(2025, 1, 1), "Active", Guid.NewGuid());

        employee.UpdateFixedFields(
            "Huy", "Huy Nguyen", "huy@example.invalid", null, "Chuyen vien",
            "FullTime", "Ha Noi", new DateOnly(2025, 1, 1), "Active",
            ethnicity: "Kinh");

        Assert.Equal("Kinh", employee.Ethnicity);
        Assert.Throws<DomainRuleException>(() =>
            employee.UpdateFixedFields(
                "Huy", "Huy Nguyen", "huy@example.invalid", null, "Chuyen vien",
                "FullTime", "Ha Noi", new DateOnly(2025, 1, 1), "Active",
                ethnicity: "Martian"));
    }
}
