using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Reviews;

[ApiController]
[Route("api/v1/committees")]
public sealed class CommitteesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Committees, CommitteesResponse>> ToResponse = row =>
        new(row.Id, row.Name, row.AcademicProgramId, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] CommitteesQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var rows = Records<Committees>(query);
        if (query.AcademicProgramId is long academicProgramId) rows = rows.Where(row => row.AcademicProgramId == academicProgramId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Name, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.Name, row.AcademicProgramId, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        return await Detail(Db.Committees, id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CommitteesRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (request.AcademicProgramId is long programId && !await Db.CAcademicPrograms.AnyAsync(item => item.Id == programId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Programa académico no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new Committees { IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, CommitteesRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Committees, id, ct);

        if (request.AcademicProgramId is long programId && !await Db.CAcademicPrograms.AnyAsync(item => item.Id == programId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Programa académico no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Committees, id, ct);
        if (await Db.CommitteesMembers.AnyAsync(item => item.CommitteeId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ProjectsSubmissions.AnyAsync(item => item.CommitteeId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Committees, id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record CommitteesResponse(long Id, string Name, long? AcademicProgramId, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class CommitteesRequest : ResearchRecordRequest
{
    [Required, StringLength(300)] public string Name { get; init; } = "";
    [Range(1, long.MaxValue)] public long? AcademicProgramId { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(Committees row)
    {
        row.Name = Name.Trim();
        row.AcademicProgramId = AcademicProgramId;
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class CommitteesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? AcademicProgramId { get; init; }
}
