using Hrm.Application.Abstractions;
using Hrm.Application.Access;
using Hrm.Application.Common;
using Hrm.Domain.Access;
using Hrm.Domain.Employees;
using Hrm.Domain.Organization;

namespace Hrm.Application.Employees;

public sealed record EmployeeProfileResult(
    Guid Id,
    string EmployeeNumber,
    string PreferredName,
    string DisplayName,
    string? WorkEmail,
    string? WorkPhone,
    string JobTitle,
    Guid? JobPositionId,
    string EmploymentType,
    string? WorkLocation,
    DateOnly EmploymentStartDate,
    string EmploymentStatus,
    Guid OrganizationNodeId,
    long Version,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Ethnicity,
    string? PersonalEmail,
    string? PersonalPhone,
    string? ProfileImageUrl,
    DateOnly? EmploymentEndDate,
    string? InactiveReason,
    string? OrganizationName = null,
    string? OrganizationLevel = null,
    string? DirectManagerName = null,
    bool FaceEnrolled = false,
    DateTimeOffset? FaceEnrolledAtUtc = null,
    bool FaceEnrollmentIsSimulated = false,
    bool FaceEnrollmentSimulationAvailable = false,
    bool FaceEnrollmentNeedsSync = false);

public sealed record EmployeeLifecycleCommand(DateOnly EffectiveDate, string Reason);
public sealed record AssignEmployeePositionCommand(Guid JobPositionId, DateOnly EffectiveFrom, string Reason);
public sealed record FaceEnrollmentCommand(string ImageDataUrl, bool ConsentConfirmed);

public sealed record UpdateEmployeeFixedFieldsCommand(
    string PreferredName,
    string DisplayName,
    string? WorkEmail,
    string? WorkPhone,
    string JobTitle,
    string EmploymentType,
    string? WorkLocation,
    DateOnly EmploymentStartDate,
    string EmploymentStatus,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? Ethnicity = null,
    string? PersonalEmail = null,
    string? PersonalPhone = null,
    string? ProfileImageUrl = null,
    Guid? OrganizationNodeId = null);

public sealed record CreateEmployeeCommand(
    string EmployeeNumber,
    string PreferredName,
    string DisplayName,
    string? WorkEmail,
    string? WorkPhone,
    string JobTitle,
    string EmploymentType,
    string? WorkLocation,
    DateOnly EmploymentStartDate,
    string EmploymentStatus,
    Guid OrganizationNodeId,
    Guid JobPositionId,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? Ethnicity = null,
    string? PersonalEmail = null,
    string? PersonalPhone = null,
    string? ProfileImageUrl = null);

