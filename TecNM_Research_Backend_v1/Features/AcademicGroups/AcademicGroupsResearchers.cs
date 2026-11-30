using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Groups;

[ApiController]
[Route("api/v1/academic-groups/{groupId:long:min(1)}/members")]
public sealed class AcademicGroupsResearchersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<AcademicGroupsResearchers, AcademicGroupsResearchersResponse>> ToResponse = row =>
        new(row.Id, row.AcademicGroupId, row.ResearcherId, row.StartsOn, row.EndsOn, row.IsLeader, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.GivenName + " " + row.Researcher.User.FamilyName };

    [HttpGet]
    public async Task<IActionResult> List(long groupId, [FromQuery] AcademicGroupsResearchersQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        var rows = Records<AcademicGroupsResearchers>(query).Where(row => row.AcademicGroupId == groupId);
        if (query.ResearcherId is long researcherId) rows = rows.Where(row => row.ResearcherId == researcherId);
        return await Page(rows, query, row => new { row.Id, row.AcademicGroupId, row.ResearcherId, row.StartsOn, row.EndsOn, row.IsLeader, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.GivenName + " " + row.Researcher.User.FamilyName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long groupId, long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        return await Detail(Db.AcademicGroupsResearchers.Where(row => row.AcademicGroupId == groupId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long groupId, AcademicGroupsResearchersRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new AcademicGroupsResearchers { AcademicGroupId = groupId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { groupId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long groupId, long id, AcademicGroupsResearchersRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        var row = await Find(Db.AcademicGroupsResearchers.Where(row => row.AcademicGroupId == groupId), id, ct);

        if (row.ResearcherId != request.ResearcherId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }
}

public sealed record AcademicGroupsResearchersResponse(long Id, long AcademicGroupId, long ResearcherId, DateOnly StartsOn, DateOnly? EndsOn, bool IsLeader, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ResearcherName { get; init; }
}

public sealed class AcademicGroupsResearchersRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long ResearcherId { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }
    public bool IsLeader { get; init; }

    public void Apply(AcademicGroupsResearchers row)
    {
        row.ResearcherId = ResearcherId;
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        row.IsLeader = IsLeader;
        ApplyPresentation(row);
    }
}

public sealed class AcademicGroupsResearchersQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResearcherId { get; init; }
}
