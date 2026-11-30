using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/status-history")]
public sealed class ProjectsStatusHistoryController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, IConfiguration configuration)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsStatusHistory, ProjectsStatusHistoryResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.StatusId, row.Reason, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsStatusHistoryQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ProjectsStatusHistory>(query).Where(row => row.ProjectId == projectId);
        if (query.StatusId is long statusId) rows = rows.Where(row => row.StatusId == statusId);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(row => row.ChangedAt).ThenByDescending(row => row.Id), query, row => new { row.Id, row.ProjectId, row.StatusId, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct));
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ProjectsStatusHistory.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsStatusRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        if (!configuration.GetValue<bool>("ResearchWorkflow:EnableStatusChanges"))
            throw new ApiFault(409, "El registro de cambios de estado todavía no está habilitado.");
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.CProjectStatuses.AnyAsync(status => status.Id == request.StatusId && status.IsActive && status.DeletedAt == null, ct))
            throw new ApiFault(400, "Selecciona un estado vigente.");
        var now = DateTime.UtcNow;
        if (await Db.ProjectsStatusHistory.AnyAsync(h => h.ProjectId == projectId && h.DeletedAt == null && h.ChangedAt > now, ct))
            throw new ApiFault(409, "El cambio debe ser posterior al historial registrado.");
        var row = new ProjectsStatusHistory
        {
            ProjectId = projectId, StatusId = request.StatusId, ChangedBy = ActorId, ChangedAt = now,
            Reason = request.Reason.Trim(), IsActive = true, IsVisible = false
        };
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }
}

public sealed record ProjectsStatusHistoryResponse(long Id, long ProjectId, long StatusId, string Reason, long ChangedBy, DateTime ChangedAt, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ProjectsStatusRequest
{
    [Range(1, long.MaxValue)] public long StatusId { get; init; }
    [Required] public string Reason { get; init; } = "";
}

public sealed class ProjectsStatusHistoryQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? StatusId { get; init; }
}
