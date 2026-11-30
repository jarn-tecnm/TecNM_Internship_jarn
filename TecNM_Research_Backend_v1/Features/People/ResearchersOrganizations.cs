using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/researchers/{researcherId:long:min(1)}/organizations")]
public sealed class ResearchersOrganizationsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchersOrganizations, ResearchersOrganizationsResponse>> ToResponse = row =>
        new(row.Id, row.ResearcherId, row.OrganizationId, row.EmployeeNumber, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { OrganizationName = row.Organization == null ? null : row.Organization.Name };

    [HttpGet]
    public async Task<IActionResult> List(long researcherId, [FromQuery] ResearchersOrganizationsQuery query, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var rows = Records<ResearchersOrganizations>(query).Where(row => row.ResearcherId == researcherId);
        if (query.OrganizationId is long organizationId) rows = rows.Where(row => row.OrganizationId == organizationId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.EmployeeNumber ?? "", pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ResearcherId, row.OrganizationId, row.EmployeeNumber, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, OrganizationName = row.Organization.Name }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        return await Detail(Db.ResearchersOrganizations.Where(row => row.ResearcherId == researcherId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long researcherId, ResearchersOrganizationsRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        if (!await Db.COrganizations.AnyAsync(item => item.Id == request.OrganizationId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Organización no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new ResearchersOrganizations { ResearcherId = researcherId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { researcherId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long researcherId, long id, ResearchersOrganizationsRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersOrganizations.Where(row => row.ResearcherId == researcherId), id, ct);

        if (!await Db.COrganizations.AnyAsync(item => item.Id == request.OrganizationId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Organización no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpPatch("{id:long:min(1)}/active")]
    public async Task<IActionResult> SetActive(long researcherId, long id, ActiveRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersOrganizations.Where(row => row.ResearcherId == researcherId), id, ct);
        var active = request.IsActive!.Value;
        if (row.IsActive == active) return NoContent();

        if (active)
        {
            if (!await Db.COrganizations.AnyAsync(org => org.Id == row.OrganizationId && org.IsActive && org.DeletedAt == null, ct))
                throw new ApiFault(400, "Organización no disponible.");
            if (await Db.ResearchersOrganizations.AnyAsync(other => other.Id != id && other.ResearcherId == researcherId &&
                other.OrganizationId == row.OrganizationId && other.IsActive && other.DeletedAt == null, ct))
                throw new ApiFault(409, "Ya existe una adscripción activa a esta organización.");
        }

        RecordActions.SetActive(row, active, ActorId);
        await Save(row, active ? "activate" : "deactivate", null, ct);
        return NoContent();
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersOrganizations.Where(row => row.ResearcherId == researcherId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersOrganizations.Where(row => row.ResearcherId == researcherId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record ResearchersOrganizationsResponse(long Id, long ResearcherId, long OrganizationId, string? EmployeeNumber, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? OrganizationName { get; init; }
}

public sealed class ResearchersOrganizationsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long OrganizationId { get; init; }
    [StringLength(50)] public string? EmployeeNumber { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(ResearchersOrganizations row)
    {
        row.OrganizationId = OrganizationId;
        row.EmployeeNumber = RecordActions.Clean(EmployeeNumber);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class ResearchersOrganizationsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? OrganizationId { get; init; }
}
