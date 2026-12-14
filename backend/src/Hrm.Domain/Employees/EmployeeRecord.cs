using Hrm.Domain.Common;

namespace Hrm.Domain.Employees;

public sealed class EmployeeRecord : VersionedEntity
{
    private EmployeeRecord() { }

    public EmployeeRecord(
        Guid id, string employeeNumber, string displayName, string jobTitle,
        string employmentType, DateOnly startDate, string status, Guid organizationNodeId,
        DateOnly? dateOfBirth = null, string? gender = null, string? ethnicity = null)
    {
        Id = id;
        EmployeeNumber = Required(employeeNumber, nameof(employeeNumber), 32);
        DisplayName = Required(displayName, nameof(displayName), 160);
        PreferredName = DisplayName;
        JobTitle = Required(jobTitle, nameof(jobTitle), 160);
        EmploymentType = Required(employmentType, nameof(employmentType), 40);
        EmploymentStartDate = startDate;
        EmploymentStatus = NormalizeStatus(status);
        OrganizationNodeId = organizationNodeId;
        DateOfBirth = dateOfBirth;
        Gender = Optional(gender, 32);
        Ethnicity = NormalizeEthnicity(ethnicity);
        CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        CreatedBy = UpdatedBy = "system";
    }

    public string EmployeeNumber { get; private set; } = string.Empty;
    public string PreferredName { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? WorkEmail { get; private set; }
    public string? WorkPhone { get; private set; }
    public string? PersonalEmail { get; private set; }
    public string? PersonalPhone { get; private set; }
    public string? ProfileImageUrl { get; private set; }
    public string JobTitle { get; private set; } = string.Empty;
    public string EmploymentType { get; private set; } = string.Empty;
    public string? WorkLocation { get; private set; }
    public DateOnly EmploymentStartDate { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }
    public string? Ethnicity { get; private set; }
    public string EmploymentStatus { get; private set; } = string.Empty;
    public Guid OrganizationNodeId { get; private set; }
    public DateOnly? EmploymentEndDate { get; private set; }
    public string? InactiveReason { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = "system";
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = "system";

    public void UpdateFixedFields(
        string preferredName, string displayName, string? workEmail, string? workPhone,
        string jobTitle, string employmentType, string? workLocation,
        DateOnly employmentStartDate, string employmentStatus,
        DateOnly? dateOfBirth = null, string? gender = null, Guid? organizationNodeId = null, string? profileImageUrl = null,
        string? ethnicity = null, string? personalEmail = null, string? personalPhone = null)
    {
        PreferredName = Required(preferredName, nameof(preferredName), 120);
        DisplayName = Required(displayName, nameof(displayName), 160);
        WorkEmail = Optional(workEmail, 254);
        WorkPhone = Optional(workPhone, 32);
        PersonalEmail = NormalizeEmail(personalEmail, nameof(personalEmail));
        PersonalPhone = Optional(personalPhone, 32);
        JobTitle = Required(jobTitle, nameof(jobTitle), 160);
        EmploymentType = Required(employmentType, nameof(employmentType), 40);
        WorkLocation = Optional(workLocation, 160);
        EmploymentStartDate = employmentStartDate;
        DateOfBirth = dateOfBirth;
        Gender = Optional(gender, 32);
        Ethnicity = NormalizeEthnicity(ethnicity);
        ProfileImageUrl = NormalizeAvatarReference(profileImageUrl);
        OrganizationNodeId = organizationNodeId ?? OrganizationNodeId;
        EmploymentStatus = NormalizeStatus(employmentStatus);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Deactivate(DateOnly endDate, string reason)
    {
        if (endDate < EmploymentStartDate)
            throw new DomainRuleException("INVALID_END_DATE", "Ngày ngừng hoạt động không được trước ngày bắt đầu làm việc.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new DomainRuleException("REASON_REQUIRED", "Phải nhập lý do ngừng hoạt động hợp lệ.");

        EmploymentStatus = "Inactive";
        EmploymentEndDate = endDate;
        InactiveReason = reason.Trim();
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Reactivate()
    {
        EmploymentStatus = "Active";
        EmploymentEndDate = null;
        InactiveReason = null;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    public void ApplyPositionProjection(string jobTitle)
    {
        JobTitle = Required(jobTitle, nameof(jobTitle), 160);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    public void ApplyOrganizationProjection(Guid organizationNodeId)
    {
        OrganizationNodeId = organizationNodeId;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
    private static string? Optional(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null :
        value.Length > max ? throw new DomainRuleException("INVALID_FIELD", "Giá trị quá dài.") :
        value.Trim();

    private static string? NormalizeEmail(string? value, string field)
    {
        var normalized = Optional(value, 254);
        if (normalized is not null && (!normalized.Contains('@') || normalized.StartsWith('@') || normalized.EndsWith('@')))
            throw new DomainRuleException("INVALID_EMAIL", $"{field} không hợp lệ.");
        return normalized;
    }

    private static string? NormalizeEthnicity(string? value)
    {
        var normalized = Optional(value, 64);
        if (normalized is null) return null;
        var allowed = new[] { "Kinh", "Tày", "Thái", "Mường", "Khmer", "Hoa", "Nùng", "H'Mông", "Dao", "Ê Đê", "Gia Rai", "Chăm", "Ba Na", "Sán Dìu", "Khác" };
        if (!allowed.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            throw new DomainRuleException("INVALID_ETHNICITY", "Dân tộc không thuộc danh mục được phép.");
        return allowed.First(item => string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static string? NormalizeAvatarReference(string? value)
    {
        var reference = Optional(value, 2048);
        if (reference is not null && reference.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            throw new DomainRuleException("INVALID_AVATAR_REFERENCE", "Ảnh hồ sơ chỉ nhận tham chiếu URL, không nhận dữ liệu ảnh nhúng.");
        return reference;
    }

    private static string NormalizeStatus(string value)
    {
        var normalized = Required(value, nameof(value), 32);
        return normalized switch
        {
            "Active" => "Active",
            "Inactive" => "Inactive",
            _ => throw new DomainRuleException("INVALID_EMPLOYMENT_STATUS", "Trạng thái nhân viên chỉ gồm Active hoặc Inactive.")
        };
    }
}
