using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Reviews;

[ApiController]
[Route("api/v1/committees/{committeeId:long:min(1)}/members")]
public sealed class CommitteesMembersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<CommitteesMembers, CommitteesMembersResponse>> ToResponse = row =>
        new(row.Id, row.CommitteeId, row.UserId, row.CommitteeRoleId, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { UserName = row.User == null ? null : row.User.GivenName + " " + row.User.FamilyName };

    [HttpGet]
    public async Task<IActionResult> List(long committeeId, [FromQuery] CommitteesMembersQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.Committees.AsNoTracking(), committeeId, ct);
        var rows = Records<CommitteesMembers>(query).Where(row => row.CommitteeId == committeeId);
        if (query.UserId is long userId) rows = rows.Where(row => row.UserId == userId);
        if (query.CommitteeRoleId is long committeeRoleId) rows = rows.Where(row => row.CommitteeRoleId == committeeRoleId);
        return await Page(rows, query, row => new { row.Id, row.CommitteeId, row.UserId, row.CommitteeRoleId, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, UserName = row.User == null ? null : row.User.GivenName + " " + row.User.FamilyName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long committeeId, long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.Committees.AsNoTracking(), committeeId, ct);
        return await Detail(Db.CommitteesMembers.Where(row => row.CommitteeId == committeeId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long committeeId, CommitteesMembersRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.Committees.AsNoTracking(), committeeId, ct);
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        if (!await Db.CCommitteeRoles.AnyAsync(item => item.Id == request.CommitteeRoleId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rol de comité no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new CommitteesMembers { CommitteeId = committeeId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { committeeId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long committeeId, long id, CommitteesMembersRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.Committees.AsNoTracking(), committeeId, ct);
        var row = await Find(Db.CommitteesMembers.Where(row => row.CommitteeId == committeeId), id, ct);

        if (row.UserId != request.UserId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        if (!await Db.CCommitteeRoles.AnyAsync(item => item.Id == request.CommitteeRoleId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rol de comité no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }
}

public sealed record CommitteesMembersResponse(long Id, long CommitteeId, long UserId, long CommitteeRoleId, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? UserName { get; init; }
}

public sealed class CommitteesMembersRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long UserId { get; init; }
    [Range(1, long.MaxValue)] public long CommitteeRoleId { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(CommitteesMembers row)
    {
        row.UserId = UserId;
        row.CommitteeRoleId = CommitteeRoleId;
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class CommitteesMembersQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? UserId { get; init; }
    [Range(1, long.MaxValue)] public long? CommitteeRoleId { get; init; }
}