public sealed class EmployeeUseCases(
    IHrmDbContext db,
    ICurrentAccessContext current,
    MutationSupport mutations,
    IFaceEnrollmentProvider faceEnrollmentProvider)
{
    public EmployeeProfileResult GetSelf()
    {
        var employeeId = current.GetRequired().EmployeeId
            ?? throw Unavailable();
        return ToProfile(Guard.Available(
            db.Employees.SingleOrDefault(employee => employee.Id == employeeId)));
    }

    public (IReadOnlyList<EmployeeDirectoryItem> Items, int TotalCount, int ActiveCount) ListScoped(int page, int pageSize, string? sortBy = null, string? sortDirection = null, string? search = null, string? status = null)
    {
        var context = current.GetRequired();
        var size = Math.Clamp(pageSize, 1, 2000);
        var offset = Math.Max(page - 1, 0) * size;
        var query =
            from employee in db.Employees
            join node in db.OrganizationNodes on employee.OrganizationNodeId equals node.Id
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
            select new
            {
                Id = employee.Id,
                EmployeeNumber = employee.EmployeeNumber,
                DisplayName = employee.DisplayName,
                JobTitle = (from assignment in db.PositionAssignments
                            join position in db.JobPositions on assignment.JobPositionId equals position.Id
                            where assignment.EmployeeId == employee.Id && assignment.EffectiveTo == null
                            orderby assignment.EffectiveFrom descending
                            select position.Name).FirstOrDefault() ?? string.Empty,
                JobPositionId = (from assignment in db.PositionAssignments
                                 where assignment.EmployeeId == employee.Id && assignment.EffectiveTo == null
                                 orderby assignment.EffectiveFrom descending
                                 select (Guid?)assignment.JobPositionId).FirstOrDefault(),
                EmploymentType = employee.EmploymentType,
                DateOfBirth = employee.DateOfBirth,
                Gender = employee.Gender,
                Ethnicity = employee.Ethnicity,
                ProfileImageUrl = employee.ProfileImageUrl,
                OrganizationName = node.Name,
                DescriptiveLevel = node.DescriptiveLevel,
                EmploymentStatus = employee.EmploymentStatus,
                OrganizationNodeId = employee.OrganizationNodeId,
                Version = employee.Version
            };
        var managerVisibleIds = ManagerVisibleEmployeeIds(context);
        if (managerVisibleIds is not null)
            query = query.Where(item => managerVisibleIds.Contains(item.Id));
        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
            query = query.Where(item => item.EmployeeNumber.Contains(normalizedSearch) || item.DisplayName.Contains(normalizedSearch) || item.JobTitle.Contains(normalizedSearch));
        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            query = query.Where(item => item.EmploymentStatus == "Active");
        else if (string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase))
            query = query.Where(item => item.EmploymentStatus == "Inactive");
        var totalCount = query.Count();
        var activeCount = query.Count(item => item.EmploymentStatus == "Active");
        query = (sortBy?.ToLowerInvariant(), sortDirection?.ToLowerInvariant() == "desc") switch
        {
            ("dateofbirth", false) => query.OrderBy(x => x.DateOfBirth).ThenBy(x => x.DisplayName),
            ("dateofbirth", true) => query.OrderByDescending(x => x.DateOfBirth).ThenBy(x => x.DisplayName),
            ("gender", false) => query.OrderBy(x => x.Gender).ThenBy(x => x.DisplayName),
            ("gender", true) => query.OrderByDescending(x => x.Gender).ThenBy(x => x.DisplayName),
            ("organization", false) => query.OrderBy(x => x.OrganizationName).ThenBy(x => x.DisplayName),
            ("organization", true) => query.OrderByDescending(x => x.OrganizationName).ThenBy(x => x.DisplayName),
            ("jobtitle", false) => query.OrderBy(x => x.JobTitle).ThenBy(x => x.DisplayName),
            ("jobtitle", true) => query.OrderByDescending(x => x.JobTitle).ThenBy(x => x.DisplayName),
            ("employmenttype", false) => query.OrderBy(x => x.EmploymentType).ThenBy(x => x.DisplayName),
            ("employmenttype", true) => query.OrderByDescending(x => x.EmploymentType).ThenBy(x => x.DisplayName),
            ("status", false) => query.OrderBy(x => x.EmploymentStatus).ThenBy(x => x.DisplayName),
            ("status", true) => query.OrderByDescending(x => x.EmploymentStatus).ThenBy(x => x.DisplayName),
            ("employeenumber", false) => query.OrderBy(x => x.EmployeeNumber).ThenBy(x => x.DisplayName),
            ("employeenumber", true) => query.OrderByDescending(x => x.EmployeeNumber).ThenBy(x => x.DisplayName),
            (_, false) => query.OrderBy(x => x.DisplayName),
            _ => query.OrderByDescending(x => x.DisplayName),
        };
        var items = query.Skip(offset).Take(size).ToList()
            .Select(x => new EmployeeDirectoryItem(
                x.Id,
                x.EmployeeNumber,
                x.DisplayName,
                x.JobTitle,
                x.JobPositionId,
                x.EmploymentType,
                x.DateOfBirth,
                x.Gender,
                x.Ethnicity,
                x.ProfileImageUrl,
                x.OrganizationName,
                x.DescriptiveLevel == 0 ? "Công ty" : x.DescriptiveLevel == 1 ? "Khối" : x.DescriptiveLevel == 2 ? "Phòng ban" : x.DescriptiveLevel == 3 ? "Tổ" : "Nhóm",
                x.EmploymentStatus,
                x.OrganizationNodeId,
                x.Version))
            .ToList();
        return (items, totalCount, activeCount);
    }

    public EmployeeProfileResult GetScoped(Guid employeeId) =>
        ToProfile(ScopedEmployee(employeeId));

    public async Task<(EmployeePositionAssignment Assignment, MutationReceipt Receipt)> AssignPositionAsync(
        Guid employeeId,
        AssignEmployeePositionCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.assign-position", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayAssignment = db.PositionAssignments.Single(item => item.Id == replayId);
            return (replayAssignment, MutationSupport.ReplayReceipt(replay, replayAssignment.Version));
        }

        var employee = ScopedEmployee(employeeId);
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Chỉ được phân công cho nhân viên đang Active.");
        var position = Guard.Available(db.JobPositions.SingleOrDefault(item => item.Id == command.JobPositionId));
        if (!position.IsActive)
            throw new UseCaseException(FailureKind.Conflict, "JOB_POSITION_NOT_ACTIVE", "Chức vụ đã ngừng áp dụng.");
        if (command.EffectiveFrom < employee.EmploymentStartDate)
            throw new UseCaseException(FailureKind.Validation, "INVALID_EFFECTIVE_DATE", "Ngày phân công không được trước ngày bắt đầu làm việc.");

        var current = db.PositionAssignments
            .Where(item => item.EmployeeId == employeeId && item.EffectiveTo == null)
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        if (current is not null && command.EffectiveFrom <= current.EffectiveFrom)
            throw new UseCaseException(FailureKind.Conflict, "POSITION_ASSIGNMENT_OVERLAP", "Phân công chức vụ bị chồng thời gian.");

        var assignment = new EmployeePositionAssignment(
            Guid.NewGuid(), employeeId, position.Id, command.EffectiveFrom, command.Reason);
        return await db.ExecuteInTransactionAsync(async token =>
        {
            current?.Close(command.EffectiveFrom.AddDays(-1));
            employee.ApplyPositionProjection(position.Name);
            db.Add(assignment);
            var receipt = mutations.RecordCommit(
                "employee.assign-position", "CAP-REP-001", nameof(EmployeePositionAssignment),
                assignment.Id, assignment.Version, "Assigned", envelope,
                [$"employee:{employeeId}", "employee-directory"], command.Reason);
            await Task.CompletedTask;
            return (assignment, receipt);
        }, cancellationToken);
    }

    public async Task<(EmployeeProfileResult Employee, MutationReceipt Receipt)> EnrollOwnFaceAsync(
        FaceEnrollmentCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var access = current.GetRequired();
        if (access.EmployeeId is not Guid employeeId)
            throw new UseCaseException(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Tài khoản này chưa liên kết hồ sơ nhân viên nên không thể tự đăng ký khuôn mặt.");

        if (!command.ConsentConfirmed)
            throw new UseCaseException(FailureKind.Validation, "FACE_CONSENT_REQUIRED", "Bạn cần xác nhận đồng ý đăng ký khuôn mặt.");
        ValidateFaceImage(command.ImageDataUrl);

        var replay = mutations.FindReplay("employee.face-enroll", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayEmployee = ScopedEmployee(replayId);
            return (ToProfile(replayEmployee), MutationSupport.ReplayReceipt(replay, replayEmployee.Version));
        }

        var employee = ScopedEmployee(employeeId);
        if (employee.EmploymentStatus != "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_NOT_ACTIVE", "Chỉ được đăng ký khuôn mặt cho nhân viên Active.");
        var identity = Guard.Available(db.Identities.SingleOrDefault(item => item.EmployeeId == employeeId && item.UserName != null));
        var upgradingSimulation = identity.FaceEnrollmentReference?.StartsWith("dev-face:", StringComparison.Ordinal) == true
            && !faceEnrollmentProvider.IsSimulation;
        if (!string.IsNullOrWhiteSpace(identity.FaceEnrollmentReference) && !upgradingSimulation)
            throw new UseCaseException(FailureKind.Conflict, "FACE_ALREADY_ENROLLED", "Khuôn mặt đã được đăng ký. Tính năng yêu cầu đăng ký lại với HR sẽ được bổ sung sau.");
        var providerResult = await faceEnrollmentProvider.EnrollAsync(employeeId, command.ImageDataUrl, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (upgradingSimulation)
            identity.UpgradeSimulatedFaceEnrollment(providerResult.Reference, now);
        else
            identity.EnrollFace(providerResult.Reference, now);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "employee.face-enroll", "CAP-REQ-002", nameof(FictionalIdentity), identity.Id,
                identity.Version, upgradingSimulation ? "FaceEnrollmentUpgraded" : "FaceEnrolled", envelope,
                [$"employee:{employeeId}"], $"{(upgradingSimulation ? "Nâng cấp đăng ký mô phỏng sang embedding thật" : "Nhân viên tự đăng ký khuôn mặt")}; nhà cung cấp: {providerResult.ProviderVersion}; đã xác nhận đồng ý: {now:O}");
            await Task.CompletedTask;
            return (ToProfile(employee), receipt);
        }, cancellationToken);
    }

    private static void ValidateFaceImage(string imageDataUrl)
    {
        const string prefix = "data:image/jpeg;base64,";
        if (string.IsNullOrWhiteSpace(imageDataUrl) || !imageDataUrl.StartsWith(prefix, StringComparison.Ordinal))
            throw new UseCaseException(FailureKind.Validation, "FACE_IMAGE_INVALID", "Ảnh đăng ký phải là ảnh JPEG chụp từ camera.");

        try
        {
            var bytes = Convert.FromBase64String(imageDataUrl[prefix.Length..]);
            if (bytes.Length is < 1_000 or > 4_000_000)
                throw new UseCaseException(FailureKind.Validation, "FACE_IMAGE_SIZE_INVALID", "Ảnh khuôn mặt phải có dung lượng từ 1 KB đến 4 MB.");
            if (bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[2] != 0xFF)
                throw new UseCaseException(FailureKind.Validation, "FACE_IMAGE_INVALID", "Tệp gửi lên không phải ảnh JPEG hợp lệ.");
        }
        catch (FormatException)
        {
            throw new UseCaseException(FailureKind.Validation, "FACE_IMAGE_INVALID", "Dữ liệu ảnh khuôn mặt không hợp lệ.");
        }
    }

    public async Task<(EmployeeProfileResult Employee, MutationReceipt Receipt)> CreateAsync(
        CreateEmployeeCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.create", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayEmployee = ScopedEmployee(replayId);
            return (ToProfile(replayEmployee), MutationSupport.ReplayReceipt(replay, replayEmployee.Version));
        }

        if (db.Employees.Any(employee => employee.EmployeeNumber == command.EmployeeNumber.Trim()))
            throw new UseCaseException(FailureKind.Conflict, "DUPLICATE_EMPLOYEE_NUMBER", "Mã nhân viên đã tồn tại.");

        var organizationNode = Guard.Available((
            from node in db.OrganizationNodes
            join scopeNode in db.OrganizationScopeNodes on node.Id equals scopeNode.OrganizationNodeId
            where node.Id == command.OrganizationNodeId
                  && node.EffectiveTo == null
                  && scopeNode.ScopeVersionId == mutations.Context.ScopeVersionId
            select node).SingleOrDefault());

        var position = Guard.Available(db.JobPositions.SingleOrDefault(item => item.Id == command.JobPositionId));
        if (position is null || !position.IsActive)
            throw new UseCaseException(FailureKind.Validation, "JOB_POSITION_REQUIRED", "Nhân viên phải được gán một chức vụ đang Active.");

        var employee = new EmployeeRecord(
            Guid.NewGuid(),
            command.EmployeeNumber,
            command.DisplayName,
            position.Name,
            command.EmploymentType,
            command.EmploymentStartDate,
            command.EmploymentStatus,
            organizationNode.Id);
        employee.UpdateFixedFields(
            command.PreferredName,
            command.DisplayName,
            command.WorkEmail,
            command.WorkPhone,
            position.Name,
            command.EmploymentType,
            command.WorkLocation,
            command.EmploymentStartDate,
            command.EmploymentStatus,
            command.DateOfBirth,
            command.Gender,
            organizationNodeId: null,
            profileImageUrl: command.ProfileImageUrl,
            ethnicity: command.Ethnicity,
            personalEmail: command.PersonalEmail,
            personalPhone: command.PersonalPhone);
        var assignment = new EmployeePositionAssignment(
            Guid.NewGuid(),
            employee.Id,
            position.Id,
            command.EmploymentStartDate,
            "Phân công chức vụ khi tạo hồ sơ");
        var organizationAssignment = new EmployeeOrganizationAssignment(
            Guid.NewGuid(),
            employee.Id,
            organizationNode.Id,
            command.EmploymentStartDate,
            "Phân công đơn vị khi tạo hồ sơ");

        var committed = await db.ExecuteInTransactionAsync(async token =>
        {
            db.Add(employee);
            db.Add(assignment);
            db.Add(organizationAssignment);
            var receipt = mutations.RecordCommit(
                "employee.create",
                "CAP-REP-001",
                nameof(EmployeeRecord),
                employee.Id,
                employee.Version,
                "Created",
                envelope,
                ["employee-directory", "hr-dashboard", "organization-tree"]);
            await Task.CompletedTask;
            return (employee, receipt);
        }, cancellationToken);
        return (ToProfile(committed.employee), committed.receipt);
    }

    public async Task<(EmployeeProfileResult Employee, MutationReceipt Receipt)> UpdateAsync(
        Guid employeeId,
        UpdateEmployeeFixedFieldsCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.update-fixed-fields", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayEmployee = ScopedEmployee(replayId);
            return (
                ToProfile(replayEmployee),
                MutationSupport.ReplayReceipt(replay, replayEmployee.Version));
        }
        var employee = ScopedEmployee(employeeId);
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(
                FailureKind.Validation, "EXPECTED_VERSION_REQUIRED",
                "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, employee.Version);
        if (command.OrganizationNodeId is Guid requestedOrganizationNodeId
            && requestedOrganizationNodeId != employee.OrganizationNodeId)
            throw new UseCaseException(FailureKind.Validation, "ORGANIZATION_ASSIGNMENT_REQUIRED", "Thay đổi đơn vị phải thực hiện bằng phân công đơn vị để bảo toàn lịch sử.");
        employee.UpdateFixedFields(
            command.PreferredName,
            command.DisplayName,
            command.WorkEmail,
            command.WorkPhone,
            employee.JobTitle,
            command.EmploymentType,
            command.WorkLocation,
            command.EmploymentStartDate,
            command.EmploymentStatus,
            command.DateOfBirth,
            command.Gender,
            organizationNodeId: null,
            profileImageUrl: command.ProfileImageUrl,
            ethnicity: command.Ethnicity,
            personalEmail: command.PersonalEmail,
            personalPhone: command.PersonalPhone);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "employee.update-fixed-fields",
                "CAP-REP-001",
                nameof(EmployeeRecord),
                employee.Id,
                employee.Version,
                "FixedFieldsUpdated",
                envelope,
                [$"employee:{employee.Id}", "employee-directory", "hr-dashboard"]);
            await Task.CompletedTask;
            return (ToProfile(employee), receipt);
        }, cancellationToken);
    }

    public async Task<(EmployeeProfileResult Employee, MutationReceipt Receipt)> DeactivateAsync(
        Guid employeeId,
        EmployeeLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.deactivate", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayEmployee = ScopedEmployee(replayId);
            return (ToProfile(replayEmployee), MutationSupport.ReplayReceipt(replay, replayEmployee.Version));
        }

        var employee = ScopedEmployee(employeeId);
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, employee.Version);
        employee.Deactivate(command.EffectiveDate, command.Reason);
        var linkedIdentity = db.Identities.SingleOrDefault(item => item.EmployeeId == employee.Id);
        linkedIdentity?.Lock($"Nhân viên chuyển Inactive: {command.Reason}", DateTimeOffset.UtcNow);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "employee.deactivate",
                "CAP-REP-001",
                nameof(EmployeeRecord),
                employee.Id,
                employee.Version,
                "Deactivated",
                envelope,
                ["employee-directory", "hr-dashboard", "organization-tree"],
                command.Reason);
            await Task.CompletedTask;
            return (ToProfile(employee), receipt);
        }, cancellationToken);
    }

    public async Task<(EmployeeProfileResult Employee, MutationReceipt Receipt)> ReactivateAsync(
        Guid employeeId,
        EmployeeLifecycleCommand command,
        CommandEnvelope envelope,
        CancellationToken cancellationToken)
    {
        var replay = mutations.FindReplay("employee.reactivate", envelope);
        if (replay?.ResponseReference is Guid replayId)
        {
            var replayEmployee = ScopedEmployee(replayId);
            return (ToProfile(replayEmployee), MutationSupport.ReplayReceipt(replay, replayEmployee.Version));
        }

        var employee = ScopedEmployee(employeeId);
        if (envelope.ExpectedVersion is not long expected)
            throw new UseCaseException(FailureKind.Validation, "EXPECTED_VERSION_REQUIRED", "Thiếu phiên bản dữ liệu dự kiến.");
        Guard.ExpectedVersion(expected, employee.Version);
        if (employee.EmploymentStatus == "Active")
            throw new UseCaseException(FailureKind.Conflict, "EMPLOYEE_ALREADY_ACTIVE", "Nhân viên đã đang hoạt động.");
        employee.Reactivate();
        var linkedIdentity = db.Identities.SingleOrDefault(item => item.EmployeeId == employee.Id);
        var autoUnlocked = linkedIdentity?.IsLocked == true;
        if (autoUnlocked)
            linkedIdentity!.Unlock("Tài khoản tự mở khóa khi nhân viên được kích hoạt lại.", DateTimeOffset.UtcNow);

        return await db.ExecuteInTransactionAsync(async token =>
        {
            var receipt = mutations.RecordCommit(
                "employee.reactivate",
                "CAP-REP-001",
                nameof(EmployeeRecord),
                employee.Id,
                employee.Version,
                "Reactivated",
                envelope,
                ["employee-directory", "hr-dashboard", "organization-tree"],
                command.Reason);
            if (autoUnlocked && linkedIdentity is not null)
                mutations.RecordCommit(
                    "account.auto-unlock", "CAP-REQ-001", nameof(FictionalIdentity), linkedIdentity.Id,
                    linkedIdentity.Version, "AutoUnlocked", envelope,
                    [$"employee:{employee.Id}"], "Tài khoản tự mở khóa sau khi nhân viên Active trở lại.");
            await Task.CompletedTask;
            return (ToProfile(employee), receipt);
        }, cancellationToken);
    }

    private EmployeeRecord ScopedEmployee(Guid employeeId)
    {
        var context = current.GetRequired();
        var scoped = Guard.Available((
            from employee in db.Employees
            join scopeNode in db.OrganizationScopeNodes
                on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
            where scopeNode.ScopeVersionId == context.ScopeVersionId
                  && employee.Id == employeeId
            select employee).SingleOrDefault());
        var managerVisibleIds = ManagerVisibleEmployeeIds(context);
        if (managerVisibleIds is not null && !managerVisibleIds.Contains(scoped.Id))
            throw new UseCaseException(FailureKind.Unavailable, "OUT_OF_SCOPE", "Nhân viên nằm ngoài phạm vi quản lý.");
        return scoped;
    }

    private IReadOnlySet<Guid>? ManagerVisibleEmployeeIds(CurrentAccessContext context)
    {
        if (context.Actor != Hrm.Domain.Access.ActorType.Manager || context.EmployeeId is not Guid managerId)
            return null;

        // The approved Manager boundary is the current DirectManagerAssignment,
        // not the organization subtree and not a recursive management chain.
        // A manager may see only employees directly assigned to that manager;
        // the organization scope is applied by the caller query as a second
        // independent boundary.
        return db.ManagerAssignments
            .Where(item => item.IsCurrent && item.ManagerEmployeeId == managerId)
            .Select(item => item.EmployeeId)
            .ToHashSet();
    }

    private EmployeeProfileResult ToProfile(EmployeeRecord employee)
    {
        var currentPosition = (from assignment in db.PositionAssignments
                               join position in db.JobPositions on assignment.JobPositionId equals position.Id
                               where assignment.EmployeeId == employee.Id && assignment.EffectiveTo == null
                               orderby assignment.EffectiveFrom descending
                               select new { position.Id, position.Name }).FirstOrDefault();
        var organization = db.OrganizationNodes
            .Where(node => node.Id == employee.OrganizationNodeId)
            .Select(node => new { node.Name, node.NodeType })
            .SingleOrDefault();
        var businessDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var directManager = (from assignment in db.ManagerAssignments
                             join manager in db.Employees on assignment.ManagerEmployeeId equals manager.Id
                             where assignment.EmployeeId == employee.Id
                                   && assignment.EffectiveFrom <= businessDate
                                   && (assignment.EffectiveTo == null || assignment.EffectiveTo >= businessDate)
                             orderby assignment.EffectiveFrom descending
                             select manager.DisplayName).FirstOrDefault();
        var faceEnrollment = db.Identities
            .Where(identity => identity.EmployeeId == employee.Id && identity.UserName != null)
            .Select(identity => new { identity.FaceEnrollmentReference, identity.FaceEnrolledAtUtc })
            .SingleOrDefault();
        var faceEnrollmentIsSimulated = faceEnrollment?.FaceEnrollmentReference?.StartsWith(
            "dev-face:", StringComparison.Ordinal) == true;
        // Machine-learning enrollment references are issued by the local provider
        // with the face-v1 prefix. Older/test references can remain in SQL while
        // no matching encrypted vector exists in the provider store.
        var faceEnrollmentNeedsSync = !string.IsNullOrWhiteSpace(faceEnrollment?.FaceEnrollmentReference)
            && !faceEnrollmentIsSimulated
            && !faceEnrollment.FaceEnrollmentReference.StartsWith(
                "face-v1-", StringComparison.OrdinalIgnoreCase);
        return new EmployeeProfileResult(
            employee.Id,
            employee.EmployeeNumber,
            employee.PreferredName,
            employee.DisplayName,
            employee.WorkEmail,
            employee.WorkPhone,
            currentPosition?.Name ?? "Chưa phân công",
            currentPosition?.Id,
            employee.EmploymentType,
            employee.WorkLocation,
            employee.EmploymentStartDate,
            employee.EmploymentStatus,
            employee.OrganizationNodeId,
            employee.Version,
            employee.DateOfBirth,
            employee.Gender,
            employee.Ethnicity,
            employee.PersonalEmail,
            employee.PersonalPhone,
            employee.ProfileImageUrl,
            employee.EmploymentEndDate,
            employee.InactiveReason,
            organization?.Name,
            organization?.NodeType,
            directManager,
            !string.IsNullOrWhiteSpace(faceEnrollment?.FaceEnrollmentReference),
            faceEnrollment?.FaceEnrolledAtUtc,
            faceEnrollmentIsSimulated,
            faceEnrollmentProvider.IsSimulation,
            faceEnrollmentNeedsSync);
    }

    private static UseCaseException Unavailable() =>
        new(FailureKind.Unavailable, "RESOURCE_UNAVAILABLE", "Không thể cung cấp tài nguyên này.");
}
