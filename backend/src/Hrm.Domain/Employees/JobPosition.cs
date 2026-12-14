using Hrm.Domain.Common;

namespace Hrm.Domain.Employees;

public sealed class JobPosition : VersionedEntity
{
    private JobPosition() { }
    public JobPosition(Guid id, string code, string name, string? description)
    {
        Id=id;
        Code=Required(code,40).ToUpperInvariant();
        Name=Required(name,160);
        Description=Optional(description,1000);
        IsActive=true;
        CreatedAtUtc = UpdatedAtUtc = DateTimeOffset.UtcNow;
        CreatedBy = UpdatedBy = "system";
    }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedBy { get; private set; } = "system";
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string UpdatedBy { get; private set; } = "system";
    public void Update(string name, string? description)
    {
        Name = Required(name, 160);
        Description = Optional(description, 1000);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }
    public void Inactivate()
    {
        if (!IsActive)
            throw new DomainRuleException("JOB_POSITION_ALREADY_INACTIVE", "Chức vụ đã ngừng áp dụng.");
        IsActive = false;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }
    public void Reactivate()
    {
        if (IsActive)
            throw new DomainRuleException("JOB_POSITION_ALREADY_ACTIVE", "Chức vụ đã đang áp dụng.");
        IsActive = true;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        Touch();
    }
    private static string Required(string value,int max)=>string.IsNullOrWhiteSpace(value)||value.Length>max?throw new DomainRuleException("INVALID_FIELD","Giá trị chức vụ không hợp lệ."):value.Trim();
    private static string? Optional(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null :
        value.Trim().Length > max ? throw new DomainRuleException("INVALID_FIELD", "Mô tả chức vụ không hợp lệ.") :
        value.Trim();
}
