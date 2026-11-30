using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Groups;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/academic-groups")]
public sealed class ProjectsAcademicGroupsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsAcademicGroups, ProjectsAcademicGroupsResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.AcademicGroupId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { AcademicGroupCode = row.AcademicGroup == null ? null : row.AcademicGroup.Code, AcademicGroupName = row.AcademicGroup == null ? null : row.AcademicGroup.Name };

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsAcademicGroupsQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ProjectsAcademicGroups>(query).Where(row => row.ProjectId == projectId);
        if (query.AcademicGroupId is long academicGroupId) rows = rows.Where(row => row.AcademicGroupId == academicGroupId);
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.AcademicGroupId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, AcademicGroupCode = row.AcademicGroup == null ? null : row.AcademicGroup.Code, AcademicGroupName = row.AcademicGroup == null ? null : row.AcademicGroup.Name }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ProjectsAcademicGroups.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsAcademicGroupsRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.AcademicGroups.AnyAsync(item => item.Id == request.AcademicGroupId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Cuerpo académico no disponible.");
        var row = new ProjectsAcademicGroups { ProjectId = projectId, IsActive = true };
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
        var row = await Find(Db.ProjectsAcademicGroups.Where(row => row.ProjectId == projectId), id, ct);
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
        var row = await Find(Db.ProjectsAcademicGroups.Where(row => row.ProjectId == projectId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ProjectsAcademicGroupsResponse(long Id, long ProjectId, long AcademicGroupId, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? AcademicGroupCode { get; init; }
    public string? AcademicGroupName { get; init; }
}

public sealed class ProjectsAcademicGroupsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long AcademicGroupId { get; init; }

    public void Apply(ProjectsAcademicGroups row)
    {
        row.AcademicGroupId = AcademicGroupId;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsAcademicGroupsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? AcademicGroupId { get; init; }
}
