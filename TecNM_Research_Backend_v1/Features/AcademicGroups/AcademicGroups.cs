using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Groups;

[ApiController]
[Route("api/v1/academic-groups")]
public sealed class AcademicGroupsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<AcademicGroups, AcademicGroupsResponse>> ToResponse = row =>
        new(row.Id, row.Code, row.Name, row.OrganizationId, row.Description, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] AcademicGroupsQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var rows = Records<AcademicGroups>(query);
        if (query.OrganizationId is long organizationId) rows = rows.Where(row => row.OrganizationId == organizationId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Code, pattern) || EF.Functions.ILike(row.Name, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.Code, row.Name, row.OrganizationId, row.Description, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        return await Detail(Db.AcademicGroups, id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(AcademicGroupsRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (!await Db.COrganizations.AnyAsync(item => item.Id == request.OrganizationId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Organización no disponible.");
        var row = new AcademicGroups { IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, AcademicGroupsRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.AcademicGroups, id, ct);

        if (!await Db.COrganizations.AnyAsync(item => item.Id == request.OrganizationId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Organización no disponible.");
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.AcademicGroups, id, ct);
        if (await Db.AcademicGroupsResearchers.AnyAsync(item => item.AcademicGroupId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ProjectsAcademicGroups.AnyAsync(item => item.AcademicGroupId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.AcademicGroupsStatusHistory.AnyAsync(item => item.AcademicGroupId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.AcademicGroups, id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record AcademicGroupsResponse(long Id, string Code, string Name, long OrganizationId, string? Description, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class AcademicGroupsRequest : ResearchRecordRequest
{
    [Required, StringLength(100)] public string Code { get; init; } = "";
    [Required, StringLength(300)] public string Name { get; init; } = "";
    [Range(1, long.MaxValue)] public long OrganizationId { get; init; }
    public string? Description { get; init; }

    public void Apply(AcademicGroups row)
    {
        row.Code = Code.Trim();
        row.Name = Name.Trim();
        row.OrganizationId = OrganizationId;
        row.Description = RecordActions.Clean(Description);
        ApplyPresentation(row);
    }
}

public sealed class AcademicGroupsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? OrganizationId { get; init; }
}
