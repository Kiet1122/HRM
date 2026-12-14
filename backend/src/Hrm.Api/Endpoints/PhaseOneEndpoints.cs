using Hrm.Application.Access;
using Hrm.Application.Employees;
using Hrm.Application.Organization;
using Hrm.Domain.Employees;
using Hrm.Infrastructure.Persistence;
using Hrm.Domain.Organization;

namespace Hrm.Api.Endpoints;

public static class PhaseOneEndpoints
{
    public static RouteGroupBuilder MapPhaseOneEndpoints(this RouteGroupBuilder api)
    {
        MapAccessContext(api);
        MapOrganization(api);
        MapEmployees(api);
        MapEmployeeImportExport(api);
        MapJobPositions(api);
        return api;
    }

    private static void MapEmployeeImportExport(RouteGroupBuilder api)
    {
        api.MapGet("/employees/import-template", (EmployeeImportExportUseCases useCases) =>
                Results.File(
                    useCases.Template(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "HRM_Employee_Import_Template.xlsx"))
            .RequireAuthorization(CanonicalPermissions.EmployeeImport);

        api.MapGet("/employees/export", async (
                EmployeeImportExportUseCases useCases,
                HrmDbContext db,
                HttpContext http,
                CancellationToken cancellationToken,
                string? search,
                string? status) =>
            {
                var file = useCases.Export(search, status, http.TraceIdentifier);
                await db.SaveChangesAsync(cancellationToken);
                return Results.File(
                    file,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"HRM_Employees_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx");
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeExport);

        api.MapPost("/employees/import", async (
                IFormFile? file,
                HttpContext http,
                EmployeeImportExportUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                if (file is null || file.Length == 0)
                    return Results.BadRequest(new { code = "FILE_REQUIRED", detail = "Phải chọn file Excel để import." });
                if (file.Length > 10 * 1024 * 1024)
                    return Results.BadRequest(new { code = "FILE_TOO_LARGE", detail = "File import không được vượt quá 10 MB." });

                await using var stream = file.OpenReadStream();
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer, cancellationToken);
                var command = new { fileName = file.FileName, length = file.Length };
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.ImportAsync(buffer.ToArray(), file.FileName, envelope, cancellationToken);
                return Results.Ok(result);
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeImport)
            .DisableAntiforgery();
    }

    private static void MapJobPositions(RouteGroupBuilder api)
    {
        api.MapGet("/job-positions", (
                JobPositionUseCases useCases,
                string? search,
                bool? active) =>
                Results.Ok(new { items = useCases.List(search, active), hasMore = false }))
            .RequireAuthorization(CanonicalPermissions.JobPositionView);

        api.MapGet("/job-positions/{id:guid}", (Guid id, JobPositionUseCases useCases) =>
                Results.Ok(useCases.Get(id)))
            .RequireAuthorization(CanonicalPermissions.JobPositionView);

        api.MapGet("/job-positions/{id:guid}/history", (
                Guid id,
                HrmDbContext db) =>
                Results.Ok(new
                {
                    items = db.ActivityHistorySet
                        .Where(item => item.AggregateType == nameof(JobPosition) && item.AggregateId == id)
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ToList(),
                    versions = db.Set<JobPositionHistory>()
                        .Where(item => item.JobPositionId == id)
                        .OrderByDescending(item => item.ChangedAtUtc)
                        .ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.JobPositionViewHistory);

        api.MapPost("/job-positions", async (
                CreateJobPositionCommand command,
                HttpContext http,
                JobPositionUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.CreateAsync(command, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/job-positions/{result.Position.Id}",
                    new { position = result.Position, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.JobPositionCreate);

        api.MapPatch("/job-positions/{id:guid}", async (
                Guid id,
                UpdateJobPositionCommand command,
                HttpContext http,
                JobPositionUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.UpdateAsync(id, command, envelope, cancellationToken);
                return Results.Ok(new { position = result.Position, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.JobPositionUpdate);

        api.MapPost("/job-positions/{id:guid}/inactivate", async (
                Guid id,
                JobPositionLifecycleCommand command,
                HttpContext http,
                JobPositionUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.InactivateAsync(id, command, envelope, cancellationToken);
                return Results.Ok(new { position = result.Position, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.JobPositionDeactivate);

        api.MapPost("/job-positions/{id:guid}/reactivate", async (
                Guid id,
                JobPositionLifecycleCommand command,
                HttpContext http,
                JobPositionUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ReactivateAsync(id, command, envelope, cancellationToken);
                return Results.Ok(new { position = result.Position, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.JobPositionReactivate);
    }

    private static void MapAccessContext(RouteGroupBuilder api)
    {
        api.MapGet("/access-contexts", (AccessContextUseCases useCases, int? pageSize) =>
                Results.Ok(new
                {
                    items = useCases.List(pageSize ?? 25),
                    hasMore = false
                }))
            .RequireAuthorization(CanonicalPermissions.AccessContextView);

        api.MapGet("/access-contexts/{identityId:guid}",
                (Guid identityId, AccessContextUseCases useCases) =>
                    Results.Ok(useCases.Get(identityId)))
            .RequireAuthorization(CanonicalPermissions.AccessContextView);

        api.MapPut("/access-contexts/{identityId:guid}", async (
                Guid identityId,
                ConfigureAccessContextCommand command,
                HttpContext http,
                AccessContextUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ConfigureAsync(
                    identityId, command, envelope, cancellationToken);
                return Results.Ok(new { context = result.Context, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AccessContextConfigure);

        api.MapPost("/access-contexts/{identityId:guid}/activate", async (
                Guid identityId,
                HttpContext http,
                AccessContextUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var command = new { identityId, action = "activate" };
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ActivateAsync(
                    identityId, envelope, cancellationToken);
                return Results.Ok(new { context = result.Context, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.AccessContextActivate);
    }

    private static void MapOrganization(RouteGroupBuilder api)
    {
        api.MapGet("/organization/nodes", (
                ICurrentAccessContext current,
                OrganizationUseCases useCases) =>
            {
                var context = current.GetRequired();
                return Results.Ok(new
                {
                    items = useCases.ListScoped(context.ScopeVersionId),
                    hasMore = false
                });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationView);

        api.MapGet("/organization/nodes/{nodeId:guid}", (
                Guid nodeId,
                ICurrentAccessContext current,
                OrganizationUseCases useCases) =>
            {
                var context = current.GetRequired();
                return Results.Ok(useCases.GetScoped(context.ScopeVersionId, nodeId));
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationView);

        api.MapGet("/organization/nodes/{nodeId:guid}/history", (
                Guid nodeId,
                HrmDbContext db) =>
                Results.Ok(new
                {
                    items = db.ActivityHistorySet
                        .Where(item => item.AggregateType == nameof(OrganizationNode) && item.AggregateId == nodeId)
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ToList(),
                    assignments = db.Set<OrganizationStructureAssignment>()
                        .Where(item => item.OrganizationNodeId == nodeId)
                        .OrderByDescending(item => item.EffectiveFrom)
                        .ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.OrganizationViewHistory);

        api.MapPost("/organization/nodes", async (
                CreateOrganizationNodeCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.CreateAsync(command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/organization/nodes/{result.Node.Id}",
                    new { node = result.Node, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationCreate);

        api.MapPatch("/organization/nodes/{nodeId:guid}", async (
                Guid nodeId,
                UpdateOrganizationNodeCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.UpdateAsync(
                    nodeId, command, envelope, cancellationToken);
                return Results.Ok(new { node = result.Node, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationUpdate);

        api.MapPost("/organization/nodes/{nodeId:guid}/move", async (
                Guid nodeId,
                MoveOrganizationNodeCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.MoveAsync(nodeId, command, envelope, cancellationToken);
                return Results.Ok(new { node = result.Node, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationMove);

        api.MapPost("/organization/nodes/{nodeId:guid}/inactivate", async (
                Guid nodeId,
                OrganizationNodeLifecycleCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.InactivateAsync(nodeId, command, envelope, cancellationToken);
                return Results.Ok(new { node = result.Node, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationInactivate);

        api.MapPost("/organization/nodes/{nodeId:guid}/reactivate", async (
                Guid nodeId,
                OrganizationNodeLifecycleCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ReactivateAsync(nodeId, command, envelope, cancellationToken);
                return Results.Ok(new { node = result.Node, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationReactivate);

        api.MapGet("/organization/leader-assignments", (HrmDbContext db) =>
                Results.Ok(new
                {
                    items = (from assignment in db.LeaderAssignmentsSet
                             join employee in db.EmployeesSet on assignment.EmployeeId equals employee.Id
                             join node in db.OrganizationNodesSet on assignment.OrganizationNodeId equals node.Id
                             orderby node.Name, assignment.LeaderRole
                             select new
                             {
                                 assignment.Id,
                                 assignment.OrganizationNodeId,
                                 organizationName = node.Name,
                                 assignment.EmployeeId,
                                 employeeName = employee.DisplayName,
                                 assignment.LeaderRole,
                                 assignment.EffectiveFrom,
                                 assignment.EffectiveTo,
                                 reason = assignment.ChangeReason,
                                 assignment.Version
                             }).ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.OrganizationView);

        api.MapGet("/organization/manager-assignments", (HrmDbContext db, ICurrentAccessContext current) =>
                Results.Ok(new
                {
                    items = (from assignment in db.ManagerAssignmentsSet
                             join employee in db.EmployeesSet on assignment.EmployeeId equals employee.Id
                             join manager in db.EmployeesSet on assignment.ManagerEmployeeId equals manager.Id
                             join scopeNode in db.OrganizationScopeNodesSet on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                             where scopeNode.ScopeVersionId == current.GetRequired().ScopeVersionId
                             orderby employee.DisplayName, assignment.EffectiveFrom descending
                             select new
                             {
                                 assignment.Id,
                                 assignment.EmployeeId,
                                 employeeName = employee.DisplayName,
                                 assignment.ManagerEmployeeId,
                                 managerName = manager.DisplayName,
                                 assignment.EffectiveFrom,
                                 assignment.EffectiveTo,
                                 assignment.IsCurrent,
                                 assignment.ChangeReason,
                                 assignment.Revision
                             }).ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.OrganizationView);

        api.MapPost("/organization/employee-assignments", async (
                AssignEmployeeOrganizationCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.AssignEmployeeAsync(command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/organization/employee-assignments/{result.Assignment.Id}",
                    new { assignment = result.Assignment, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationAssignEmployee);

        api.MapPost("/organization/leader-assignments", async (
                AssignOrganizationLeaderCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.AssignLeaderAsync(command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/organization/leader-assignments/{result.Assignment.Id}",
                    new { assignment = result.Assignment, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationAssignLeader);

        api.MapPost("/organization/manager-assignments", async (
                AssignDirectManagerCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.AssignManagerAsync(
                    command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/organization/manager-assignments/{result.Assignment.Id}",
                    new
                    {
                        assignment = ToManagerAssignment(result.Assignment),
                        receipt = result.Receipt
                    });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationAssignManager);
    }

    private static void MapEmployees(RouteGroupBuilder api)
    {
        api.MapPost("/employees", async (
                CreateEmployeeCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.CreateAsync(command, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/employees/{result.Employee.Id}", new
                {
                    employee = result.Employee,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeCreate);

        api.MapGet("/employees/me", (EmployeeUseCases useCases) =>
                Results.Ok(useCases.GetSelf()))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewSelf);

        api.MapGet("/employees", (EmployeeUseCases useCases, int? page, int? pageSize, string? sortBy, string? sortDirection, string? search, string? status) =>
            {
                var currentPage = page ?? 1;
                var size = pageSize ?? 25;
                var result = useCases.ListScoped(currentPage, size, sortBy, sortDirection, search, status);
                return Results.Ok(new { items = result.Items, hasMore = currentPage * size < result.TotalCount, totalCount = result.TotalCount, activeCount = result.ActiveCount, inactiveCount = result.TotalCount - result.ActiveCount });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeViewScope);

        api.MapGet("/employees/{employeeId:guid}",
                (Guid employeeId, EmployeeUseCases useCases) =>
                    Results.Ok(useCases.GetScoped(employeeId)))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewScope);

        api.MapGet("/employees/{employeeId:guid}/position-assignments",
                (Guid employeeId, HrmDbContext db, ICurrentAccessContext current) =>
                    Results.Ok(new
                    {
                        items = (from assignment in db.PositionAssignmentsSet
                                 join employee in db.EmployeesSet on assignment.EmployeeId equals employee.Id
                                 join scopeNode in db.OrganizationScopeNodesSet on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                                 join position in db.JobPositions on assignment.JobPositionId equals position.Id
                                 where assignment.EmployeeId == employeeId
                                       && scopeNode.ScopeVersionId == current.GetRequired().ScopeVersionId
                                 orderby assignment.EffectiveFrom descending
                                 select new
                                 {
                                     assignment.Id,
                                     assignment.EmployeeId,
                                     assignment.JobPositionId,
                                     positionCode = position.Code,
                                     positionName = position.Name,
                                     assignment.EffectiveFrom,
                                     assignment.EffectiveTo,
                                     reason = assignment.ChangeReason,
                                     assignment.Version
                                 }).ToList()
                    }))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewScope);

        api.MapGet("/employees/{employeeId:guid}/organization-assignments",
                (Guid employeeId, HrmDbContext db, ICurrentAccessContext current) =>
                    Results.Ok(new
                    {
                        items = (from assignment in db.OrganizationAssignmentsSet
                                 join employee in db.EmployeesSet on assignment.EmployeeId equals employee.Id
                                 join scopeNode in db.OrganizationScopeNodesSet on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                                 join node in db.OrganizationNodesSet on assignment.OrganizationNodeId equals node.Id
                                 where assignment.EmployeeId == employeeId
                                       && scopeNode.ScopeVersionId == current.GetRequired().ScopeVersionId
                                 orderby assignment.EffectiveFrom descending
                                 select new
                                 {
                                     assignment.Id,
                                     assignment.EmployeeId,
                                     assignment.OrganizationNodeId,
                                     organizationName = node.Name,
                                     assignment.EffectiveFrom,
                                     assignment.EffectiveTo,
                                     reason = assignment.ChangeReason,
                                     assignment.Version
                                 }).ToList()
                    }))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewScope);

        api.MapGet("/employees/{employeeId:guid}/manager-assignments",
                (Guid employeeId, HrmDbContext db, ICurrentAccessContext current) =>
                    Results.Ok(new
                    {
                        items = (from assignment in db.ManagerAssignmentsSet
                                 join employee in db.EmployeesSet on assignment.EmployeeId equals employee.Id
                                 join scopeNode in db.OrganizationScopeNodesSet on employee.OrganizationNodeId equals scopeNode.OrganizationNodeId
                                 join manager in db.EmployeesSet on assignment.ManagerEmployeeId equals manager.Id
                                 where assignment.EmployeeId == employeeId
                                       && scopeNode.ScopeVersionId == current.GetRequired().ScopeVersionId
                                 orderby assignment.EffectiveFrom descending
                                 select new
                                 {
                                     assignment.Id,
                                     assignment.EmployeeId,
                                     assignment.ManagerEmployeeId,
                                     managerName = manager.DisplayName,
                                     assignment.EffectiveFrom,
                                     assignment.EffectiveTo,
                                     reason = assignment.ChangeReason,
                                     assignment.Revision
                                 }).ToList()
                    }))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewScope);

        api.MapGet("/employees/{employeeId:guid}/history", (
                Guid employeeId,
                HrmDbContext db) =>
                Results.Ok(new
                {
                    items = db.ActivityHistorySet
                        .Where(item => item.AggregateId == employeeId
                            || (item.AggregateType == nameof(EmployeePositionAssignment)
                                && db.PositionAssignmentsSet.Any(assignment => assignment.Id == item.AggregateId && assignment.EmployeeId == employeeId))
                            || (item.AggregateType == nameof(EmployeeOrganizationAssignment)
                                && db.OrganizationAssignmentsSet.Any(assignment => assignment.Id == item.AggregateId && assignment.EmployeeId == employeeId))
                            || (item.AggregateType == nameof(DirectManagerAssignment)
                                && db.ManagerAssignmentsSet.Any(assignment => assignment.Id == item.AggregateId && assignment.EmployeeId == employeeId)))
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ToList()
                }))
            .RequireAuthorization(CanonicalPermissions.EmployeeViewHistory);

        api.MapPost("/employees/me/face-enrollment", async (
                FaceEnrollmentCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.EnrollOwnFaceAsync(command, envelope, cancellationToken);
                return Results.Ok(new { employee = result.Employee, receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeFaceEnrollment);

        api.MapPost("/employees/{employeeId:guid}/position-assignments", async (
                Guid employeeId,
                AssignEmployeePositionCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, false);
                var result = await useCases.AssignPositionAsync(employeeId, command, envelope, cancellationToken);
                return Results.Created(
                    $"/api/hrm/v1/employees/{employeeId}/position-assignments/{result.Assignment.Id}",
                    new
                    {
                        assignment = new
                        {
                            result.Assignment.Id,
                            result.Assignment.EmployeeId,
                            result.Assignment.JobPositionId,
                            result.Assignment.EffectiveFrom,
                            result.Assignment.EffectiveTo,
                            result.Assignment.ChangeReason,
                            result.Assignment.Version
                        },
                        receipt = result.Receipt
                    });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeAssignPosition);

        api.MapPost("/employees/{employeeId:guid}/manager-assignments", async (
                Guid employeeId,
                AssignDirectManagerCommand command,
                HttpContext http,
                OrganizationUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var request = command with { EmployeeId = employeeId };
                var envelope = CommandEnvelopeFactory.Create(http, request, false);
                var result = await useCases.AssignManagerAsync(request, envelope, cancellationToken);
                return Results.Created($"/api/hrm/v1/employees/{employeeId}/manager-assignments/{result.Assignment.Id}",
                    new { assignment = ToManagerAssignment(result.Assignment), receipt = result.Receipt });
            })
            .RequireAuthorization(CanonicalPermissions.OrganizationAssignManager);

        api.MapPatch("/employees/{employeeId:guid}", async (
                Guid employeeId,
                UpdateEmployeeFixedFieldsCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.UpdateAsync(
                    employeeId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    employee = result.Employee,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeUpdateFixedFields);

        api.MapPost("/employees/{employeeId:guid}/deactivate", async (
                Guid employeeId,
                EmployeeLifecycleCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.DeactivateAsync(employeeId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    employee = result.Employee,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeDeactivate);

        api.MapPost("/employees/{employeeId:guid}/reactivate", async (
                Guid employeeId,
                EmployeeLifecycleCommand command,
                HttpContext http,
                EmployeeUseCases useCases,
                CancellationToken cancellationToken) =>
            {
                var envelope = CommandEnvelopeFactory.Create(http, command, true);
                var result = await useCases.ReactivateAsync(employeeId, command, envelope, cancellationToken);
                return Results.Ok(new
                {
                    employee = result.Employee,
                    receipt = result.Receipt
                });
            })
            .RequireAuthorization(CanonicalPermissions.EmployeeReactivate);
    }

    private static object ToManagerAssignment(DirectManagerAssignment assignment) => new
    {
        id = assignment.Id,
        assignment.EmployeeId,
        assignment.ManagerEmployeeId,
        assignment.EffectiveFrom,
        assignment.Revision
    };
}
