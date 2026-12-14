using System.Security.Cryptography;
using System.Text;
using Hrm.Domain.Access;
using Hrm.Domain.Attendance;
using Hrm.Domain.Employees;
using Hrm.Domain.Leave;
using Hrm.Domain.Organization;
using Hrm.Domain.Payroll;
using Hrm.Domain.Policy;
using Hrm.Domain.Workflow;
using Hrm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Infrastructure.Demo;

public static class DemoScenarioIds
{
    public static readonly Guid RootNode = Stable("organization:root");
    public static readonly Guid OfficeNode = Stable("organization:office");
    public static readonly Guid ProductionNode = Stable("organization:production");
    public static readonly Guid Scope = Stable("scope:company:v1");
    public static readonly Guid AttendancePeriodJuly2026 = Stable("attendance-period:2026-07");

    public static Guid Identity(ActorType actor) => Stable($"identity:{actor}");
    public static Guid AccountMultiIdentity => Stable("identity:account-multi");
    public static Guid AccountMultiManagerIdentity => Stable("identity:account-multi:manager");
    public static Guid AccountMultiEmployee => Employee(ActorType.Manager);
    public static ActorType ActorForAccount(string accountId) => accountId switch
    {
        "account-manager" => ActorType.Manager,
        "account-hr" => ActorType.HR,
        "account-director" => ActorType.Director,
        "account-admin" => ActorType.Admin,
        "account-multi" => ActorType.Manager,
        _ => ActorType.Employee
    };
    public static Guid Employee(ActorType actor) => Stable($"employee:{actor}");
    public static Guid Profile(ActorType actor) => Stable($"profile:{actor}:v1");
    public static Guid Stable(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"final-hrm-demo-v1:{value}"));
        return new Guid(bytes[..16]);
    }
}

