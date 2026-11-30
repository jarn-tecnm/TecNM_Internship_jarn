using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1/activities/{activityId:long:min(1)}/status-history")]
public sealed class ActivitiesStatusHistoryController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, IConfiguration configuration)
    : ResearchTrackingController(db, actor, access)
{
    private static readonly Expression<Func<ActivitiesStatusHistory, ActivitiesStatusHistoryResponse>> ToResponse = row =>
        new(row.Id, row.ActivityId, row.StatusId, row.CompletionPercentage, row.Reason, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long activityId, [FromQuery] ActivitiesStatusHistoryQuery query, CancellationToken ct)
    {
        var projectId = await Db.Activities.Where(row => row.Id == activityId && row.DeletedAt == null)
            .Select(row => (long?)row.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        var rows = Records<ActivitiesStatusHistory>(query).Where(row => row.ActivityId == activityId);
        if (query.StatusId is long statusId) rows = rows.Where(row => row.StatusId == statusId);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(row => row.ChangedAt).ThenByDescending(row => row.Id), query, row => new { row.Id, row.ActivityId, row.StatusId, row.CompletionPercentage, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct));
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long activityId, long id, CancellationToken ct)
    {
        var projectId = await Db.Activities.Where(row => row.Id == activityId && row.DeletedAt == null)
            .Select(row => (long?)row.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ActivitiesStatusHistory.Where(row => row.ActivityId == activityId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long activityId, ActivitiesStatusRequest request, CancellationToken ct)
    {
        var projectId = await Db.Activities.Where(row => row.Id == activityId && row.DeletedAt == null)
            .Select(row => (long?)row.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        if (!configuration.GetValue<bool>("ResearchWorkflow:EnableStatusChanges"))
            throw new ApiFault(409, "El registro de cambios de estado todavía no está habilitado.");
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.CActivityStatuses.AnyAsync(status => status.Id == request.StatusId && status.IsActive && status.DeletedAt == null, ct))
            throw new ApiFault(400, "Selecciona un estado vigente.");
        var now = DateTime.UtcNow;
        if (await Db.ActivitiesStatusHistory.AnyAsync(h => h.ActivityId == activityId && h.DeletedAt == null && h.ChangedAt > now, ct))
            throw new ApiFault(409, "El cambio debe ser posterior al historial registrado.");
        var row = new ActivitiesStatusHistory
        {
            ActivityId = activityId, StatusId = request.StatusId, ChangedBy = ActorId, ChangedAt = now,
            Reason = request.Reason.Trim(), IsActive = true, IsVisible = false, CompletionPercentage = request.CompletionPercentage
        };
        await Insert(row, projectId, ct);
        await AddEvidence(request.Documents, projectId, row.Id,
            (id, doc, title) => new ActivitiesStatusHistoryDocuments
            {
                StatusHistoryId = id, DocumentId = doc.Id, DocumentTypeId = doc.DocumentTypeId, Title = title,
                VersionNumber = 1, IsCurrent = true, IsActive = true, IsVisible = false
            }, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { activityId, id = row.Id }, ToResponse.Compile()(row));
    }
}

public sealed record ActivitiesStatusHistoryResponse(long Id, long ActivityId, long StatusId, decimal CompletionPercentage, string Reason, long ChangedBy, DateTime ChangedAt, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ActivitiesStatusRequest
{
    [Range(1, long.MaxValue)] public long StatusId { get; init; }
    [Required] public string Reason { get; init; } = "";
    [Range(0, 100)] public decimal CompletionPercentage { get; init; }
    [MaxLength(20)] public TrackingEvidenceRequest[] Documents { get; init; } = [];
}

public sealed class ActivitiesStatusHistoryQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? StatusId { get; init; }
}
