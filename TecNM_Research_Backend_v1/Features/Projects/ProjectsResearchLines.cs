using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ProjectManagement;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/research-lines")]
public sealed class ProjectsResearchLinesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsResearchLines, ProjectsResearchLinesResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.ResearchLineId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsResearchLinesQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ProjectsResearchLines>(query).Where(row => row.ProjectId == projectId);
        if (query.ResearchLineId is long researchLineId) rows = rows.Where(row => row.ResearchLineId == researchLineId);
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.ResearchLineId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ProjectsResearchLines.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsResearchLinesRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.CResearchLines.AnyAsync(item => item.Id == request.ResearchLineId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Línea de investigación no disponible.");
        var row = new ProjectsResearchLines { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ProjectsResearchLines.Where(row => row.ProjectId == projectId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ProjectsResearchLines.Where(row => row.ProjectId == projectId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ProjectsResearchLinesResponse(long Id, long ProjectId, long ResearchLineId, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ProjectsResearchLinesRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long ResearchLineId { get; init; }

    public void Apply(ProjectsResearchLines row)
    {
        row.ResearchLineId = ResearchLineId;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsResearchLinesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResearchLineId { get; init; }
}
