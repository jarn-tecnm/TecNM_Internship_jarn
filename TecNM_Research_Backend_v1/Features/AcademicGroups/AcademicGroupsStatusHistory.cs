using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Groups;

[ApiController]
[Route("api/v1/academic-groups/{groupId:long:min(1)}/level-history")]
public sealed class AcademicGroupsStatusHistoryController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<AcademicGroupsStatusHistory, AcademicGroupsStatusHistoryResponse>> ToResponse = row =>
        new(row.Id, row.AcademicGroupId, row.LevelId, row.Reason, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long groupId, [FromQuery] AcademicGroupsStatusHistoryQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        var rows = Records<AcademicGroupsStatusHistory>(query).Where(row => row.AcademicGroupId == groupId);
        if (query.LevelId is long levelId) rows = rows.Where(row => row.LevelId == levelId);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(row => row.ChangedAt).ThenByDescending(row => row.Id), query, row => new { row.Id, row.AcademicGroupId, row.LevelId, row.ChangedBy, row.ChangedAt, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct));
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long groupId, long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        return await Detail(Db.AcademicGroupsStatusHistory.Where(row => row.AcademicGroupId == groupId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long groupId, AcademicGroupsStatusHistoryRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.AcademicGroups.AsNoTracking(), groupId, ct);
        if (!await Db.CAcademicGroupLevels.AnyAsync(item => item.Id == request.LevelId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Nivel de consolidación no disponible.");
        var row = new AcademicGroupsStatusHistory { AcademicGroupId = groupId, ChangedAt = DateTime.UtcNow, ChangedBy = ActorId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { groupId, id = row.Id }, ToResponse.Compile()(row));
    }
}

public sealed record AcademicGroupsStatusHistoryResponse(long Id, long AcademicGroupId, long LevelId, string Reason, long ChangedBy, DateTime ChangedAt, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class AcademicGroupsStatusHistoryRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long LevelId { get; init; }
    [Required] public string Reason { get; init; } = "";

    public void Apply(AcademicGroupsStatusHistory row)
    {
        row.LevelId = LevelId;
        row.Reason = Reason.Trim();
        ApplyPresentation(row);
    }
}

public sealed class AcademicGroupsStatusHistoryQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? LevelId { get; init; }
}