public sealed class DemoScenarioSeeder(HrmDbContext db)
{
    public const string ScenarioVersion = "demo-company-50-v1.0.0";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.IdentitiesSet.AnyAsync(cancellationToken))
        {
            await EnsureOrganizationCatalogAsync(cancellationToken);
            await EnsureJobPositionCatalogAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await EnsureDemoEmployeeRosterAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await EnsureEmployeeOrganizationAssignmentsAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await EnsureEmployeePositionAssignmentsAsync(cancellationToken);
            await EnsureEmployeePersonalDetailsAsync(cancellationToken);
            await EnsureOrganizationStructureAssignmentsAsync(cancellationToken);
            await EnsureDemoAccountLinksAsync(cancellationToken);
            await EnsureDirectManagerAssignmentsAsync(cancellationToken);
            await EnsureOrganizationLeaderAssignmentsAsync(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await EnsurePersonalPermissionsAsync(cancellationToken);
            await EnsureWorkflowCatalogAsync(cancellationToken);
            await EnsurePayrollSeedAsync(cancellationToken);
            return;
        }

        var now = new DateTimeOffset(2026, 7, 25, 0, 0, 0, TimeSpan.Zero);
        var root = new OrganizationNode(
            DemoScenarioIds.RootNode, "COMPANY", "Công ty Bình Dương Media", null, 0,
            new DateOnly(2026, 1, 1));
        var office = new OrganizationNode(
            DemoScenarioIds.OfficeNode, "OFFICE", "Khối Văn phòng",
            root.Id, 1, new DateOnly(2026, 1, 1));
        var production = new OrganizationNode(
            DemoScenarioIds.ProductionNode, "PRODUCTION", "Khối Sản xuất",
            root.Id, 1, new DateOnly(2026, 1, 1));
        db.AddRange(root, office, production);

        var scope = new OrganizationScopeVersion(
            DemoScenarioIds.Scope, "COMPANY", 1, new DateOnly(2026, 1, 1));
        db.Add(scope);
        foreach (var node in new[] { root, office, production })
            db.Add(new OrganizationScopeNode(
                DemoScenarioIds.Stable($"scope-node:{node.Code}"), scope.Id, node.Id));

        var permissionsByActor = PermissionSets();
        var allPermissions = permissionsByActor.Values
            .SelectMany(value => value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var permissionEntities = allPermissions.ToDictionary(
            code => code,
            code => new PermissionCatalogEntry(
                DemoScenarioIds.Stable($"permission:{code}"),
                code,
                CapabilityFor(code),
                "core-v1"),
            StringComparer.Ordinal);
        db.AddRange(permissionEntities.Values);

        foreach (var actor in Enum.GetValues<ActorType>())
        {
            var profile = new PermissionProfile(
                DemoScenarioIds.Profile(actor),
                $"DEMO-{actor.ToString().ToUpperInvariant()}",
                1,
                actor,
                now);
            db.Add(profile);
            foreach (var permission in permissionsByActor[actor].Distinct(StringComparer.Ordinal))
                db.Add(new PermissionProfileEntry(
                    DemoScenarioIds.Stable($"profile-entry:{actor}:{permission}"),
                    profile.Id,
                    permissionEntities[permission].Id));
        }

        var employeeRecords = new Dictionary<ActorType, EmployeeRecord>
        {
            [ActorType.Employee] = Employee(
                ActorType.Employee, "NV-001", "Minh Trần", "Chuyên viên IT", office.Id),
            [ActorType.Manager] = Employee(
                ActorType.Manager, "NV-101", "Quang Lê", "Trưởng phòng Công nghệ thông tin", office.Id),
            [ActorType.HR] = Employee(
                ActorType.HR, "NV-201", "Mai Hoàng", "Trưởng phòng Nhân sự", office.Id),
            [ActorType.Director] = Employee(
                ActorType.Director, "NV-301", "An Nguyễn", "Tổng Giám đốc", root.Id),
            [ActorType.Admin] = Employee(
                ActorType.Admin, "NV-401", "Sơn Phạm", "Quản trị hệ thống", office.Id)
        };
        db.AddRange(employeeRecords.Values);

        foreach (var actor in Enum.GetValues<ActorType>())
        {
            var identity = new FictionalIdentity(
                DemoScenarioIds.Identity(actor),
                $"{actor} Demo",
                employeeRecords[actor].Id);
            identity.Provision(
                employeeRecords[actor].Id,
                employeeRecords[actor].EmployeeNumber,
                employeeRecords[actor].EmployeeNumber);
            var context = new AccessContextAssignment(
                DemoScenarioIds.Stable($"access-context:{actor}:v1"),
                identity.Id,
                actor,
                DemoScenarioIds.Profile(actor),
                employeeRecords[actor].OrganizationNodeId,
                scope.Id,
                1,
                now);
            context.Activate();
            db.Add(identity);
            db.Add(context);
        }

        db.Add(new DirectManagerAssignment(
            DemoScenarioIds.Stable("manager-assignment:employee-manager"),
            employeeRecords[ActorType.Employee].Id,
            employeeRecords[ActorType.Manager].Id,
            new DateOnly(2026, 1, 1),
            1,
            "Quan hệ quản lý demo"));

        // The generic Policy Engine is the authoritative source for Leave.
        // Keep the legacy row below only as historical fixture data; application
        // code must not use it to resolve a new request.
        var leavePolicy = new Policy(
            DemoScenarioIds.Stable("policy:leave:demo"),
            "LEAVE-DEMO-001",
            "Chính sách phép năm demo",
            PolicyTypes.Leave,
            now,
            "demo-seeder");
        var leavePolicyVersion = new PolicyVersion(
            DemoScenarioIds.Stable("policy-version:leave:demo:1"),
            leavePolicy.Id,
            1,
            "LEAVE-001",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            "Dữ liệu kiểm thử tích hợp",
            now,
            "demo-seeder");
        leavePolicyVersion.Submit(now, "demo-seeder");
        leavePolicyVersion.Approve(now, "demo-seeder");
        leavePolicyVersion.Publish(new DateOnly(2026, 1, 1), now, "demo-seeder");
        db.Add(leavePolicy);
        db.Add(leavePolicyVersion);
        db.Add(new PolicyScope(
            DemoScenarioIds.Stable("policy-scope:leave:demo:1"),
            leavePolicyVersion.Id));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:leave:demo:annual-quantity"),
            leavePolicyVersion.Id,
            "AnnualQuantity",
            "Số ngày phép năm",
            "decimal",
            "day",
            "12",
            0,
            365,
            true));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:leave:demo:accrual-method"),
            leavePolicyVersion.Id,
            "AccrualMethod",
            "Cách cộng phép",
            "enum",
            "none",
            "Annual",
            null,
            null,
            true));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:leave:demo:carry-forward"),
            leavePolicyVersion.Id,
            "CarryForwardQuantity",
            "Số ngày chuyển kỳ",
            "decimal",
            "day",
            "0",
            0,
            365,
            true));

        var overtimePolicy = new Policy(
            DemoScenarioIds.Stable("policy:overtime:demo"),
            "OT-DEMO-001",
            "Chính sách tăng ca demo",
            PolicyTypes.Overtime,
            now,
            "demo-seeder");
        var overtimePolicyVersion = new PolicyVersion(
            DemoScenarioIds.Stable("policy-version:overtime:demo:1"),
            overtimePolicy.Id,
            1,
            "OT-001",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            "Dữ liệu kiểm thử tích hợp",
            now,
            "demo-seeder");
        overtimePolicyVersion.Submit(now, "demo-seeder");
        overtimePolicyVersion.Approve(now, "demo-seeder");
        overtimePolicyVersion.Publish(new DateOnly(2026, 1, 1), now, "demo-seeder");
        db.Add(overtimePolicy);
        db.Add(overtimePolicyVersion);
        db.Add(new PolicyScope(
            DemoScenarioIds.Stable("policy-scope:overtime:demo:1"),
            overtimePolicyVersion.Id));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:overtime:demo:normal"),
            overtimePolicyVersion.Id,
            "NormalDayMultiplier",
            "Hệ số ngày thường",
            "decimal",
            "multiplier",
            "1.5",
            0,
            10,
            true));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:overtime:demo:weekly-rest"),
            overtimePolicyVersion.Id,
            "WeeklyRestMultiplier",
            "Hệ số ngày nghỉ tuần",
            "decimal",
            "multiplier",
            "2",
            0,
            10,
            true));
        db.Add(new PolicyParameter(
            DemoScenarioIds.Stable("policy-parameter:overtime:demo:holiday"),
            overtimePolicyVersion.Id,
            "HolidayMultiplier",
            "Hệ số ngày lễ",
            "decimal",
            "multiplier",
            "3",
            0,
            10,
            true));

        db.Add(new LeavePolicyVersion(
            DemoScenarioIds.Stable("leave-policy:annual:2026"),
            scope.Id,
            "Annual",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            10));
        db.Add(new LeaveWorkflowVersion(
            DemoScenarioIds.Stable("leave-workflow:standard:2026"),
            scope.Id,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31)));
        foreach (var employee in employeeRecords.Values)
            db.Add(new LeaveBalance(
                DemoScenarioIds.Stable($"leave-balance:{employee.EmployeeNumber}:annual"),
                employee.Id,
                "Annual",
                12));

        await db.SaveChangesAsync(cancellationToken);
        await EnsureOrganizationCatalogAsync(cancellationToken);
        await EnsureJobPositionCatalogAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await EnsureDemoEmployeeRosterAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await EnsureEmployeeOrganizationAssignmentsAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await EnsureEmployeePositionAssignmentsAsync(cancellationToken);
        await EnsureOrganizationStructureAssignmentsAsync(cancellationToken);
        await EnsureDirectManagerAssignmentsAsync(cancellationToken);
        await EnsureOrganizationLeaderAssignmentsAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await EnsurePersonalPermissionsAsync(cancellationToken);
        await EnsureWorkflowCatalogAsync(cancellationToken);
        await EnsureDemoAttendanceDataAsync(cancellationToken);
        await EnsureOrganizationScopeNodesAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await EnsurePayrollSeedAsync(cancellationToken);
    }

    private async Task EnsureWorkflowCatalogAsync(CancellationToken cancellationToken)
    {
        var configs=new[]{(Source:"Leave",Code:"WF-LEAVE-STANDARD",Name:"Quy trình nghỉ phép",Template:"LEAVE_MANAGER_HR",Manager:480),(Source:"AttendanceAdjustment",Code:"WF-ATTENDANCE-STANDARD",Name:"Quy trình ngoại lệ chấm công",Template:"ATTENDANCE_MANAGER_HR",Manager:240),(Source:"Overtime",Code:"WF-OVERTIME-STANDARD",Name:"Quy trình tăng ca",Template:"OVERTIME_HR",Manager:0)};
        foreach(var c in configs)
        {
            if(await db.WorkflowDefinitionsSet.AnyAsync(x=>x.Code==c.Code,cancellationToken))continue;
            var now=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero);var definition=new WorkflowDefinition(DemoScenarioIds.Stable($"workflow:{c.Source}"),c.Code,c.Name,c.Source,"Template demo cố định",now,"demo-seeder");var version=new WorkflowVersion(DemoScenarioIds.Stable($"workflow-version:{c.Source}:v1"),definition.Id,1,new DateOnly(2026,1,1),new DateOnly(2026,12,31),c.Template,c.Manager,480,60,true,"Khởi tạo workflow demo",now,"demo-seeder");version.Validate("DEMO-CHECKSUM",now,"demo-seeder");version.Approve(now,"demo-seeder");version.Activate(new DateOnly(2026,1,1),now,"demo-seeder");definition.SetCurrent(version.Id,now,"demo-seeder");db.Add(definition);db.Add(version);if(c.Template!="OVERTIME_HR")db.Add(new WorkflowStepDefinition(DemoScenarioIds.Stable($"workflow-step:{c.Source}:manager"),version.Id,"MANAGER_REVIEW",1,"DirectManager","Approve,Reject,RequestInformation",c.Manager,"DirectorAggregate"));db.Add(new WorkflowStepDefinition(DemoScenarioIds.Stable($"workflow-step:{c.Source}:hr"),version.Id,"HR_FINAL_REVIEW",c.Template=="OVERTIME_HR"?1:2,"HRRole","Approve,Reject,RequestInformation",480,"DirectorAggregate"));
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureDemoAttendanceDataAsync(CancellationToken cancellationToken)
    {
        if (await db.AttendancePeriodsSet.AnyAsync(item => item.Id == DemoScenarioIds.AttendancePeriodJuly2026, cancellationToken))
            return;

        var now = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.FromHours(7));
        var policy = new Policy(
            DemoScenarioIds.Stable("policy:attendance:demo"),
            "ATT-DEMO-001",
            "Chính sách chấm công demo",
            PolicyTypes.Attendance,
            now,
            "demo-seeder");
        var policyVersion = new PolicyVersion(
            DemoScenarioIds.Stable("policy-version:attendance:demo:1"),
            policy.Id,
            1,
            "ATT-001",
            new DateOnly(2026, 1, 1),
            null,
            "Dữ liệu kiểm thử tích hợp",
            now,
            "demo-seeder");
        policyVersion.Submit(now, "demo-seeder");
        policyVersion.Approve(now, "demo-seeder");
        policyVersion.Publish(new DateOnly(2026, 7, 1), now, "demo-seeder");

        var shift = new WorkShift(
            DemoScenarioIds.Stable("shift:attendance:demo"),
            "DEMO-DAY",
            "Ca ngày demo",
            now);
        var shiftVersion = new WorkShiftVersion(
            DemoScenarioIds.Stable("shift-version:attendance:demo:1"),
            shift.Id,
            1,
            new TimeOnly(8, 0),
            new TimeOnly(17, 0),
            0,
            null,
            null,
            null,
            null,
            8m,
            new DateOnly(2026, 1, 1),
            null,
            "Dữ liệu kiểm thử tích hợp",
            now);
        var schedule = new BlockShiftSchedule(
            DemoScenarioIds.Stable("shift-schedule:attendance:demo"),
            DemoScenarioIds.OfficeNode,
            new DateOnly(2026, 1, 1),
            null,
            "Dữ liệu kiểm thử tích hợp",
            now);
        var scheduleDays = Enumerable.Range(1, 7)
            .Select(day => new BlockShiftScheduleDay(
                DemoScenarioIds.Stable($"shift-schedule-day:attendance:demo:{day}"),
                schedule.Id,
                day,
                ShiftScheduleDayType.WorkDay,
                shiftVersion.Id))
            .ToArray();
        var period = new AttendancePeriod(
            DemoScenarioIds.AttendancePeriodJuly2026,
            DemoScenarioIds.Scope,
            new DateOnly(2026, 7, 1),
            new DateOnly(2026, 7, 31),
            policyVersion.Id);
        period.SetCompanyOrganizationNode(DemoScenarioIds.RootNode);

        var employeeId = DemoScenarioIds.Employee(ActorType.Employee);
        var organizationAssignment = await db.OrganizationAssignmentsSet
            .Where(item => item.EmployeeId == employeeId)
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstAsync(cancellationToken);
        var day24 = new ScheduledAttendanceDay(
            DemoScenarioIds.Stable("scheduled-day:attendance:demo:2026-07-24"),
            period.Id,
            employeeId,
            new DateOnly(2026, 7, 24),
            shiftVersion.Id,
            policyVersion.Id,
            organizationAssignment.Id,
            new DateTimeOffset(2026, 7, 24, 8, 0, 0, TimeSpan.FromHours(7)).ToUniversalTime(),
            new DateTimeOffset(2026, 7, 24, 17, 0, 0, TimeSpan.FromHours(7)).ToUniversalTime(),
            ScheduledAttendanceDayType.WorkDay);
        var day25 = new ScheduledAttendanceDay(
            DemoScenarioIds.Stable("scheduled-day:attendance:demo:2026-07-25"),
            period.Id,
            employeeId,
            new DateOnly(2026, 7, 25),
            shiftVersion.Id,
            policyVersion.Id,
            organizationAssignment.Id,
            new DateTimeOffset(2026, 7, 25, 8, 0, 0, TimeSpan.FromHours(7)).ToUniversalTime(),
            new DateTimeOffset(2026, 7, 25, 17, 0, 0, TimeSpan.FromHours(7)).ToUniversalTime(),
            ScheduledAttendanceDayType.WorkDay);
        var historicalRecord = new AttendanceRecord(
            DemoScenarioIds.Stable("attendance:employee:2026-07-24"),
            day24.Id,
            period.Id,
            employeeId,
            new DateOnly(2026, 7, 24),
            shiftVersion.Id,
            policyVersion.Id,
            organizationAssignment.Id,
            "Browser");
        var checkIn = new DateTimeOffset(2026, 7, 24, 8, 31, 0, TimeSpan.FromHours(7));
        historicalRecord.CheckIn(checkIn.ToUniversalTime(), day24.ExpectedStartAtUtc);
        historicalRecord.CheckOut(new DateTimeOffset(2026, 7, 24, 17, 29, 0, TimeSpan.FromHours(7)).ToUniversalTime(), day24.ExpectedEndAtUtc);
        var attendanceException = new AttendanceException(
            DemoScenarioIds.Stable("attendance-exception:employee:2026-07-24"),
            historicalRecord.Id,
            DemoScenarioIds.Stable("workflow-version:AttendanceAdjustment:v1"),
            "LateArrival");
        attendanceException.Explain("Đã bàn giao công việc và bổ sung giải trình.");

        db.AddRange(policy, policyVersion, shift, shiftVersion, schedule);
        db.AddRange(scheduleDays);
        db.AddRange(period, day24, day25, historicalRecord, attendanceException);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureOrganizationCatalogAsync(CancellationToken cancellationToken)
    {
        var existing = await db.OrganizationNodesSet.ToDictionaryAsync(item => item.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var root = existing["COMPANY"];
        if (!string.Equals(root.Name, "Công ty Bình Dương Media", StringComparison.Ordinal))
            root.Update("Công ty Bình Dương Media", root.ParentId, root.DescriptiveLevel, root.EffectiveTo, root.NodeType);
        var definitions = new (string Code, string Name, string Parent, short Level)[]
        {
            ("OFFICE", "Khối Văn phòng", "COMPANY", 1),
            ("OFFICE-HR", "Phòng Nhân sự", "OFFICE", 2),
            ("OFFICE-HR-TEAM", "Tổ Nhân sự", "OFFICE-HR", 3),
            ("OFFICE-ADMIN-TEAM", "Tổ Hành chính", "OFFICE-HR", 3),
            ("OFFICE-FIN", "Phòng Tài chính - Kế toán", "OFFICE", 2),
            ("OFFICE-SALES", "Phòng Kinh doanh", "OFFICE", 2),
            ("OFFICE-IT", "Phòng Công nghệ thông tin", "OFFICE", 2),
            ("PRODUCTION", "Khối Sản xuất", "COMPANY", 1),
            ("PROD-PLANT", "Nhà máy Sản xuất", "PRODUCTION", 2),
            ("PROD-A", "Tổ Sản xuất A", "PROD-PLANT", 3),
            ("PROD-B", "Tổ Sản xuất B", "PROD-PLANT", 3),
            ("PROD-MAINT", "Phòng Kỹ thuật & Bảo trì", "PRODUCTION", 2),
            ("PROD-QA", "Phòng QA/QC", "PRODUCTION", 2),
            ("PROD-LOG", "Kho & Logistics", "PRODUCTION", 2),
        };
        foreach (var definition in definitions)
        {
            if (existing.ContainsKey(definition.Code)) continue;
            var parent = existing[definition.Parent];
            var node = new OrganizationNode(
                DemoScenarioIds.Stable($"organization:{definition.Code}"), definition.Code,
                definition.Name, parent.Id, definition.Level, new DateOnly(2026, 1, 1));
            db.Add(node);
            existing[definition.Code] = node;
        }
    }

    private async Task EnsureJobPositionCatalogAsync(CancellationToken cancellationToken)
    {
        if (await db.JobPositions.AnyAsync(cancellationToken)) return;
        var definitions = new (string Code, string Name, string Level)[]
        {
            ("CEO", "Tổng Giám đốc", "Toàn công ty"),
            ("HR-MANAGER", "Trưởng phòng Nhân sự", "Phòng ban"),
            ("HR-SPECIALIST", "Chuyên viên Nhân sự", "Phòng ban"),
            ("ADMIN-SPECIALIST", "Chuyên viên Hành chính", "Phòng ban"),
            ("FINANCE-MANAGER", "Kế toán trưởng", "Phòng ban"),
            ("ACCOUNTANT", "Kế toán viên", "Phòng ban"),
            ("SALES-MANAGER", "Trưởng phòng Kinh doanh", "Phòng ban"),
            ("SALES-EXEC", "Nhân viên Kinh doanh", "Phòng ban"),
            ("IT-MANAGER", "Trưởng phòng Công nghệ thông tin", "Phòng ban"),
            ("IT-SPECIALIST", "Chuyên viên IT", "Phòng ban"),
            ("SYS-ADMIN", "Quản trị hệ thống", "Phòng ban"),
            ("PRODUCTION-MANAGER", "Quản đốc Nhà máy", "Phòng ban"),
            ("PRODUCTION-SUPERVISOR", "Tổ trưởng Sản xuất", "Tổ"),
            ("PRODUCTION-OPERATOR", "Công nhân Sản xuất", "Tổ"),
            ("MAINTENANCE-TECHNICIAN", "Kỹ thuật viên Bảo trì", "Phòng ban"),
            ("QA-SPECIALIST", "Chuyên viên QA/QC", "Phòng ban"),
            ("LOGISTICS-STAFF", "Nhân viên Kho & Logistics", "Phòng ban"),
        };
        var existingCodes = await db.JobPositions.Select(item => item.Code).ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);
        foreach (var definition in definitions)
        {
            if (existingCodes.Contains(definition.Code)) continue;
            db.Add(new JobPosition(DemoScenarioIds.Stable($"job-position:{definition.Code}"), definition.Code, definition.Name, definition.Level));
            existingCodes.Add(definition.Code);
        }
    }

    private async Task EnsureEmployeePersonalDetailsAsync(CancellationToken cancellationToken)
    {
        var details = new Dictionary<string, (DateOnly DateOfBirth, string Gender)>(StringComparer.OrdinalIgnoreCase)
        {
            ["NV-001"] = (new DateOnly(1992, 4, 12), "Nam"),
            ["NV-101"] = (new DateOnly(1988, 9, 23), "Nam"),
            ["NV-201"] = (new DateOnly(1994, 2, 18), "Nữ"),
            ["NV-301"] = (new DateOnly(1982, 11, 5), "Nam"),
            ["NV-401"] = (new DateOnly(1986, 7, 30), "Nam"),
        };
        var employees = await db.EmployeesSet.Where(item => item.DateOfBirth == null).ToListAsync(cancellationToken);
        foreach (var employee in employees)
        {
            if (!details.TryGetValue(employee.EmployeeNumber, out var detail)) continue;
            employee.UpdateFixedFields(
                employee.PreferredName,
                employee.DisplayName,
                employee.WorkEmail,
                employee.WorkPhone,
                employee.JobTitle,
                employee.EmploymentType,
                employee.WorkLocation,
                employee.EmploymentStartDate,
                employee.EmploymentStatus,
                detail.DateOfBirth,
                detail.Gender);
        }
    }

    private async Task EnsureEmployeePositionAssignmentsAsync(CancellationToken cancellationToken)
    {
        var employees = await db.EmployeesSet.ToListAsync(cancellationToken);
        var positions = await db.JobPositions.Where(item => item.IsActive).ToListAsync(cancellationToken);
        var positionByName = positions
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var assignedEmployeeIds = await db.PositionAssignmentsSet
            .Where(item => item.EffectiveTo == null)
            .Select(item => item.EmployeeId)
            .ToHashSetAsync(cancellationToken);

        foreach (var employee in employees)
        {
            if (assignedEmployeeIds.Contains(employee.Id)
                || !positionByName.TryGetValue(employee.JobTitle, out var position))
                continue;

            db.Add(new EmployeePositionAssignment(
                DemoScenarioIds.Stable($"employee-position:{employee.EmployeeNumber}:v1"),
                employee.Id,
                position.Id,
                employee.EmploymentStartDate,
                "Đồng bộ dữ liệu chức vụ hiện có"));
            assignedEmployeeIds.Add(employee.Id);
        }
    }

    private async Task EnsureEmployeeOrganizationAssignmentsAsync(CancellationToken cancellationToken)
    {
        var employees = await db.EmployeesSet.ToListAsync(cancellationToken);
        var nodes = await db.OrganizationNodesSet
            .ToDictionaryAsync(item => item.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var canonicalPlacement = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["NV-001"] = "OFFICE-IT",
            ["NV-101"] = "OFFICE-IT",
            ["NV-201"] = "OFFICE-HR",
            ["NV-301"] = "COMPANY",
            ["NV-401"] = "OFFICE-IT"
        };
        var assignedEmployeeIds = await db.OrganizationAssignmentsSet
            .Where(item => item.EffectiveTo == null)
            .Select(item => item.EmployeeId)
            .ToHashSetAsync(cancellationToken);

        foreach (var employee in employees)
        {
            if (canonicalPlacement.TryGetValue(employee.EmployeeNumber, out var canonicalCode)
                && nodes.TryGetValue(canonicalCode, out var canonicalNode)
                && employee.OrganizationNodeId != canonicalNode.Id
                && !assignedEmployeeIds.Contains(employee.Id))
            {
                employee.ApplyOrganizationProjection(canonicalNode.Id);
            }
            if (assignedEmployeeIds.Contains(employee.Id))
                continue;

            db.Add(new EmployeeOrganizationAssignment(
                DemoScenarioIds.Stable($"employee-organization:{employee.EmployeeNumber}:v1"),
                employee.Id,
                employee.OrganizationNodeId,
                employee.EmploymentStartDate,
                "Đồng bộ dữ liệu đơn vị hiện có"));
            assignedEmployeeIds.Add(employee.Id);
        }
    }

    private async Task EnsureOrganizationStructureAssignmentsAsync(CancellationToken cancellationToken)
    {
        var assignedNodeIds = await db.OrganizationStructureAssignmentsSet
            .Select(item => item.OrganizationNodeId)
            .ToHashSetAsync(cancellationToken);
        var nodes = await db.OrganizationNodesSet.ToListAsync(cancellationToken);
        foreach (var node in nodes.Where(item => !assignedNodeIds.Contains(item.Id)))
            db.Add(new OrganizationStructureAssignment(
                Guid.NewGuid(), node.Id, node.ParentId, node.EffectiveFrom,
                "Đồng bộ lịch sử cấu trúc tổ chức"));
    }

    private async Task EnsureDirectManagerAssignmentsAsync(CancellationToken cancellationToken)
    {
        var employees = await db.EmployeesSet
            .Join(db.OrganizationNodesSet, employee => employee.OrganizationNodeId, node => node.Id,
                (employee, node) => new { employee, node })
            .Where(item => item.employee.EmploymentStatus == "Active")
            .ToListAsync(cancellationToken);
        var currentEmployeeIds = await db.ManagerAssignmentsSet
            .Where(item => item.IsCurrent)
            .Select(item => item.EmployeeId)
            .ToHashSetAsync(cancellationToken);
        var managerByOrganization = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["OFFICE-HR"] = "NV-201",
            ["OFFICE-HR-TEAM"] = "NV-201",
            ["OFFICE-ADMIN-TEAM"] = "NV-201",
            ["OFFICE-FIN"] = "NV-009",
            ["OFFICE-SALES"] = "NV-015",
            ["OFFICE-IT"] = "NV-101",
            ["PRODUCTION"] = "NV-027",
            ["PROD-PLANT"] = "NV-027",
            ["PROD-A"] = "NV-028",
            ["PROD-B"] = "NV-035",
            ["PROD-MAINT"] = "NV-027",
            ["PROD-QA"] = "NV-027",
            ["PROD-LOG"] = "NV-027"
        };
        var director = employees.Select(item => item.employee)
            .SingleOrDefault(item => item.EmployeeNumber == "NV-301");
        if (director is null) return;

        var employeeByNumber = employees.ToDictionary(item => item.employee.EmployeeNumber, item => item.employee, StringComparer.OrdinalIgnoreCase);
        foreach (var item in employees.Where(item => item.node.NodeType != "Company" && !currentEmployeeIds.Contains(item.employee.Id)))
        {
            if (!managerByOrganization.TryGetValue(item.node.Code, out var managerNumber))
                continue;
            if (string.Equals(item.employee.EmployeeNumber, managerNumber, StringComparison.OrdinalIgnoreCase))
                managerNumber = "NV-301";
            if (!employeeByNumber.TryGetValue(managerNumber, out var manager) || manager.Id == item.employee.Id)
                continue;
            db.Add(new DirectManagerAssignment(
                DemoScenarioIds.Stable($"manager-assignment:{item.employee.EmployeeNumber}:{manager.EmployeeNumber}:v1"),
                item.employee.Id, manager.Id,
                item.employee.EmploymentStartDate, 1,
                "Khởi tạo quản lý trực tiếp theo sơ đồ tổ chức công ty"));
        }
    }

    private async Task EnsureOrganizationLeaderAssignmentsAsync(CancellationToken cancellationToken)
    {
        var company = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "COMPANY", cancellationToken);
        var office = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "OFFICE", cancellationToken);
        var production = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "PRODUCTION", cancellationToken);
        var director = await db.EmployeesSet.SingleOrDefaultAsync(item => item.EmployeeNumber == "NV-301", cancellationToken);
        var hrLead = await db.EmployeesSet.SingleOrDefaultAsync(item => item.EmployeeNumber == "NV-201", cancellationToken);
        var productionLead = await db.EmployeesSet.SingleOrDefaultAsync(item => item.EmployeeNumber == "NV-027", cancellationToken);

        if (company is not null && director is not null)
        {
            var hasCompanyLeader = await db.LeaderAssignmentsSet.AnyAsync(item => item.OrganizationNodeId == company.Id && item.LeaderRole == "Leader" && item.EffectiveTo == null, cancellationToken);
            if (!hasCompanyLeader)
                db.Add(new OrganizationLeaderAssignment(
                    DemoScenarioIds.Stable("leader:COMPANY:Leader:v1"), company.Id, director.Id,
                    "Leader", new DateOnly(2026, 1, 1), "Khởi tạo phân công lãnh đạo công ty"));
        }

        if (office is not null && hrLead is not null)
        {
            var hasOfficeLeader = await db.LeaderAssignmentsSet.AnyAsync(item => item.OrganizationNodeId == office.Id && item.LeaderRole == "Leader" && item.EffectiveTo == null, cancellationToken);
            if (!hasOfficeLeader)
                db.Add(new OrganizationLeaderAssignment(
                    DemoScenarioIds.Stable("leader:OFFICE:Leader:v1"), office.Id, hrLead.Id,
                    "Leader", new DateOnly(2026, 1, 1), "Khởi tạo phân công lãnh đạo Khối Văn phòng"));
        }

        if (production is not null && productionLead is not null)
        {
            var hasProductionLeader = await db.LeaderAssignmentsSet.AnyAsync(item => item.OrganizationNodeId == production.Id && item.LeaderRole == "Leader" && item.EffectiveTo == null, cancellationToken);
            if (!hasProductionLeader)
                db.Add(new OrganizationLeaderAssignment(
                    DemoScenarioIds.Stable("leader:PRODUCTION:Leader:v1"), production.Id, productionLead.Id,
                    "Leader", new DateOnly(2026, 1, 1), "Khởi tạo phân công lãnh đạo Khối Sản xuất"));
        }
    }

    private async Task EnsureDemoAccountLinksAsync(CancellationToken cancellationToken)
    {
        var root = await db.OrganizationNodesSet.SingleAsync(item => item.Code == "COMPANY", cancellationToken);
        var office = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "OFFICE", cancellationToken) ?? root;
        var hr = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "OFFICE-HR", cancellationToken) ?? office;
        var it = await db.OrganizationNodesSet.SingleOrDefaultAsync(item => item.Code == "OFFICE-IT", cancellationToken) ?? office;
        var definitions = new[]
        {
            (ActorType.Employee, "NV-001", "Minh Trần", "Chuyên viên IT", it.Id),
            (ActorType.Manager, "NV-101", "Quang Lê", "Trưởng phòng Công nghệ thông tin", it.Id),
            (ActorType.HR, "NV-201", "Mai Hoàng", "Trưởng phòng Nhân sự", hr.Id),
            (ActorType.Director, "NV-301", "An Nguyễn", "Tổng Giám đốc", root.Id),
            (ActorType.Admin, "NV-401", "Sơn Phạm", "Quản trị hệ thống", it.Id)
        };
        var actorEmployees = new Dictionary<ActorType, EmployeeRecord>();
        foreach (var definition in definitions)
        {
            var employee = await db.EmployeesSet.SingleOrDefaultAsync(item => item.EmployeeNumber == definition.Item2, cancellationToken);
            if (employee is null)
            {
                employee = new EmployeeRecord(
                    DemoScenarioIds.Employee(definition.Item1), definition.Item2, definition.Item3,
                    definition.Item4, "FullTime", new DateOnly(2025, 1, 1), "Active", definition.Item5);
                db.Add(employee);
                db.Add(new EmployeeOrganizationAssignment(Guid.NewGuid(), employee.Id, definition.Item5, employee.EmploymentStartDate, "Khởi tạo tài khoản demo"));
                var position = await db.JobPositions.SingleOrDefaultAsync(item => item.Name == definition.Item4, cancellationToken);
                if (position is not null)
                    db.Add(new EmployeePositionAssignment(Guid.NewGuid(), employee.Id, position.Id, employee.EmploymentStartDate, "Khởi tạo tài khoản demo"));
            }
            actorEmployees[definition.Item1] = employee;
        }
        foreach (var pair in actorEmployees)
        {
            var identity = await db.IdentitiesSet.SingleOrDefaultAsync(item => item.Id == DemoScenarioIds.Identity(pair.Key), cancellationToken);
            if (identity is not null)
            {
                identity.Relink(pair.Value.Id);
                if (!identity.IsProvisioned)
                    identity.Provision(pair.Value.Id, pair.Value.EmployeeNumber, pair.Value.EmployeeNumber);
            }
        }

    }

    private sealed record CompanyEmployeeDefinition(
        string EmployeeNumber,
        string DisplayName,
        string JobTitle,
        string OrganizationCode,
        DateOnly DateOfBirth,
        string Gender,
        string Ethnicity);

    private async Task EnsureDemoEmployeeRosterAsync(CancellationToken cancellationToken)
    {
        var nodes = await db.OrganizationNodesSet
            .ToDictionaryAsync(item => item.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var definitions = new[]
        {
            new CompanyEmployeeDefinition("NV-002", "Lê Thu Hà", "Chuyên viên Nhân sự", "OFFICE-HR-TEAM", new DateOnly(1993, 2, 14), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-003", "Phạm Quốc Bảo", "Chuyên viên Nhân sự", "OFFICE-HR-TEAM", new DateOnly(1991, 8, 22), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-004", "Vũ Ngọc Anh", "Chuyên viên Nhân sự", "OFFICE-HR-TEAM", new DateOnly(1995, 5, 6), "Nữ", "Tày"),
            new CompanyEmployeeDefinition("NV-005", "Đặng Minh Châu", "Chuyên viên Nhân sự", "OFFICE-HR-TEAM", new DateOnly(1994, 11, 19), "Nữ", "Hoa"),
            new CompanyEmployeeDefinition("NV-006", "Hoàng Văn Nam", "Chuyên viên Hành chính", "OFFICE-ADMIN-TEAM", new DateOnly(1989, 3, 12), "Nam", "Mường"),
            new CompanyEmployeeDefinition("NV-007", "Nguyễn Khánh Linh", "Chuyên viên Hành chính", "OFFICE-ADMIN-TEAM", new DateOnly(1996, 7, 28), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-008", "Trần Đức Anh", "Chuyên viên Hành chính", "OFFICE-ADMIN-TEAM", new DateOnly(1990, 12, 3), "Nam", "Nùng"),
            new CompanyEmployeeDefinition("NV-009", "Trần Đức Long", "Kế toán trưởng", "OFFICE-FIN", new DateOnly(1985, 4, 17), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-010", "Nguyễn Thị Hạnh", "Kế toán viên", "OFFICE-FIN", new DateOnly(1992, 1, 25), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-011", "Bùi Quốc Khánh", "Kế toán viên", "OFFICE-FIN", new DateOnly(1993, 9, 11), "Nam", "Tày"),
            new CompanyEmployeeDefinition("NV-012", "Lê Minh Tuấn", "Kế toán viên", "OFFICE-FIN", new DateOnly(1990, 6, 9), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-013", "Phan Thu Trang", "Kế toán viên", "OFFICE-FIN", new DateOnly(1995, 10, 2), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-014", "Đỗ Thanh Tâm", "Kế toán viên", "OFFICE-FIN", new DateOnly(1994, 3, 30), "Nam", "Khmer"),
            new CompanyEmployeeDefinition("NV-015", "Nguyễn Thành Công", "Trưởng phòng Kinh doanh", "OFFICE-SALES", new DateOnly(1987, 2, 8), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-016", "Phạm Thùy Dương", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1993, 7, 15), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-017", "Lương Hoàng Nam", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1991, 11, 21), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-018", "Đinh Mai Phương", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1996, 4, 4), "Nữ", "Thái"),
            new CompanyEmployeeDefinition("NV-019", "Hà Việt Dũng", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1992, 8, 13), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-020", "Tạ Ngọc Mai", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1995, 1, 18), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-021", "Mai Văn Huy", "Nhân viên Kinh doanh", "OFFICE-SALES", new DateOnly(1990, 5, 27), "Nam", "Hoa"),
            new CompanyEmployeeDefinition("NV-022", "Đỗ Hoàng Sơn", "Chuyên viên IT", "OFFICE-IT", new DateOnly(1994, 9, 7), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-023", "Nguyễn Hải Yến", "Chuyên viên IT", "OFFICE-IT", new DateOnly(1996, 2, 26), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-024", "Trương Minh Khoa", "Chuyên viên IT", "OFFICE-IT", new DateOnly(1991, 12, 10), "Nam", "Tày"),
            new CompanyEmployeeDefinition("NV-025", "Phan Quốc Việt", "Chuyên viên IT", "OFFICE-IT", new DateOnly(1993, 6, 5), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-026", "Lý Thanh Vân", "Chuyên viên IT", "OFFICE-IT", new DateOnly(1995, 8, 29), "Nữ", "Nùng"),
            new CompanyEmployeeDefinition("NV-027", "Vũ Văn Hùng", "Quản đốc Nhà máy", "PROD-PLANT", new DateOnly(1984, 10, 16), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-028", "Nguyễn Văn Lâm", "Tổ trưởng Sản xuất", "PROD-A", new DateOnly(1990, 2, 3), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-029", "Trần Văn Phúc", "Công nhân Sản xuất", "PROD-A", new DateOnly(1992, 7, 12), "Nam", "Mường"),
            new CompanyEmployeeDefinition("NV-030", "Lê Thị Hương", "Công nhân Sản xuất", "PROD-A", new DateOnly(1996, 11, 8), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-031", "Phạm Văn Duy", "Công nhân Sản xuất", "PROD-A", new DateOnly(1989, 5, 20), "Nam", "Thái"),
            new CompanyEmployeeDefinition("NV-032", "Hoàng Thị Lan", "Công nhân Sản xuất", "PROD-A", new DateOnly(1994, 1, 9), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-033", "Đỗ Văn Thành", "Công nhân Sản xuất", "PROD-A", new DateOnly(1991, 3, 24), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-034", "Bùi Thị Ngọc", "Công nhân Sản xuất", "PROD-A", new DateOnly(1995, 6, 17), "Nữ", "Tày"),
            new CompanyEmployeeDefinition("NV-035", "Nguyễn Văn Hòa", "Tổ trưởng Sản xuất", "PROD-B", new DateOnly(1988, 9, 2), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-036", "Phan Văn Quân", "Công nhân Sản xuất", "PROD-B", new DateOnly(1993, 4, 11), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-037", "Lê Thị Hồng", "Công nhân Sản xuất", "PROD-B", new DateOnly(1997, 2, 19), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-038", "Võ Minh Tân", "Công nhân Sản xuất", "PROD-B", new DateOnly(1990, 12, 28), "Nam", "Hoa"),
            new CompanyEmployeeDefinition("NV-039", "Đặng Văn Bình", "Công nhân Sản xuất", "PROD-B", new DateOnly(1992, 10, 6), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-040", "Trần Anh Tú", "Kỹ thuật viên Bảo trì", "PROD-MAINT", new DateOnly(1989, 7, 23), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-041", "Nguyễn Thị Hạ", "Kỹ thuật viên Bảo trì", "PROD-MAINT", new DateOnly(1994, 5, 14), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-042", "Lê Quốc Thịnh", "Kỹ thuật viên Bảo trì", "PROD-MAINT", new DateOnly(1991, 1, 31), "Nam", "Mường"),
            new CompanyEmployeeDefinition("NV-043", "Phạm Ngọc Hà", "Chuyên viên QA/QC", "PROD-QA", new DateOnly(1995, 9, 18), "Nữ", "Kinh"),
            new CompanyEmployeeDefinition("NV-044", "Đỗ Minh Quang", "Chuyên viên QA/QC", "PROD-QA", new DateOnly(1990, 4, 26), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-045", "Nguyễn Đức Thắng", "Nhân viên Kho & Logistics", "PROD-LOG", new DateOnly(1988, 6, 7), "Nam", "Kinh"),
            new CompanyEmployeeDefinition("NV-046", "Lê Ngọc Bích", "Nhân viên Kho & Logistics", "PROD-LOG", new DateOnly(1996, 10, 22), "Nữ", "Kinh"),
        };

        foreach (var definition in definitions)
        {
            if (await db.EmployeesSet.AnyAsync(item => item.EmployeeNumber == definition.EmployeeNumber, cancellationToken))
                continue;
            if (!nodes.TryGetValue(definition.OrganizationCode, out var organization))
                throw new InvalidOperationException($"Không tìm thấy đơn vị seed {definition.OrganizationCode}.");

            db.Add(new EmployeeRecord(
                DemoScenarioIds.Stable($"employee:company:{definition.EmployeeNumber}"),
                definition.EmployeeNumber,
                definition.DisplayName,
                definition.JobTitle,
                "FullTime",
                new DateOnly(2025, 1, 1),
                "Active",
                organization.Id,
                definition.DateOfBirth,
                definition.Gender,
                definition.Ethnicity));
        }
    }

    private async Task EnsurePayrollSeedAsync(CancellationToken cancellationToken)
    {
        var employees = await db.EmployeesSet.ToListAsync(cancellationToken);
        foreach (var employee in employees)
        {
            foreach (var (year, month, gross, deductions, net) in new[]
            {
                (2026, 6, 32000000m, 3575000m, 28425000m),
                (2026, 5, 31500000m, 3650000m, 27850000m)
            })
            {
                if (await db.PayslipRecords.AnyAsync(item => item.EmployeeId == employee.Id && item.Year == year && item.Month == month, cancellationToken))
                    continue;
                var start = new DateOnly(year, month, 1);
                var end = start.AddMonths(1).AddDays(-1);
                db.Add(new PayslipRecord(
                    DemoScenarioIds.Stable($"payslip:{employee.EmployeeNumber}:{year}-{month:00}"),
                    employee.Id, year, month, start, end, gross, deductions, net,
                    "Published", new DateTimeOffset(year, month, Math.Min(5, end.Day), 9, 0, 0, TimeSpan.FromHours(7))));
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsurePersonalPermissionsAsync(CancellationToken cancellationToken)
    {
        await EnsureOrganizationScopeNodesAsync(cancellationToken);
        var notificationCodes = new[]
        {
            "notification.view_self", "notification.mark_self",
            "notification.broadcast", "notification.delivery_view",
            "notification.delivery_retry"
        };
        foreach (var code in notificationCodes)
        {
            if (!await db.PermissionCatalog.AnyAsync(item => item.CanonicalCode == code, cancellationToken))
                db.Add(new PermissionCatalogEntry(
                    DemoScenarioIds.Stable($"permission:{code}"), code,
                    CapabilityFor(code), "core-v1"));
        }
        await db.SaveChangesAsync(cancellationToken);
        var notificationPermissionIds = await db.PermissionCatalog
            .Where(item => notificationCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var actor in Enum.GetValues<ActorType>())
        {
            foreach (var code in new[]
                     {
                         "notification.view_self", "notification.mark_self"
                     })
            {
                if (!notificationPermissionIds.TryGetValue(code, out var permissionId)) continue;
                var profileId = DemoScenarioIds.Profile(actor);
                if (!await db.PermissionProfileEntries.AnyAsync(item =>
                        item.ProfileId == profileId && item.PermissionId == permissionId,
                        cancellationToken))
                    db.Add(new PermissionProfileEntry(
                        DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"),
                        profileId, permissionId));
            }
        }
        foreach (var code in new[] { "notification.delivery_view", "notification.delivery_retry" })
        {
            if (!notificationPermissionIds.TryGetValue(code, out var permissionId)) continue;
            var profileId = DemoScenarioIds.Profile(ActorType.Admin);
            if (!await db.PermissionProfileEntries.AnyAsync(item =>
                    item.ProfileId == profileId && item.PermissionId == permissionId,
                    cancellationToken))
                db.Add(new PermissionProfileEntry(
                    DemoScenarioIds.Stable($"profile-entry:Admin:{code}"),
                    profileId, permissionId));
        }
        if (notificationPermissionIds.TryGetValue("notification.broadcast", out var broadcastPermissionId))
        {
            var profileId = DemoScenarioIds.Profile(ActorType.HR);
            if (!await db.PermissionProfileEntries.AnyAsync(item =>
                    item.ProfileId == profileId && item.PermissionId == broadcastPermissionId,
                    cancellationToken))
                db.Add(new PermissionProfileEntry(
                    DemoScenarioIds.Stable("profile-entry:HR:notification.broadcast"),
                    profileId, broadcastPermissionId));
        }
        await db.SaveChangesAsync(cancellationToken);
        var reportingByActor = new Dictionary<ActorType, string[]>
        {
            [ActorType.Employee] = ["dashboard.view_self"],
            [ActorType.Manager] = ["dashboard.view_scope", "report.run", "report.employee_view", "report.attendance_view", "report.leave_view", "report.overtime_view"],
            [ActorType.HR] = ["dashboard.view_scope", "report.run", "report.employee_view", "report.employee_export", "report.attendance_view", "report.attendance_export", "report.leave_view", "report.leave_export", "report.overtime_view", "report.overtime_export", "report.payroll_summary", "report.payroll_detail", "report.payroll_export", "report.audit_view"],
            [ActorType.Director] = ["dashboard.view_company", "report.run", "report.payroll_summary", "employee.view_scope"],
            [ActorType.Admin] = ["dashboard.view_technical"]
        };
        var reportingCodes = reportingByActor.Values.SelectMany(x => x).Distinct().ToArray();
        foreach (var code in reportingCodes)
        {
            if (!await db.PermissionCatalog.AnyAsync(item => item.CanonicalCode == code, cancellationToken))
                db.Add(new PermissionCatalogEntry(DemoScenarioIds.Stable($"permission:{code}"), code, "CAP-REP-004", "locked-v1"));
        }
        await db.SaveChangesAsync(cancellationToken);
        var reportingPermissionIds = await db.PermissionCatalog.Where(item => reportingCodes.Contains(item.CanonicalCode)).ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var (actor, codes) in reportingByActor)
        {
            foreach (var code in codes)
            {
                var permissionId = reportingPermissionIds[code];
                var profileId = DemoScenarioIds.Profile(actor);
                if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == profileId && item.PermissionId == permissionId, cancellationToken))
                    db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), profileId, permissionId));
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        var aiByActor = new Dictionary<ActorType, string[]>
        {
            [ActorType.Employee] = ["ai.catalog_view", "ai.assistant_use"],
            [ActorType.Manager] = ["ai.catalog_view", "ai.assistant_use"],
            [ActorType.HR] = ["ai.catalog_view", "ai.assistant_use", "ai.analysis_run", "ai.insight_view_scope", "ai.insight_review", "ai.model_manage", "ai.audit_view"],
            [ActorType.Director] = ["ai.catalog_view", "ai.assistant_use", "ai.analysis_run", "ai.insight_view_scope", "ai.insight_review"],
            [ActorType.Admin] = ["ai.model_manage", "ai.audit_view"]
        };
        var aiCodes = aiByActor.Values.SelectMany(x => x).Distinct().ToArray();
        foreach (var code in aiCodes)
            if (!await db.PermissionCatalog.AnyAsync(item => item.CanonicalCode == code, cancellationToken))
                db.Add(new PermissionCatalogEntry(DemoScenarioIds.Stable($"permission:{code}"), code, "CAP-AI-001", "locked-v1"));
        await db.SaveChangesAsync(cancellationToken);
        var aiPermissionIds = await db.PermissionCatalog.Where(item => aiCodes.Contains(item.CanonicalCode)).ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var (actor, codes) in aiByActor)
            foreach (var code in codes)
            {
                var permissionId = aiPermissionIds[code]; var profileId = DemoScenarioIds.Profile(actor);
                if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == profileId && item.PermissionId == permissionId, cancellationToken))
                    db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), profileId, permissionId));
            }
        await db.SaveChangesAsync(cancellationToken);
        var personalCodes = new[]
        {
            "account.view_self", "employee.view_self", "leave.view_self", "leave.submit", "leave.edit_returned",
            "leave.cancel_pending", "payslip.view_self"
        };
        var permissionIds = await db.PermissionCatalog
            .Where(item => personalCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var actor in new[] { ActorType.Manager, ActorType.HR, ActorType.Director })
        {
            var profileId = DemoScenarioIds.Profile(actor);
            foreach (var code in personalCodes)
            {
                if (!permissionIds.TryGetValue(code, out var permissionId)) continue;
                if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == profileId && item.PermissionId == permissionId, cancellationToken))
                    db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), profileId, permissionId));
            }
        }
        var selfAttendanceCodes = new[] { "attendance.check", "attendance.view_self", "attendance.explain" };
        var selfAttendancePermissionIds = await db.PermissionCatalog
            .Where(item => selfAttendanceCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var actor in new[] { ActorType.Manager, ActorType.HR })
        {
            foreach (var code in selfAttendanceCodes)
            {
                if (!selfAttendancePermissionIds.TryGetValue(code, out var permissionId)) continue;
                if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(actor) && item.PermissionId == permissionId, cancellationToken))
                    db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), DemoScenarioIds.Profile(actor), permissionId));
            }
        }
        if (selfAttendancePermissionIds.TryGetValue("attendance.view_self", out var directorViewSelfId)
            && !await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.Director) && item.PermissionId == directorViewSelfId, cancellationToken))
            db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable("profile-entry:Director:attendance.view_self"), DemoScenarioIds.Profile(ActorType.Director), directorViewSelfId));
        var adminAttendanceEntries = await db.PermissionProfileEntries
            .Where(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.Admin)
                && selfAttendancePermissionIds.Values.Contains(item.PermissionId))
            .ToListAsync(cancellationToken);
        db.PermissionProfileEntries.RemoveRange(adminAttendanceEntries);
        var attendancePermissionIds = await db.PermissionCatalog
            .Where(item => item.CanonicalCode.StartsWith("attendance."))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var directorAttendanceEntries = await db.PermissionProfileEntries
            .Where(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.Director)
                && attendancePermissionIds.Contains(item.PermissionId)
                && item.PermissionId != directorViewSelfId)
            .ToListAsync(cancellationToken);
        db.PermissionProfileEntries.RemoveRange(directorAttendanceEntries);
        var hrOrganizationCodes = new[] { "organization.create", "organization.update", "organization.assign_manager" };
        var hrPermissionIds = await db.PermissionCatalog
            .Where(item => hrOrganizationCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var code in hrOrganizationCodes)
        {
            if (!hrPermissionIds.TryGetValue(code, out var permissionId)) continue;
            if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.HR) && item.PermissionId == permissionId, cancellationToken))
                db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:HR:{code}"), DemoScenarioIds.Profile(ActorType.HR), permissionId));
        }
        var managementCodes = new[]
        {
            "organization.view_history", "organization.move", "organization.inactivate",
            "organization.reactivate", "organization.assign_employee", "organization.assign_leader",
            "job_position.view", "job_position.view_history", "job_position.create",
            "job_position.update", "job_position.deactivate", "job_position.reactivate",
            "employee.deactivate", "employee.reactivate", "employee.assign_position", "employee.view_history",
            "employee.face_enroll", "employee.import", "employee.export"
            , "attendance.resolve_exception", "attendance.export"
            , "attendance.period_create", "attendance.view_history", "attendance.view_audit"
            , "shift.view", "shift.create", "shift.update", "shift.inactivate", "shift.reactivate", "shift.view_history"
            , "shift_schedule.view"
            , "shift_schedule.create", "shift_schedule.update", "shift_schedule.inactivate", "shift_schedule.reactivate"
            , "policy.view", "policy.view_history", "policy.create", "policy.update", "policy.update_draft", "policy.create_version"
            , "policy.submit", "policy.approve", "policy.reject", "policy.publish", "policy.suspend", "policy.reactivate", "policy.cancel", "policy.simulate"
            , "reports.strategic"
            , "payroll.view_summary", "payroll.view_history", "payroll.open", "payroll.synchronize"
            , "payroll.calculate", "payroll.review", "payroll.finalize", "payroll.reopen", "payroll.export"
            , "workflow.view", "workflow.view_history", "workflow.create", "workflow.create_version"
            , "workflow.update_draft", "workflow.validate", "workflow.simulate", "workflow.approve"
            , "workflow.activate", "workflow.inactivate", "workflow.view_instances", "workflow.reconcile", "workflow.view_audit"
            , "approval.view_inbox", "approval.view_scope", "approval.view_history", "approval.view_escalation", "approval.send_reminder"
        };
        var accountManagementCodes = new[]
        {
            "account.view", "account.provision", "account.lock", "account.unlock",
            "account.reset_password", "permission_catalog.view", "iam.audit_view"
        };
        foreach (var code in accountManagementCodes)
        {
            if (await db.PermissionCatalog.AnyAsync(item => item.CanonicalCode == code, cancellationToken))
                continue;
            db.Add(new PermissionCatalogEntry(
                DemoScenarioIds.Stable($"permission:{code}"),
                code,
                CapabilityFor(code),
                "core-v1"));
        }
        foreach (var code in managementCodes)
        {
            if (await db.PermissionCatalog.AnyAsync(item => item.CanonicalCode == code, cancellationToken))
                continue;
            db.Add(new PermissionCatalogEntry(
                DemoScenarioIds.Stable($"permission:{code}"),
                code,
                CapabilityFor(code),
                "core-v1"));
        }
        // Persist newly introduced catalog rows before querying their IDs; EF
        // database queries do not include Added entities in the change tracker.
        await db.SaveChangesAsync(cancellationToken);
        var accountPermissionIds = await db.PermissionCatalog
            .Where(item => accountManagementCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var code in accountManagementCodes)
        {
            if (!accountPermissionIds.TryGetValue(code, out var permissionId))
                continue;
            if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.Admin) && item.PermissionId == permissionId, cancellationToken))
                db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:Admin:{code}"), DemoScenarioIds.Profile(ActorType.Admin), permissionId));
        }
        await db.SaveChangesAsync(cancellationToken);
        var managementPermissionIds = await db.PermissionCatalog
            .Where(item => managementCodes.Contains(item.CanonicalCode))
            .ToDictionaryAsync(item => item.CanonicalCode, item => item.Id, cancellationToken);
        foreach (var code in managementCodes)
        {
            if (!managementPermissionIds.TryGetValue(code, out var permissionId))
                continue;
            if (code == "policy.view")
            {
                foreach (var actor in Enum.GetValues<ActorType>())
                {
                    if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(actor) && item.PermissionId == permissionId, cancellationToken))
                        db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), DemoScenarioIds.Profile(actor), permissionId));
                }
            }
            if (code == "policy.view_history")
            {
                foreach (var actor in new[] { ActorType.HR, ActorType.Admin })
                {
                    if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(actor) && item.PermissionId == permissionId, cancellationToken))
                        db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), DemoScenarioIds.Profile(actor), permissionId));
                }
            }
            if (code == "job_position.view" || code == "organization.view_history"
                || code == "shift.view" || code == "shift_schedule.view"
                || code == "attendance.view_history")
            {
                var actors = code is "shift.view" or "shift_schedule.view"
                    ? new[] { ActorType.Employee, ActorType.Manager, ActorType.Director }
                    : new[] { ActorType.Manager };
                foreach (var actor in actors)
                {
                    if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(actor) && item.PermissionId == permissionId, cancellationToken))
                        db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:{actor}:{code}"), DemoScenarioIds.Profile(actor), permissionId));
                }
            }
            if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.HR) && item.PermissionId == permissionId, cancellationToken))
                db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:HR:{code}"), DemoScenarioIds.Profile(ActorType.HR), permissionId));
        }
        foreach (var actorGrant in new[]
        {
            (ActorType.Manager, "approval.view_inbox"),
            (ActorType.Manager, "approval.view_scope"),
            (ActorType.Manager, "approval.view_history"),
            (ActorType.Director, "approval.view_escalation"),
            (ActorType.Director, "approval.send_reminder")
        })
        {
            if (!managementPermissionIds.TryGetValue(actorGrant.Item2, out var permissionId))
                continue;
            var profileId = DemoScenarioIds.Profile(actorGrant.Item1);
            if (!await db.PermissionProfileEntries.AnyAsync(item =>
                    item.ProfileId == profileId && item.PermissionId == permissionId,
                    cancellationToken))
                db.Add(new PermissionProfileEntry(
                    DemoScenarioIds.Stable($"profile-entry:{actorGrant.Item1}:{actorGrant.Item2}"),
                    profileId, permissionId));
        }
        // Existing development databases may already contain the old policy
        // catalog, but not the newer lifecycle permissions. Keep the HR demo
        // profile synchronized so the UI can exercise the full policy flow
        // after an upgrade without requiring a database reset.
        var hrPolicyCodes = managementCodes
            .Where(code => code.StartsWith("policy.", StringComparison.Ordinal))
            .ToArray();
        foreach (var code in hrPolicyCodes)
        {
            if (!managementPermissionIds.TryGetValue(code, out var permissionId))
                continue;
            if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.HR) && item.PermissionId == permissionId, cancellationToken))
                db.Add(new PermissionProfileEntry(DemoScenarioIds.Stable($"profile-entry:HR:{code}:lifecycle"), DemoScenarioIds.Profile(ActorType.HR), permissionId));
        }
        // Upgrade existing development databases so the Director can consume
        // the live strategic attendance summary without resetting data.
        if (managementPermissionIds.TryGetValue("reports.strategic", out var strategicReportsPermissionId)
            && !await db.PermissionProfileEntries.AnyAsync(item =>
                item.ProfileId == DemoScenarioIds.Profile(ActorType.Director)
                && item.PermissionId == strategicReportsPermissionId, cancellationToken))
        {
            db.Add(new PermissionProfileEntry(
                DemoScenarioIds.Stable("profile-entry:Director:reports.strategic"),
                DemoScenarioIds.Profile(ActorType.Director),
                strategicReportsPermissionId));
        }
        var adminBusinessCodes = new[]
        {
            "organization.create", "organization.update", "organization.assign_manager",
            "organization.move", "organization.inactivate", "organization.reactivate",
            "organization.assign_employee", "organization.assign_leader"
        };
        var adminBusinessPermissionIds = await db.PermissionCatalog
            .Where(item => adminBusinessCodes.Contains(item.CanonicalCode))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var adminBusinessEntries = await db.PermissionProfileEntries
            .Where(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.Admin)
                && adminBusinessPermissionIds.Contains(item.PermissionId))
            .ToListAsync(cancellationToken);
        db.PermissionProfileEntries.RemoveRange(adminBusinessEntries);
        var employeeCreate = await db.PermissionCatalog.SingleOrDefaultAsync(item => item.CanonicalCode == "employee.create", cancellationToken);
        if (employeeCreate is null)
        {
            employeeCreate = new PermissionCatalogEntry(
                DemoScenarioIds.Stable("permission:employee.create"),
                "employee.create",
                CapabilityFor("employee.create"),
                "core-v1");
            db.Add(employeeCreate);
            await db.SaveChangesAsync(cancellationToken);
        }
        if (!await db.PermissionProfileEntries.AnyAsync(item => item.ProfileId == DemoScenarioIds.Profile(ActorType.HR) && item.PermissionId == employeeCreate.Id, cancellationToken))
            db.Add(new PermissionProfileEntry(
                DemoScenarioIds.Stable("profile-entry:HR:employee.create"),
                DemoScenarioIds.Profile(ActorType.HR),
                employeeCreate.Id));
        // Một nhân viên chỉ có một tài khoản DB chính thức. Các identity phụ
        // trước đây phục vụ demo đa vai trò nhưng tạo trùng EmployeeId và
        // không còn phù hợp với ràng buộc tài khoản thật.
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureOrganizationScopeNodesAsync(CancellationToken cancellationToken)
    {
        var scope = await db.OrganizationScopeVersions.SingleAsync(item => item.Id == DemoScenarioIds.Scope, cancellationToken);
        var scopedNodeIds = await db.OrganizationScopeNodesSet
            .Where(item => item.ScopeVersionId == scope.Id)
            .Select(item => item.OrganizationNodeId)
            .ToHashSetAsync(cancellationToken);
        var nodes = await db.OrganizationNodesSet.ToListAsync(cancellationToken);
        foreach (var node in nodes.Where(item => !scopedNodeIds.Contains(item.Id)))
            db.Add(new OrganizationScopeNode(Guid.NewGuid(), scope.Id, node.Id));
    }

    private static EmployeeRecord Employee(
        ActorType actor, string number, string name, string title, Guid nodeId)
    {
        var detail = actor switch
        {
            ActorType.Employee => (new DateOnly(1992, 4, 12), "Nam", "Kinh"),
            ActorType.Manager => (new DateOnly(1988, 9, 23), "Nam", "Tày"),
            ActorType.HR => (new DateOnly(1994, 2, 18), "Nữ", "Kinh"),
            ActorType.Director => (new DateOnly(1982, 11, 5), "Nam", "Hoa"),
            ActorType.Admin => (new DateOnly(1986, 7, 30), "Nam", "Mường"),
            _ => (new DateOnly(1990, 1, 1), "Khác", "Khác")
        };
        return new EmployeeRecord(
            DemoScenarioIds.Employee(actor), number, name, title, "FullTime",
            new DateOnly(2025, 1, 1), "Active", nodeId, detail.Item1, detail.Item2, detail.Item3);
    }

    private static Dictionary<ActorType, string[]> PermissionSets() => new()
    {
        [ActorType.Employee] =
        [
            "account.view_self", "employee.view_self", "organization.view", "job_position.view",
            "shift.view", "shift_schedule.view",
            "policy.view", "calendar.view",
            "compensation.view_self",
            "overtime.view_self",
            "attendance.check", "attendance.view_self", "attendance.explain",
            "employee_face.enroll",
            "leave.view_self", "leave.submit", "leave.edit_returned",
            "leave.cancel_pending", "payslip.view_self"
        ],
        [ActorType.Manager] =
        [
            "account.view_self", "employee.view_self", "organization.view", "organization.view_history", "employee.view_scope",
            "job_position.view",
            "shift.view", "shift_schedule.view",
            "policy.view", "calendar.view",
            "overtime.view_scope", "overtime.create_for_report", "overtime.submit", "overtime.view_history",
            "attendance.view_scope", "attendance.view_history", "attendance.confirm_exception",
            "leave.view_scope", "leave.approve_manager"
        ],
        [ActorType.HR] =
        [
            "account.view_self", "employee.view_self", "organization.view", "organization.create", "organization.update", "organization.assign_manager", "employee.view_scope",
            "shift.view", "shift.create", "shift.update", "shift.inactivate", "shift.reactivate", "shift.view_history",
            "shift_schedule.view", "shift_schedule.create", "shift_schedule.update", "shift_schedule.inactivate", "shift_schedule.reactivate",
            "employee.create", "employee.update_fixed_fields", "attendance.view_scope", "attendance.view_self", "attendance.check", "attendance.explain",
            "attendance.adjust", "attendance.export", "attendance.resolve_exception", "attendance.close", "attendance.reopen",
            "attendance.period_create", "attendance.view_history", "attendance.view_audit",
            "leave.view_scope", "leave.approve_hr", "leave.manage_balance"
            , "overtime.view_scope", "overtime.approve_hr", "overtime.view_history", "overtime.add_information"
            , "organization.view_history", "organization.move", "organization.inactivate", "organization.reactivate"
            , "organization.assign_employee", "organization.assign_leader"
            , "job_position.view", "job_position.view_history", "job_position.create", "job_position.update", "job_position.deactivate", "job_position.reactivate"
            , "employee.deactivate", "employee.reactivate", "employee.assign_position", "employee.view_history"
            , "employee.import", "employee.export"
            , "attendance.export", "attendance.resolve_exception"
            , "policy.view", "policy.view_history", "policy.create", "policy.update", "policy.update_draft", "policy.create_version", "policy.submit", "policy.approve", "policy.reject", "policy.publish", "policy.suspend", "policy.reactivate", "policy.cancel", "policy.simulate"
            , "calendar.view", "calendar.view_history", "calendar.create", "calendar.update_draft", "calendar.validate", "calendar.preview_impact", "calendar.publish", "calendar.create_revision", "calendar.view_audit"
            , "formula.view", "formula.view_history", "formula.component_create", "formula.create", "formula.create_version", "formula.update_draft", "formula.validate", "formula.simulate", "formula.approve", "formula.activate", "formula.inactivate", "formula.cancel"
            , "compensation.view", "compensation.create", "compensation.validate", "compensation.activate", "compensation.cancel"
            , "compensation.view_history"
        ],
        [ActorType.Director] = ["account.view_self", "employee.view_self", "employee.view_scope", "organization.view", "job_position.view", "shift.view", "shift_schedule.view", "policy.view", "calendar.view", "attendance.view_self", "reports.strategic"],
        [ActorType.Admin] =
        [
            "account.view_self", "access_context.view", "access_context.configure",
            "access_context.activate", "organization.view", "account.view", "account.provision", "account.lock", "account.unlock",
            "policy.view", "policy.view_history"
        ]
    };

    private static string CapabilityFor(string permission) =>
        permission.Split('.')[0] switch
        {
            "notification" => "CAP-NOT-001",
            "account" or "access_context" or "organization" => "CAP-REQ-001",
            "iam" => "CAP-REQ-010",
            "employee" => "CAP-REP-001",
            "shift" => "CAP-REQ-005",
            "attendance" => "CAP-REQ-005",
            "leave" => "CAP-REQ-004",
            "formula" => "CAP-REP-003",
            "compensation" => "CAP-REP-003",
            _ => "CAP-REQ-001"
        };
}
