using System.Text.Json;
using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.Organization;

namespace Hrm.Application.Attendance;

public sealed record ShiftVersionInput(
    TimeOnly StartLocalTime,
    TimeOnly EndLocalTime,
    byte EndDayOffset,
    TimeOnly? BreakStartLocalTime,
    byte? BreakStartDayOffset,
    TimeOnly? BreakEndLocalTime,
    byte? BreakEndDayOffset,
    decimal StandardHours,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? ChangeReason);

public sealed record CreateShiftCommand(string Code, string Name, ShiftVersionInput Version);
public sealed record CreateShiftVersionCommand(ShiftVersionInput Version);
public sealed record ShiftLifecycleCommand(string Reason, DateOnly? EffectiveTo = null, DateOnly? EffectiveFrom = null);
public sealed record ShiftScheduleDayInput(int DayOfWeek, ShiftScheduleDayType DayType, Guid? ShiftVersionId);
public sealed record CreateShiftScheduleCommand(
    Guid OrganizationNodeId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? Reason,
    IReadOnlyList<ShiftScheduleDayInput> Days);

public sealed record ShiftVersionResult(
    Guid Id, Guid WorkShiftId, int VersionNumber,
    TimeOnly StartLocalTime, TimeOnly EndLocalTime, byte EndDayOffset,
    TimeOnly? BreakStartLocalTime, byte? BreakStartDayOffset,
    TimeOnly? BreakEndLocalTime, byte? BreakEndDayOffset,
    decimal StandardHours, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    ShiftVersionStatus Status, string? ChangeReason, long Version);

public sealed record ShiftResult(
    Guid Id, string Code, string Name, WorkShiftStatus Status, long Version,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<ShiftVersionResult> Versions);

public sealed record ShiftScheduleDayResult(int DayOfWeek, ShiftScheduleDayType DayType, Guid? ShiftVersionId);
public sealed record ShiftScheduleResult(
    Guid Id, Guid OrganizationNodeId, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    ShiftScheduleStatus Status, string? Reason, long Version,
    IReadOnlyList<ShiftScheduleDayResult> Days);

public sealed class ShiftUseCases(IHrmDbContext db, MutationSupport mutations, ICurrentAccessContext current)
{
    public IReadOnlyList<ShiftResult> ListShifts(string? search = null, WorkShiftStatus? status = null)
    {
        var query = db.WorkShifts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        if (status is not null) query = query.Where(item => item.Status == status);
        return query.OrderBy(item => item.Code).Select(ToResult).ToList();
    }

    public ShiftResult GetShift(Guid id) => ToResult(FindShift(id));

    public IReadOnlyList<ShiftScheduleResult> ListSchedules(Guid? organizationNodeId = null, ShiftScheduleStatus? status = null)
    {
        var query = db.BlockShiftSchedules.AsEnumerable();
        if (organizationNodeId is not null) query = query.Where(item => item.OrganizationNodeId == organizationNodeId);
        if (status is not null) query = query.Where(item => item.Status == status);
        var access = current.GetRequired();
        if (access.Actor == ActorType.Employee && access.EmployeeId is Guid employeeId)
        {
            // Employee schedule visibility is resolved from the same dated rule as
            // attendance, then reduced to that one division only.
            var currentSchedule = Resolve(employeeId, DateOnly.FromDateTime(DateTime.UtcNow));
            query = query.Where(item => item.Id == currentSchedule.Id);
        }
        else
        {
            var allowed = AccessibleScheduleScopeIds();
            if (allowed is not null) query = query.Where(item => allowed.Contains(item.OrganizationNodeId));
        }
        return query.OrderBy(item => item.OrganizationNodeId).ThenByDescending(item => item.EffectiveFrom)
            .Select(ToResult).ToList();
    }

    public ShiftScheduleResult GetSchedule(Guid id)
    {
        var schedule = FindSchedule(id);
        EnsureScheduleVisible(schedule.OrganizationNodeId);
        return ToResult(schedule);
    }

