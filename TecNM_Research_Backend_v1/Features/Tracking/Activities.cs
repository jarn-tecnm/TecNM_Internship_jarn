using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1/milestones/{milestoneId:long:min(1)}/activities")]
public sealed class ActivitiesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Activities, ActivitiesResponse>> ToResponse = row =>
        new(row.Id, row.MilestoneId, row.Title, row.Description, row.StartsOn, row.EndsOn, row.ResponsibleParticipantId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        {
            ResponsibleParticipantName = row.ResponsibleParticipant == null || row.ResponsibleParticipant.Researcher == null ||
                row.ResponsibleParticipant.Researcher.User == null ? null :
                row.ResponsibleParticipant.Researcher.User.FamilyName + " " + row.ResponsibleParticipant.Researcher.User.GivenName
        };

    [HttpGet]
    public async Task<IActionResult> List(long milestoneId, [FromQuery] ActivitiesQuery query, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        var rows = Records<Activities>(query).Where(row => row.MilestoneId == milestoneId);
        if (query.ResponsibleParticipantId is long responsibleParticipantId) rows = rows.Where(row => row.ResponsibleParticipantId == responsibleParticipantId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Title, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.MilestoneId, row.Title, row.Description, row.StartsOn, row.EndsOn, row.ResponsibleParticipantId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy,
            ResponsibleParticipantName = row.ResponsibleParticipant == null ? null :
                row.ResponsibleParticipant.Researcher.User.FamilyName + " " + row.ResponsibleParticipant.Researcher.User.GivenName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long milestoneId, long id, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        return await Detail(Db.Activities.Where(row => row.MilestoneId == milestoneId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long milestoneId, ActivitiesRequest request, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        CheckDates(request.StartsOn, request.EndsOn);
        if (request.ResponsibleParticipantId is long participantId && !await Db.ProjectsResearchers.AnyAsync(r => r.Id == participantId && r.ProjectId == projectId && r.IsActive && r.DeletedAt == null && r.EndsOn == null, ct))
            throw new ApiFault(400, "El responsable debe pertenecer al proyecto.");
        var row = new Activities { MilestoneId = milestoneId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { milestoneId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long milestoneId, long id, ActivitiesRequest request, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Activities.Where(row => row.MilestoneId == milestoneId), id, ct);

        CheckDates(request.StartsOn, request.EndsOn);
        if (request.ResponsibleParticipantId is long participantId && !await Db.ProjectsResearchers.AnyAsync(r => r.Id == participantId && r.ProjectId == projectId && r.IsActive && r.DeletedAt == null && r.EndsOn == null, ct))
            throw new ApiFault(400, "El responsable debe pertenecer al proyecto.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long milestoneId, long id, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Activities.Where(row => row.MilestoneId == milestoneId), id, ct);
        if (await Db.ActivitiesStatusHistory.AnyAsync(item => item.ActivityId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long milestoneId, long id, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(row => row.Id == milestoneId && row.DeletedAt == null)
            .Select(row => (long?)row.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.Activities.Where(row => row.MilestoneId == milestoneId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ActivitiesResponse(long Id, long MilestoneId, string Title, string? Description, DateOnly StartsOn, DateOnly EndsOn, long? ResponsibleParticipantId, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ResponsibleParticipantName { get; init; }
}

public sealed class ActivitiesRequest : ResearchRecordRequest
{
    [Required, StringLength(300)] public string Title { get; init; } = "";
    public string? Description { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly EndsOn { get; init; }
    [Range(1, long.MaxValue)] public long? ResponsibleParticipantId { get; init; }

    public void Apply(Activities row)
    {
        row.Title = Title.Trim();
        row.Description = RecordActions.Clean(Description);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        row.ResponsibleParticipantId = ResponsibleParticipantId;
        ApplyPresentation(row);
    }
}

public sealed class ActivitiesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResponsibleParticipantId { get; init; }
}
