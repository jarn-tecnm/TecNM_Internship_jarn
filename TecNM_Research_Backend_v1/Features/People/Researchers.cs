using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/researchers")]
public sealed class ResearchersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Researchers, ResearchersResponse>> ToResponse = row =>
        new(row.Id, row.UserId, row.Orcid, row.ProfessionalSummary, row.ResearchInterests, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { UserName = row.User == null ? null : row.User.FamilyName + " " + row.User.GivenName };

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ResearchersQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var rows = Records<Researchers>(query);
        if (query.UserId is long userId) rows = rows.Where(row => row.UserId == userId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Orcid ?? "", pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.UserId, row.Orcid, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, UserName = row.User == null ? null : row.User.FamilyName + " " + row.User.GivenName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var profile = await Find(Db.Researchers.AsNoTracking(), id, ct);
        await RequireOwnProfile(profile.UserId, ct);
        return await Detail(Db.Researchers, id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ResearchersRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        var row = new Researchers { IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, ResearchersRequest request, CancellationToken ct)
    {

        var row = await Find(Db.Researchers, id, ct);
        await RequireOwnProfile(row.UserId, ct);
        if (row.UserId != request.UserId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Researchers, id, ct);
        if (await Db.ProjectsResearchers.AnyAsync(item => item.ResearcherId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.AcademicGroupsResearchers.AnyAsync(item => item.ResearcherId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ResearchOutputsResearchers.AnyAsync(item => item.ResearcherId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Researchers, id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record ResearchersResponse(long Id, long UserId, string? Orcid, string? ProfessionalSummary, string? ResearchInterests, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? UserName { get; init; }
}

public sealed class ResearchersRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long UserId { get; init; }
    [StringLength(19), RegularExpression(@"^\d{4}-\d{4}-\d{4}-\d{3}[\dX]$")] public string? Orcid { get; init; }
    public string? ProfessionalSummary { get; init; }
    public string? ResearchInterests { get; init; }

    public void Apply(Researchers row)
    {
        row.UserId = UserId;
        row.Orcid = RecordActions.Clean(Orcid);
        row.ProfessionalSummary = RecordActions.Clean(ProfessionalSummary);
        row.ResearchInterests = RecordActions.Clean(ResearchInterests);
        ApplyPresentation(row);
    }
}

public sealed class ResearchersQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? UserId { get; init; }
}
