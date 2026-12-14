using Hrm.Application.Abstractions;
using Hrm.Application.Common;
using Hrm.Domain.Employees;

namespace Hrm.Application.Employees;

public sealed record JobPositionResult(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    long Version,
    int EmployeeCount);

public sealed record CreateJobPositionCommand(string Code, string Name, string? Description);
public sealed record UpdateJobPositionCommand(string Name, string? Description);
public sealed record JobPositionLifecycleCommand(string Reason);

public sealed class JobPositionUseCases(
    IHrmDbContext db,
    MutationSupport mutations)
{
    public IReadOnlyList<JobPositionResult> List(string? search = null, bool? active = null)
    {
        var query = db.JobPositions.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item =>
                item.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        if (active is bool status)
            query = query.Where(item => item.IsActive == status);

        var assignments = db.PositionAssignments
            .Where(item => item.EffectiveTo == null)
            .GroupBy(item => item.JobPositionId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionary(item => item.Key, item => item.Count);
        return query.OrderBy(item => item.Name)
            .Select(item => ToResult(item, assignments.GetValueOrDefault(item.Id)))
            .ToList();
    }

    public JobPositionResult Get(Guid id) =>
        ToResult(Guard.Available(db.JobPositions.SingleOrDefault(item => item.Id == id)),
            db.PositionAssignments.Count(item => item.JobPositionId == id && item.EffectiveTo == null));

    public async Task<(JobPositionResult Position, MutationReceipt Receipt)> CreateAsync(
        CreateJobPositionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("job-position.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (Get(replayId), MutationSupport.ReplayReceipt(replay, db.JobPositions.Single(item => item.Id == replayId).Version));

        var code = RequiredCode(command.Code);
        var name = RequiredName(command.Name);
        EnsureUnique(code, name, null);
        var position = new JobPosition(Guid.NewGuid(), code, name, command.Description);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(position);
            AddHistory(position, "Created", null);
            var receipt = mutations.RecordCommit(
                "job-position.create", "CAP-REP-001", nameof(JobPosition),
                position.Id, position.Version, "Created", envelope,
                ["job-position-catalog"], null);
            await Task.CompletedTask;
            return (ToResult(position), receipt);
        }, cancellationToken);
    }

    public async Task<(JobPositionResult Position, MutationReceipt Receipt)> UpdateAsync(
        Guid id,
        UpdateJobPositionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("job-position.update", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (Get(replayId), MutationSupport.ReplayReceipt(replay, db.JobPositions.Single(item => item.Id == replayId).Version));

        var position = Guard.Available(db.JobPositions.SingleOrDefault(item => item.Id == id));
        if (envelope.ExpectedVersion is not long expectedVersion)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expectedVersion, position.Version);
        var name = RequiredName(command.Name);
        EnsureUnique(null, name, id);
        var before = System.Text.Json.JsonSerializer.Serialize(new { position.Code, position.Name, position.Description, position.IsActive, position.Version });
        position.Update(name, command.Description);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            AddHistory(position, "Updated", null);
            var receipt = mutations.RecordCommit(
                "job-position.update", "CAP-REP-001", nameof(JobPosition),
                position.Id, position.Version, "Updated", envelope,
                ["job-position-catalog"], null, null, before);
            await Task.CompletedTask;
            return (ToResult(position), receipt);
        }, cancellationToken);
    }

    public Task<(JobPositionResult Position, MutationReceipt Receipt)> InactivateAsync(
        Guid id,
        JobPositionLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, command, envelope, false, cancellationToken);

    public Task<(JobPositionResult Position, MutationReceipt Receipt)> ReactivateAsync(
        Guid id,
        JobPositionLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, command, envelope, true, cancellationToken);

    private async Task<(JobPositionResult Position, MutationReceipt Receipt)> ChangeStatusAsync(
        Guid id,
        JobPositionLifecycleCommand command,
        CommandEnvelope envelope,
        bool activate,
        CancellationToken cancellationToken)
    {
        var operation = activate ? "job-position.reactivate" : "job-position.inactivate";
        var replay = mutations.FindReplay(operation, envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (Get(replayId), MutationSupport.ReplayReceipt(replay, db.JobPositions.Single(item => item.Id == replayId).Version));

        var position = Guard.Available(db.JobPositions.SingleOrDefault(item => item.Id == id));
        if (envelope.ExpectedVersion is not long expectedVersion)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expectedVersion, position.Version);
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "Phải có lý do thay đổi trạng thái.");
        var before = System.Text.Json.JsonSerializer.Serialize(new { position.Code, position.Name, position.Description, position.IsActive, position.Version });
        if (activate) position.Reactivate(); else position.Inactivate();

        return await db.ExecuteInTransactionAsync(async token =>
        {
            AddHistory(position, activate ? "Reactivated" : "Inactivated", command.Reason);
            var receipt = mutations.RecordCommit(
                operation, "CAP-REP-001", nameof(JobPosition),
                position.Id, position.Version, activate ? "Reactivated" : "Inactivated", envelope,
                ["job-position-catalog"], command.Reason, null, before);
            await Task.CompletedTask;
            return (ToResult(position), receipt);
        }, cancellationToken);
    }

    private void AddHistory(JobPosition position, string transition, string? reason) =>
        db.Add(new JobPositionHistory(
            Guid.NewGuid(), position.Id, position.Version, transition,
            position.Code, position.Name, position.Description, position.IsActive,
            reason, DateTimeOffset.UtcNow, mutations.Context.Actor.ToString()));

    private void EnsureUnique(string? code, string name, Guid? ignoredId)
    {
        if (code is not null && db.JobPositions.Any(item => item.Code == code && item.Id != ignoredId))
            throw new UseCaseException(FailureKind.Conflict, "JOB_POSITION_CODE_DUPLICATE", "Mã chức vụ đã tồn tại.");
        if (db.JobPositions.Any(item => item.Name == name && item.Id != ignoredId))
            throw new UseCaseException(FailureKind.Conflict, "JOB_POSITION_NAME_DUPLICATE", "Tên chức vụ đã tồn tại.");
    }

    private static string RequiredCode(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > 40
            ? throw new UseCaseException(FailureKind.Validation, "INVALID_FIELD", "Mã chức vụ không hợp lệ.")
            : value.Trim().ToUpperInvariant();

    private static string RequiredName(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > 160
            ? throw new UseCaseException(FailureKind.Validation, "INVALID_FIELD", "Tên chức vụ không hợp lệ.")
            : value.Trim();

    private static JobPositionResult ToResult(JobPosition position, int employeeCount) =>
        new(position.Id, position.Code, position.Name, position.Description,
            position.IsActive, position.Version, employeeCount);

    private JobPositionResult ToResult(JobPosition position) =>
        ToResult(position, db.PositionAssignments.Count(item =>
            item.JobPositionId == position.Id && item.EffectiveTo == null));
}