    public async Task<(ShiftResult Shift, MutationReceipt Receipt)> CreateShiftAsync(
        CreateShiftCommand command, CommandEnvelope envelope, CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("shift.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetShift(replayId), MutationSupport.ReplayReceipt(replay, FindShift(replayId).Version));

        var code = RequiredCode(command.Code);
        var name = RequiredName(command.Name);
        EnsureUnique(code, name, null);
        var now = DateTimeOffset.UtcNow;
        var shift = new WorkShift(Guid.NewGuid(), code, name, now);
        var version = CreateVersion(shift.Id, 1, command.Version, now);
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(shift);
            db.Add(version);
            var receipt = mutations.RecordCommit("shift.create", "CAP-REQ-005", nameof(WorkShift), shift.Id,
                shift.Version, "Created", envelope, [$"shift:{shift.Id}"], command.Version.ChangeReason);
            await Task.CompletedTask;
            return receipt;
        }, cancellationToken);
        return (ToResult(shift), receipt);
    }

    public async Task<(ShiftResult Shift, MutationReceipt Receipt)> CreateVersionAsync(
        Guid id, CreateShiftVersionCommand command, CommandEnvelope envelope, CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("shift.version.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetShift(replayId), MutationSupport.ReplayReceipt(replay, FindShift(replayId).Version));
        var shift = FindShift(id);
        RequireExpected(envelope, shift.Version);
        if (shift.Status != WorkShiftStatus.Active)
            throw new UseCaseException(FailureKind.Conflict, "SHIFT_NOT_ACTIVE", "Chỉ ca đang Active mới được tạo phiên bản mới.");
        var versions = db.WorkShiftVersions.Where(item => item.WorkShiftId == id).OrderByDescending(item => item.VersionNumber).ToList();
        var input = command.Version;
        if (versions.Any(item => item.EffectiveFrom == input.EffectiveFrom
            || (item.EffectiveFrom > input.EffectiveFrom && Overlaps(item.EffectiveFrom, item.EffectiveTo, input.EffectiveFrom, input.EffectiveTo))))
            throw new UseCaseException(FailureKind.Conflict, "SHIFT_VERSION_OVERLAP", "Phiên bản ca bị chồng thời gian hiệu lực.");
        var now = DateTimeOffset.UtcNow;
        foreach (var previous in versions.Where(item => item.EffectiveFrom < input.EffectiveFrom
            && (item.EffectiveTo is null || item.EffectiveTo >= input.EffectiveFrom)))
            previous.CloseAt(input.EffectiveFrom.AddDays(-1), now);
        var version = CreateVersion(id, versions.FirstOrDefault()?.VersionNumber + 1 ?? 1, input, now);
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(version);
            var receipt = mutations.RecordCommit("shift.version.create", "CAP-REQ-005", nameof(WorkShift), id,
                shift.Version, "VersionCreated", envelope, [$"shift:{id}", $"shift-version:{version.Id}"], input.ChangeReason);
            await Task.CompletedTask;
            return receipt;
        }, cancellationToken);
        return (ToResult(shift), receipt);
    }

    public Task<(ShiftResult Shift, MutationReceipt Receipt)> InactivateShiftAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        ChangeShiftStatusAsync(id, command, envelope, false, ct);

    public Task<(ShiftResult Shift, MutationReceipt Receipt)> ReactivateShiftAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        ChangeShiftStatusAsync(id, command, envelope, true, ct);

    public async Task<(ShiftScheduleResult Schedule, MutationReceipt Receipt)> CreateScheduleAsync(
        CreateShiftScheduleCommand command, CommandEnvelope envelope, CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("shift-schedule.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetSchedule(replayId), MutationSupport.ReplayReceipt(replay, FindSchedule(replayId).Version));
        ValidateScheduleTarget(command.OrganizationNodeId, command.EffectiveFrom);
        var days = ValidateDays(command.Days, command.EffectiveFrom);
        EnsureScheduleDoesNotOverlap(command.OrganizationNodeId, command.EffectiveFrom, command.EffectiveTo, null);
        var now = DateTimeOffset.UtcNow;
        var schedule = new BlockShiftSchedule(Guid.NewGuid(), command.OrganizationNodeId, command.EffectiveFrom,
            command.EffectiveTo, command.Reason, now);
        var entities = days.Select(day => new BlockShiftScheduleDay(Guid.NewGuid(), schedule.Id, day.DayOfWeek, day.DayType, day.ShiftVersionId)).ToList();
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(schedule);
            foreach (var day in entities) db.Add(day);
            var receipt = mutations.RecordCommit("shift-schedule.create", "CAP-REQ-005", nameof(BlockShiftSchedule), schedule.Id,
                schedule.Version, "Created", envelope, [$"shift-schedule:{schedule.Id}"], command.Reason);
            await Task.CompletedTask;
            return receipt;
        }, cancellationToken);
        return (ToResult(schedule), receipt);
    }

    public async Task<(ShiftScheduleResult Schedule, MutationReceipt Receipt)> CreateScheduleVersionAsync(
        Guid id, CreateShiftScheduleCommand command, CommandEnvelope envelope, CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("shift-schedule.version.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetSchedule(replayId), MutationSupport.ReplayReceipt(replay, FindSchedule(replayId).Version));
        var previous = FindSchedule(id);
        RequireExpected(envelope, previous.Version);
        ValidateScheduleTarget(command.OrganizationNodeId, command.EffectiveFrom);
        if (previous.OrganizationNodeId != command.OrganizationNodeId)
                throw new UseCaseException(FailureKind.Validation, "SCHEDULE_NODE_IMMUTABLE", "Phiên bản lịch phải giữ nguyên phạm vi áp dụng.");
        if (command.EffectiveFrom < previous.EffectiveFrom)
            throw new UseCaseException(
                FailureKind.Conflict,
                "SCHEDULE_VERSION_START_BEFORE_CURRENT",
                $"Phiên bản lịch mới không thể bắt đầu trước phiên bản hiện tại ({previous.EffectiveFrom:yyyy-MM-dd}). Nếu cần phủ thời gian trước ngày này, hãy tạo lịch tuần mới sau khi ngừng lịch cũ.");
        var days = ValidateDays(command.Days, command.EffectiveFrom);
        EnsureScheduleDoesNotOverlap(command.OrganizationNodeId, command.EffectiveFrom, command.EffectiveTo, id);
        var now = DateTimeOffset.UtcNow;
        if (previous.Status == ShiftScheduleStatus.Active && previous.EffectiveTo is null)
            previous.CloseAt(command.EffectiveFrom.AddDays(-1), now);
        var schedule = new BlockShiftSchedule(Guid.NewGuid(), command.OrganizationNodeId, command.EffectiveFrom,
            command.EffectiveTo, command.Reason, now);
        var entities = days.Select(day => new BlockShiftScheduleDay(Guid.NewGuid(), schedule.Id, day.DayOfWeek, day.DayType, day.ShiftVersionId)).ToList();
        var receipt = await db.ExecuteInTransactionAsync(async _ =>
        {
            db.Add(schedule);
            foreach (var day in entities) db.Add(day);
            var receipt = mutations.RecordCommit("shift-schedule.version.create", "CAP-REQ-005", nameof(BlockShiftSchedule), schedule.Id,
                schedule.Version, "VersionCreated", envelope, [$"shift-schedule:{id}", $"shift-schedule:{schedule.Id}"], command.Reason);
            await Task.CompletedTask;
            return receipt;
        }, cancellationToken);
        return (ToResult(schedule), receipt);
    }

    public Task<(ShiftScheduleResult Schedule, MutationReceipt Receipt)> InactivateScheduleAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        ChangeScheduleStatusAsync(id, command, envelope, false, ct);

    public Task<(ShiftScheduleResult Schedule, MutationReceipt Receipt)> ReactivateScheduleAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, CancellationToken ct) =>
        ChangeScheduleStatusAsync(id, command, envelope, true, ct);

    public ShiftScheduleResult Resolve(Guid employeeId, DateOnly businessDate)
    {
        var access = current.GetRequired();
        EnsureResolveVisible(access, employeeId);
        var employeeAssignment = db.OrganizationAssignments
            .Where(item => item.EmployeeId == employeeId && item.EffectiveFrom <= businessDate && (item.EffectiveTo == null || item.EffectiveTo >= businessDate))
            .OrderByDescending(item => item.EffectiveFrom).FirstOrDefault();
        if (employeeAssignment is null)
            throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_ORGANIZATION_NOT_FOUND", "Không tìm thấy đơn vị của nhân viên tại ngày nghiệp vụ.");
        var scheduleScopeId = FindScheduleScope(employeeAssignment.OrganizationNodeId);
        var schedule = db.BlockShiftSchedules.FirstOrDefault(item => item.OrganizationNodeId == scheduleScopeId
            && item.Status == ShiftScheduleStatus.Active
            && item.EffectiveFrom <= businessDate && (item.EffectiveTo == null || item.EffectiveTo >= businessDate));
        if (schedule is null)
            throw new UseCaseException(FailureKind.Unavailable, "SHIFT_SCHEDULE_NOT_CONFIGURED", "Khối hoặc Công ty chưa có lịch ca cho ngày nghiệp vụ.");
        return ToResult(schedule);
    }

    private async Task<(ShiftResult Shift, MutationReceipt Receipt)> ChangeShiftStatusAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, bool activate, CancellationToken ct)
    {
        var operation = activate ? "shift.reactivate" : "shift.inactivate";
        var replay = mutations.FindReplay(operation, envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetShift(replayId), MutationSupport.ReplayReceipt(replay, FindShift(replayId).Version));
        var shift = FindShift(id);
        RequireExpected(envelope, shift.Version);
        RequireReason(command.Reason);
        var before = JsonSerializer.Serialize(new { shift.Code, shift.Name, shift.Status, shift.Version });
        if (activate) shift.Reactivate(DateTimeOffset.UtcNow); else shift.Inactivate(DateTimeOffset.UtcNow);
        return await db.ExecuteInTransactionAsync(async _ =>
        {
            var receipt = mutations.RecordCommit(operation, "CAP-REQ-005", nameof(WorkShift), shift.Id, shift.Version,
                activate ? "Reactivated" : "Inactivated", envelope, [$"shift:{id}"], command.Reason, null, before);
            await Task.CompletedTask;
            return (ToResult(shift), receipt);
        }, ct);
    }

    private async Task<(ShiftScheduleResult Schedule, MutationReceipt Receipt)> ChangeScheduleStatusAsync(Guid id, ShiftLifecycleCommand command, CommandEnvelope envelope, bool activate, CancellationToken ct)
    {
        var operation = activate ? "shift-schedule.reactivate" : "shift-schedule.inactivate";
        var replay = mutations.FindReplay(operation, envelope);
        if (replay?.ResponseReference is Guid replayId)
            return (GetSchedule(replayId), MutationSupport.ReplayReceipt(replay, FindSchedule(replayId).Version));
        var schedule = FindSchedule(id);
        RequireExpected(envelope, schedule.Version);
        RequireReason(command.Reason);
        var effectiveDate = activate ? command.EffectiveFrom ?? DateOnly.FromDateTime(DateTime.UtcNow) : command.EffectiveTo ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (activate)
        {
            EnsureScheduleDoesNotOverlap(schedule.OrganizationNodeId, effectiveDate, null, id);
            schedule.Reactivate(effectiveDate, command.Reason, DateTimeOffset.UtcNow);
        }
        else schedule.Inactivate(effectiveDate, command.Reason, DateTimeOffset.UtcNow);
        return await db.ExecuteInTransactionAsync(async _ =>
        {
            var receipt = mutations.RecordCommit(operation, "CAP-REQ-005", nameof(BlockShiftSchedule), schedule.Id, schedule.Version,
                activate ? "Reactivated" : "Inactivated", envelope, [$"shift-schedule:{id}"], command.Reason);
            await Task.CompletedTask;
            return (ToResult(schedule), receipt);
        }, ct);
    }

    private WorkShiftVersion CreateVersion(Guid shiftId, int number, ShiftVersionInput input, DateTimeOffset now) =>
        new(Guid.NewGuid(), shiftId, number, input.StartLocalTime, input.EndLocalTime, input.EndDayOffset,
            input.BreakStartLocalTime, input.BreakStartDayOffset, input.BreakEndLocalTime, input.BreakEndDayOffset,
            input.StandardHours, input.EffectiveFrom, input.EffectiveTo, input.ChangeReason, now);

    private List<ShiftScheduleDayInput> ValidateDays(IReadOnlyList<ShiftScheduleDayInput> days, DateOnly effectiveFrom)
    {
        if (days.Count != 7 || days.Select(item => item.DayOfWeek).Distinct().Count() != 7 || days.Any(item => item.DayOfWeek is < 1 or > 7))
            throw new UseCaseException(FailureKind.Validation, "SCHEDULE_MUST_HAVE_SEVEN_DAYS", "Lịch tuần phải có đủ 7 ngày, từ thứ 2 đến chủ nhật.");
        foreach (var day in days)
        {
            if (day.DayType == ShiftScheduleDayType.DayOff) continue;
            var version = day.ShiftVersionId is Guid versionId ? db.WorkShiftVersions.SingleOrDefault(item => item.Id == versionId) : null;
            if (version is null || version.Status != ShiftVersionStatus.Active || !version.IsEffectiveOn(effectiveFrom))
                throw new UseCaseException(FailureKind.Validation, "SHIFT_VERSION_NOT_EFFECTIVE", "Shift Version được chọn không Active hoặc chưa hiệu lực.");
        }
        return days.OrderBy(item => item.DayOfWeek).ToList();
    }

    private void ValidateScheduleTarget(Guid organizationNodeId, DateOnly date)
    {
        var node = db.OrganizationNodes.SingleOrDefault(item => item.Id == organizationNodeId)
            ?? throw new UseCaseException(FailureKind.Unavailable, "ORGANIZATION_NOT_FOUND", "Không tìm thấy phạm vi tổ chức áp dụng.");
        if (!string.Equals(node.NodeType, "Division", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(node.NodeType, "Company", StringComparison.OrdinalIgnoreCase))
            throw new UseCaseException(FailureKind.Validation, "ORGANIZATION_NODE_NOT_SCHEDULE_SCOPE", "Lịch ca chỉ được cấu hình theo Khối hoặc Công ty.");
        if (node.EffectiveFrom > date || node.EffectiveTo < date)
            throw new UseCaseException(FailureKind.Conflict, "ORGANIZATION_NOT_ACTIVE", "Khối hoặc Công ty không hiệu lực tại ngày bắt đầu lịch.");
    }

    private void EnsureScheduleDoesNotOverlap(Guid nodeId, DateOnly from, DateOnly? to, Guid? ignoredId)
    {
        if (db.BlockShiftSchedules.AsEnumerable().Any(item => item.Id != ignoredId && item.Status == ShiftScheduleStatus.Active
            && item.OrganizationNodeId == nodeId
            && Overlaps(item.EffectiveFrom, item.EffectiveTo, from, to)))
            throw new UseCaseException(FailureKind.Conflict, "SHIFT_SCHEDULE_OVERLAP", "Phạm vi tổ chức đã có lịch ca bị chồng thời gian.");
    }

    private Guid FindScheduleScope(Guid nodeId)
    {
        var nodes = db.OrganizationNodes.ToDictionary(item => item.Id);
        var current = nodes.GetValueOrDefault(nodeId);
        var visited = new HashSet<Guid>();
        while (current is not null
            && !string.Equals(current.NodeType, "Division", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(current.NodeType, "Company", StringComparison.OrdinalIgnoreCase)
            && visited.Add(current.Id))
            current = current.ParentId is Guid parentId ? nodes.GetValueOrDefault(parentId) : null;
        return current?.Id ?? throw new UseCaseException(FailureKind.Unavailable, "SCHEDULE_SCOPE_NOT_FOUND", "Không tìm thấy Khối hoặc Công ty của nhân viên.");
    }

    private HashSet<Guid>? AccessibleScheduleScopeIds()
    {
        var access = current.GetRequired();
        if (access.Actor == ActorType.HR) return null;
        if (access.Actor is not (ActorType.Employee or ActorType.Manager or ActorType.Director))
            throw new UseCaseException(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Lịch ca không thuộc phạm vi truy cập.");

        var currentEmployeeId = access.EmployeeId
            ?? throw new UseCaseException(FailureKind.Unavailable, "EMPLOYEE_CONTEXT_REQUIRED", "Không có nhân viên trong ngữ cảnh truy cập.");
        var employeeIds = access.Actor == ActorType.Manager
            ? db.ManagerAssignments.Where(item => item.ManagerEmployeeId == currentEmployeeId && item.IsCurrent)
                .Select(item => item.EmployeeId).ToList()
            : new List<Guid>();
        employeeIds.Add(currentEmployeeId);
        employeeIds = employeeIds.Distinct().ToList();
        var result = new HashSet<Guid>();
        foreach (var assignment in db.OrganizationAssignments.Where(item => employeeIds.Contains(item.EmployeeId) && item.EffectiveTo == null))
            result.Add(FindScheduleScope(assignment.OrganizationNodeId));
        // Keep the employee's current foreign-key link usable while legacy/demo
        // assignment rows are being completed; never widen the result beyond the
        // employee/manager scope already resolved above.
        foreach (var nodeId in db.Employees.Where(item => employeeIds.Contains(item.Id)).Select(item => item.OrganizationNodeId))
            result.Add(FindScheduleScope(nodeId));
        return result;
    }

    private void EnsureResolveVisible(CurrentAccessContext access, Guid employeeId)
    {
        var isSelf = access.EmployeeId is Guid currentEmployeeId && currentEmployeeId == employeeId;
        var isVisible = access.Actor switch
        {
            ActorType.Employee or ActorType.Director => isSelf,
            ActorType.Manager => isSelf || (access.EmployeeId is Guid managerId
                && db.ManagerAssignments.Any(item => item.ManagerEmployeeId == managerId
                    && item.EmployeeId == employeeId && item.IsCurrent)),
            ActorType.HR => true,
            _ => false
        };

        if (!isVisible)
            throw new UseCaseException(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Lịch ca không thuộc phạm vi truy cập.");
    }

    private void EnsureScheduleVisible(Guid organizationNodeId)
    {
        var allowed = AccessibleScheduleScopeIds();
        if (allowed is not null && !allowed.Contains(organizationNodeId))
            throw new UseCaseException(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Lịch ca không thuộc phạm vi truy cập.");
    }

    private WorkShift FindShift(Guid id) => Guard.Available(db.WorkShifts.SingleOrDefault(item => item.Id == id));
    private BlockShiftSchedule FindSchedule(Guid id) => Guard.Available(db.BlockShiftSchedules.SingleOrDefault(item => item.Id == id));

    private void EnsureUnique(string code, string name, Guid? ignoredId)
    {
        if (db.WorkShifts.Any(item => item.Id != ignoredId && item.Code == code))
            throw new UseCaseException(FailureKind.Conflict, "SHIFT_CODE_DUPLICATE", "Mã ca đã tồn tại.");
        if (db.WorkShifts.Any(item => item.Id != ignoredId && item.Name == name))
            throw new UseCaseException(FailureKind.Conflict, "SHIFT_NAME_DUPLICATE", "Tên ca đã tồn tại.");
    }

    private static bool Overlaps(DateOnly fromA, DateOnly? toA, DateOnly fromB, DateOnly? toB) =>
        fromA <= (toB ?? DateOnly.MaxValue) && fromB <= (toA ?? DateOnly.MaxValue);

    private static void RequireExpected(CommandEnvelope envelope, long actual)
    {
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, actual);
    }

    private static void RequireReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new UseCaseException(FailureKind.Validation, "REASON_REQUIRED", "Phải có lý do thay đổi.");
    }

    private static string RequiredCode(string value) => string.IsNullOrWhiteSpace(value) || value.Trim().Length > 40
        ? throw new UseCaseException(FailureKind.Validation, "INVALID_SHIFT_CODE", "Mã ca không hợp lệ.") : value.Trim().ToUpperInvariant();
    private static string RequiredName(string value) => string.IsNullOrWhiteSpace(value) || value.Trim().Length > 160
        ? throw new UseCaseException(FailureKind.Validation, "INVALID_SHIFT_NAME", "Tên ca không hợp lệ.") : value.Trim();

    private ShiftResult ToResult(WorkShift shift) => new(shift.Id, shift.Code, shift.Name, shift.Status, shift.Version,
        shift.CreatedAtUtc, shift.UpdatedAtUtc, db.WorkShiftVersions.Where(item => item.WorkShiftId == shift.Id)
            .OrderBy(item => item.VersionNumber).Select(ToResult).ToList());

    private static ShiftVersionResult ToResult(WorkShiftVersion version) => new(version.Id, version.WorkShiftId, version.VersionNumber,
        version.StartLocalTime, version.EndLocalTime, version.EndDayOffset, version.BreakStartLocalTime, version.BreakStartDayOffset,
        version.BreakEndLocalTime, version.BreakEndDayOffset, version.StandardHours, version.EffectiveFrom, version.EffectiveTo,
        version.Status, version.ChangeReason, version.Version);

    private ShiftScheduleResult ToResult(BlockShiftSchedule schedule) => new(schedule.Id, schedule.OrganizationNodeId,
        schedule.EffectiveFrom, schedule.EffectiveTo, schedule.Status, schedule.Reason, schedule.Version,
        db.BlockShiftScheduleDays.Where(item => item.BlockShiftScheduleId == schedule.Id).OrderBy(item => item.DayOfWeek)
            .Select(item => new ShiftScheduleDayResult(item.DayOfWeek, item.DayType, item.ShiftVersionId)).ToList());
}
