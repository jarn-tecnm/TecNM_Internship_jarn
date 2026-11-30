using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1/objectives/{objectiveId:long:min(1)}/milestones")]
public sealed class MilestonesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Milestones, MilestonesResponse>> ToResponse = row =>
        new(row.Id, row.ObjectiveId, row.Title, row.Description, row.DueOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long objectiveId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        var rows = Records<Milestones>(query).Where(row => row.ObjectiveId == objectiveId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Title, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ObjectiveId, row.Title, row.Description, row.DueOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long objectiveId, long id, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        return await Detail(Db.Milestones.Where(row => row.ObjectiveId == objectiveId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long objectiveId, MilestonesRequest request, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = new Milestones { ObjectiveId = objectiveId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { objectiveId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long objectiveId, long id, MilestonesRequest request, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Milestones.Where(row => row.ObjectiveId == objectiveId), id, ct);

        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long objectiveId, long id, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Milestones.Where(row => row.ObjectiveId == objectiveId), id, ct);
        if (await Db.Activities.AnyAsync(item => item.MilestoneId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.MilestonesStatusHistory.AnyAsync(item => item.MilestoneId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long objectiveId, long id, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(row => row.Id == objectiveId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Milestones.Where(row => row.ObjectiveId == objectiveId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record MilestonesResponse(long Id, long ObjectiveId, string Title, string? Description, DateOnly DueOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class MilestonesRequest : ResearchRecordRequest
{
    [Required, StringLength(300)] public string Title { get; init; } = "";
    public string? Description { get; init; }
    public DateOnly DueOn { get; init; }

    public void Apply(Milestones row)
    {
        row.Title = Title.Trim();
        row.Description = RecordActions.Clean(Description);
        row.DueOn = DueOn;
        ApplyPresentation(row);
    }
}
