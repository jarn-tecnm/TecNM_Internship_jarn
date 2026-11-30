using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/researchers/{researcherId:long:min(1)}/experiences")]
public sealed class ResearchersExperiencesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchersExperiences, ResearchersExperiencesResponse>> ToResponse = row =>
        new(row.Id, row.ResearcherId, row.OrganizationName, row.PositionTitle, row.Description, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long researcherId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var rows = Records<ResearchersExperiences>(query).Where(row => row.ResearcherId == researcherId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.OrganizationName, pattern) || EF.Functions.ILike(row.PositionTitle, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ResearcherId, row.OrganizationName, row.PositionTitle, row.Description, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        return await Detail(Db.ResearchersExperiences.Where(row => row.ResearcherId == researcherId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long researcherId, ResearchersExperiencesRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new ResearchersExperiences { ResearcherId = researcherId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { researcherId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long researcherId, long id, ResearchersExperiencesRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersExperiences.Where(row => row.ResearcherId == researcherId), id, ct);

        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersExperiences.Where(row => row.ResearcherId == researcherId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersExperiences.Where(row => row.ResearcherId == researcherId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record ResearchersExperiencesResponse(long Id, long ResearcherId, string OrganizationName, string PositionTitle, string? Description, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ResearchersExperiencesRequest : ResearchRecordRequest
{
    [Required, StringLength(250)] public string OrganizationName { get; init; } = "";
    [Required, StringLength(250)] public string PositionTitle { get; init; } = "";
    public string? Description { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(ResearchersExperiences row)
    {
        row.OrganizationName = OrganizationName.Trim();
        row.PositionTitle = PositionTitle.Trim();
        row.Description = RecordActions.Clean(Description);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}
