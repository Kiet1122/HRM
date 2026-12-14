using Hrm.Domain.Common;
using System.Security.Cryptography;

namespace Hrm.Domain.Access;

  public enum ActorType { Employee, Manager, HR, Director, Admin }
public enum LifecycleStatus { Draft, Validated, Active, Inactive }

public sealed class FictionalIdentity : VersionedEntity
{
    private FictionalIdentity() { }

    public FictionalIdentity(Guid id, string displayReference, Guid? employeeId)
    {
        Id = id;
        DisplayReference = Required(displayReference, nameof(displayReference), 120);
        EmployeeId = employeeId;
        IsActive = true;
    }

    public string DisplayReference { get; private set; } = string.Empty;
    public Guid? EmployeeId { get; private set; }
    public bool IsActive { get; private set; }
    public string? UserName { get; private set; }
    public string? PasswordHash { get; private set; }
    public bool MustChangePassword { get; private set; }
    public bool IsLocked { get; private set; }
    public DateTimeOffset? LockedAtUtc { get; private set; }
    public string? LockedReason { get; private set; }
    public DateTimeOffset? PasswordChangedAtUtc { get; private set; }
    public DateTimeOffset? LastLoginAtUtc { get; private set; }
    public string? FaceEnrollmentReference { get; private set; }
    public DateTimeOffset? FaceEnrolledAtUtc { get; private set; }

    public bool IsProvisioned => EmployeeId is not null && !string.IsNullOrWhiteSpace(UserName);

    public void Provision(Guid employeeId, string userName, string initialPassword)
    {
        EmployeeId = employeeId;
        UserName = Required(userName, nameof(userName), 32);
        PasswordHash = PasswordHashing.Hash(initialPassword);
        MustChangePassword = true;
        IsActive = true;
        IsLocked = false;
        LockedAtUtc = null;
        LockedReason = null;
        Touch();
    }

    public bool VerifyPassword(string password) =>
        !string.IsNullOrWhiteSpace(PasswordHash)
        && PasswordHashing.Verify(password, PasswordHash);

    public void ChangePassword(string currentPassword, string newPassword, DateTimeOffset now)
    {
        if (!VerifyPassword(currentPassword))
            throw new DomainRuleException("INVALID_PASSWORD", "Mật khẩu hiện tại không đúng.");
        PasswordHash = PasswordHashing.Hash(newPassword);
        MustChangePassword = false;
        PasswordChangedAtUtc = now;
        Touch();
    }

    public void ResetPassword(string temporaryPassword, DateTimeOffset now)
    {
        if (!IsActive)
            throw new DomainRuleException("ACCOUNT_INACTIVE", "Không thể đặt lại mật khẩu cho tài khoản không hoạt động.");
        PasswordHash = PasswordHashing.Hash(temporaryPassword);
        MustChangePassword = true;
        PasswordChangedAtUtc = now;
        Touch();
    }

    public void MarkLoggedIn(DateTimeOffset now) => LastLoginAtUtc = now;

    public void EnrollFace(string providerReference, DateTimeOffset now)
    {
        if (!string.IsNullOrWhiteSpace(FaceEnrollmentReference))
            throw new DomainRuleException("FACE_ALREADY_ENROLLED", "Khuôn mặt đã được đăng ký và không thể tự đăng ký lại.");
        FaceEnrollmentReference = Required(providerReference, nameof(providerReference), 160);
        FaceEnrolledAtUtc = now;
        Touch();
    }

    public void UpgradeSimulatedFaceEnrollment(string providerReference, DateTimeOffset now)
    {
        if (FaceEnrollmentReference?.StartsWith("dev-face:", StringComparison.Ordinal) != true)
            throw new DomainRuleException("FACE_ALREADY_ENROLLED", "Đăng ký khuôn mặt thật đã tồn tại và không thể tự thay đổi.");
        FaceEnrollmentReference = Required(providerReference, nameof(providerReference), 160);
        FaceEnrolledAtUtc = now;
        Touch();
    }

