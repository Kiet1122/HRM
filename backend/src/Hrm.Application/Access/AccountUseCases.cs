using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using System.Security.Cryptography;

namespace Hrm.Application.Access;

public sealed record AccountListItem(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNumber,
    string EmployeeName,
    string UserName,
    bool IsActive,
    bool IsLocked,
    bool MustChangePassword,
    long Version,
    DateTimeOffset? LastLoginAtUtc);

public sealed record AccountProvisionCandidate(Guid EmployeeId, string EmployeeNumber, string EmployeeName);

public sealed class AccountUseCases(
    IHrmDbContext db,
    MutationSupport mutations)
{
    public IReadOnlyList<AccountListItem> List(int take = 200, string? search = null, string? status = null) =>
        (from identity in db.Identities
         join employee in db.Employees on identity.EmployeeId equals employee.Id
         where identity.EmployeeId != null && identity.UserName != null
         where string.IsNullOrWhiteSpace(search)
             || employee.EmployeeNumber.Contains(search.Trim())
             || employee.DisplayName.Contains(search.Trim())
             || identity.UserName!.Contains(search.Trim())
         where string.IsNullOrWhiteSpace(status) || status == "all"
             || (status == "active" && identity.IsActive && !identity.IsLocked)
             || (status == "locked" && identity.IsLocked)
             || (status == "inactive" && !identity.IsActive)
             || (status == "must-change" && identity.MustChangePassword)
         orderby employee.EmployeeNumber
         select new AccountListItem(
             identity.Id,
             employee.Id,
             employee.EmployeeNumber,
             employee.DisplayName,
             identity.UserName!,
             identity.IsActive,
             identity.IsLocked,
             identity.MustChangePassword,
             identity.Version,
             identity.LastLoginAtUtc))
        .Take(Math.Clamp(take, 1, 500))
        .ToList();

    public IReadOnlyList<AccountProvisionCandidate> ProvisionCandidates(int take = 200) =>
        (from employee in db.Employees
         where employee.EmploymentStatus == "Active"
             && !db.Identities.Any(identity => identity.EmployeeId == employee.Id && identity.UserName != null)
         orderby employee.EmployeeNumber
         select new AccountProvisionCandidate(employee.Id, employee.EmployeeNumber, employee.DisplayName))
        .Take(Math.Clamp(take, 1, 500))
        .ToList();

    public async Task<(AccountListItem Account, MutationReceipt Receipt)> ProvisionAsync(
        Guid employeeId,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("account.provision", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayAccount = Get(replayId);
            return (replayAccount, MutationSupport.ReplayReceipt(replay, replayAccount.Version));
        }

        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == employeeId));
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Chỉ được cấp tài khoản cho nhân viên Active.");
        if (db.Identities.Any(item => item.EmployeeId == employeeId && item.UserName != null))
            throw new UseCaseException(FailureKind.Conflict, "ACCOUNT_ALREADY_LINKED", "Nhân viên đã có tài khoản.");
        if (db.Identities.Any(item => item.UserName == employee.EmployeeNumber))
            throw new UseCaseException(FailureKind.Conflict, "ACCOUNT_USERNAME_DUPLICATE", "Mã nhân viên đã được dùng làm username.");

        var identity = db.Identities.SingleOrDefault(item => item.EmployeeId == employeeId)
            ?? new FictionalIdentity(Guid.NewGuid(), employee.DisplayName, employeeId);
        var isNewIdentity = identity.UserName is null;
        identity.Provision(employeeId, employee.EmployeeNumber, employee.EmployeeNumber);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            if (isNewIdentity)
                db.Add(identity);
            var receipt = mutations.RecordCommit(
                "account.provision",
                "CAP-REQ-001",
                nameof(FictionalIdentity),
                identity.Id,
                identity.Version,
                "Provisioned",
                envelope,
                ["accounts", $"employee:{employeeId}"],
                "Cấp tài khoản ban đầu theo mã nhân viên");
            await Task.CompletedTask;
            return (ToResult(identity, employee), receipt);
        }, cancellationToken);
    }

    public async Task<(AccountListItem Account, MutationReceipt Receipt)> LockAsync(
        Guid identityId,
        string reason,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        await ChangeLockAsync(identityId, reason, envelope, true, cancellationToken);

    public async Task<(AccountListItem Account, MutationReceipt Receipt)> UnlockAsync(
        Guid identityId,
        string reason,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        await ChangeLockAsync(identityId, reason, envelope, false, cancellationToken);

    public async Task<(AccountListItem Account, string? TemporaryPassword, MutationReceipt Receipt)> ResetPasswordAsync(
        Guid identityId,
        string reason,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("account.reset-password", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (Get(replayId), null, MutationSupport.ReplayReceipt(replay, 0));

        var identity = Guard.Available(db.Identities.SingleOrDefault(item => item.Id == identityId));
        if (identity.EmployeeId is not Guid employeeId)
            throw new UseCaseException(FailureKind.Conflict, "ACCOUNT_EMPLOYEE_REQUIRED", "Tài khoản chưa liên kết nhân viên.");
        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == employeeId));
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Không thể đặt lại mật khẩu cho nhân viên không hoạt động.");
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, identity.Version);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "Nhập lý do đặt lại mật khẩu (tối đa 500 ký tự).");

        var temporaryPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        identity.ResetPassword(temporaryPassword, DateTimeOffset.UtcNow);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "account.reset-password", "CAP-REQ-001", nameof(FictionalIdentity),
                identity.Id, identity.Version, "PasswordReset", envelope,
                ["accounts", $"employee:{employeeId}"], reason.Trim());
            await Task.CompletedTask;
            return (ToResult(identity, employee), temporaryPassword, receipt);
        }, cancellationToken);
    }

    public AccountListItem Get(Guid identityId)
    {
        var item = (from identity in db.Identities
                    join employee in db.Employees on identity.EmployeeId equals employee.Id
                    where identity.Id == identityId
                    select new { identity, employee }).SingleOrDefault();
        return item is null ? throw new UseCaseException(FailureKind.Unavailable, "ACCOUNT_NOT_FOUND", "Không tìm thấy tài khoản.") : ToResult(item.identity, item.employee);
    }

    private async Task<(AccountListItem Account, MutationReceipt Receipt)> ChangeLockAsync(
        Guid identityId,
        string reason,
        CommandEnvelope envelope,
        bool shouldLock,
        CancellationToken cancellationToken)
    {
        var operation = shouldLock ? "account.lock" : "account.unlock";
        var replay = mutations.FindReplay(operation, envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (Get(replayId), MutationSupport.ReplayReceipt(replay, 0));

        var identity = Guard.Available(db.Identities.SingleOrDefault(item => item.Id == identityId));
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, identity.Version);
        var employee = Guard.Available(db.Employees.SingleOrDefault(item => item.Id == identity.EmployeeId));
        if (!shouldLock && employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Không thể mở khóa tài khoản của nhân viên Inactive.");
        if (shouldLock && identity.IsLocked)
            throw new UseCaseException(FailureKind.Conflict, "ACCOUNT_ALREADY_LOCKED", "Tài khoản đã bị khóa.");
        if (!shouldLock && !identity.IsLocked)
            throw new UseCaseException(FailureKind.Conflict, "ACCOUNT_ALREADY_UNLOCKED", "Tài khoản đang hoạt động.");

        if (shouldLock)
            identity.Lock(reason, DateTimeOffset.UtcNow);
        else
            identity.Unlock(reason, DateTimeOffset.UtcNow);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                operation,
                "CAP-REQ-001",
                nameof(FictionalIdentity),
                identity.Id,
                identity.Version,
                shouldLock ? "Locked" : "Unlocked",
                envelope,
                ["accounts", $"employee:{employee.Id}"],
                reason);
            await Task.CompletedTask;
            return (ToResult(identity, employee), receipt);
        }, cancellationToken);
    }

    private static AccountListItem ToResult(FictionalIdentity identity, Hrm.Domain.Employees.EmployeeRecord employee) =>
        new(
            identity.Id,
            employee.Id,
            employee.EmployeeNumber,
            employee.DisplayName,
            identity.UserName ?? employee.EmployeeNumber,
            identity.IsActive,
            identity.IsLocked,
            identity.MustChangePassword,
            identity.Version,
            identity.LastLoginAtUtc);
}