    public void Lock(string reason, DateTimeOffset now)
    {
        IsLocked = true;
        LockedAtUtc = now;
        LockedReason = Required(reason, nameof(reason), 500);
        Touch();
    }

    public void Unlock(string reason, DateTimeOffset now)
    {
        IsLocked = false;
        LockedAtUtc = null;
        LockedReason = Required(reason, nameof(reason), 500);
        IsActive = true;
        Touch();
    }

    public void Relink(Guid employeeId)
    {
        EmployeeId = employeeId;
        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        IsLocked = true;
        LockedAtUtc = DateTimeOffset.UtcNow;
        LockedReason = "Tài khoản liên kết nhân viên đã bị vô hiệu hóa.";
        Touch();
    }

    private static string Required(string value, string field, int max) =>
        string.IsNullOrWhiteSpace(value) || value.Length > max
            ? throw new DomainRuleException("INVALID_FIELD", $"{field} không hợp lệ.")
            : value.Trim();
}

public static class PasswordHashing
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string Hash(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new DomainRuleException("INVALID_PASSWORD", "Mật khẩu không được để trống.");
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, KeySize);
        return $"v1.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string encoded)
    {
        try
        {
            var parts = encoded.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations))
                return false;
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public sealed class PermissionCatalogEntry : Entity
{
    private PermissionCatalogEntry() { }

    public PermissionCatalogEntry(
        Guid id, string canonicalCode, string capabilityId, string catalogVersion)
    {
        Id = id;
        CanonicalCode = canonicalCode;
        CapabilityId = capabilityId;
        CatalogVersion = catalogVersion;
        Lifecycle = LifecycleStatus.Active;
    }
    public string CanonicalCode { get; private set; } = string.Empty;
    public LifecycleStatus Lifecycle { get; private set; }
    public string CapabilityId { get; private set; } = string.Empty;
    public string CatalogVersion { get; private set; } = string.Empty;
}

public sealed class PermissionProfile : Entity
{
    private PermissionProfile() { }

    public PermissionProfile(
        Guid id, string code, int profileVersion, ActorType compatibleActor,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        Code = code;
        ProfileVersion = profileVersion;
        CompatibleActor = compatibleActor;
        CreatedAtUtc = createdAtUtc;
        Lifecycle = LifecycleStatus.Active;
    }
    public string Code { get; private set; } = string.Empty;
    public int ProfileVersion { get; private set; }
    public ActorType CompatibleActor { get; private set; }
    public LifecycleStatus Lifecycle { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public ICollection<PermissionProfileEntry> Entries { get; private set; } = [];
}

public sealed class PermissionProfileEntry : Entity
{
    private PermissionProfileEntry() { }

    public PermissionProfileEntry(Guid id, Guid profileId, Guid permissionId)
    {
        Id = id;
        ProfileId = profileId;
        PermissionId = permissionId;
    }
    public Guid ProfileId { get; private set; }
    public Guid PermissionId { get; private set; }
}

public sealed class AccessContextAssignment : Entity
{
    private AccessContextAssignment() { }

    public AccessContextAssignment(
        Guid id, Guid identityId, ActorType actor, Guid profileId,
        Guid organizationNodeId, Guid scopeVersionId, long revision,
        DateTimeOffset validFromUtc)
    {
        Id = id;
        IdentityId = identityId;
        Actor = actor;
        ProfileId = profileId;
        OrganizationNodeId = organizationNodeId;
        ScopeVersionId = scopeVersionId;
        Revision = revision;
        ValidFromUtc = validFromUtc;
    }
    public Guid IdentityId { get; private set; }
    public ActorType Actor { get; private set; }
    public Guid ProfileId { get; private set; }
    public Guid OrganizationNodeId { get; private set; }
    public Guid ScopeVersionId { get; private set; }
    public long Revision { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset ValidFromUtc { get; private set; }
    public DateTimeOffset? ValidToUtc { get; private set; }

    public void Activate()
    {
        if (IsActive)
            return;
        IsActive = true;
    }

    public void Supersede(DateTimeOffset instant)
    {
        IsActive = false;
        ValidToUtc = instant;
    }
}
