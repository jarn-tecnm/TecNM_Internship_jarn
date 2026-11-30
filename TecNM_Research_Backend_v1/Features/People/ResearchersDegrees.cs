using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/researchers/{researcherId:long:min(1)}/degrees")]
public sealed class ResearchersDegreesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchersDegrees, ResearchersDegreesResponse>> ToResponse = row =>
        new(row.Id, row.ResearcherId, row.DegreeLevelId, row.DegreeTitle, row.InstitutionName, row.GraduationYear, row.ProfessionalLicense, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long researcherId, [FromQuery] ResearchersDegreesQuery query, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var rows = Records<ResearchersDegrees>(query).Where(row => row.ResearcherId == researcherId);
        if (query.DegreeLevelId is long degreeLevelId) rows = rows.Where(row => row.DegreeLevelId == degreeLevelId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.DegreeTitle, pattern) || EF.Functions.ILike(row.InstitutionName, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ResearcherId, row.DegreeLevelId, row.DegreeTitle, row.InstitutionName, row.GraduationYear, row.ProfessionalLicense, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        return await Detail(Db.ResearchersDegrees.Where(row => row.ResearcherId == researcherId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long researcherId, ResearchersDegreesRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        if (!await Db.CDegreeLevels.AnyAsync(item => item.Id == request.DegreeLevelId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Nivel académico no disponible.");
        var row = new ResearchersDegrees { ResearcherId = researcherId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { researcherId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long researcherId, long id, ResearchersDegreesRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersDegrees.Where(row => row.ResearcherId == researcherId), id, ct);

        if (!await Db.CDegreeLevels.AnyAsync(item => item.Id == request.DegreeLevelId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Nivel académico no disponible.");
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersDegrees.Where(row => row.ResearcherId == researcherId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersDegrees.Where(row => row.ResearcherId == researcherId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record ResearchersDegreesResponse(long Id, long ResearcherId, long DegreeLevelId, string DegreeTitle, string InstitutionName, int? GraduationYear, string? ProfessionalLicense, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ResearchersDegreesRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long DegreeLevelId { get; init; }
    [Required, StringLength(300)] public string DegreeTitle { get; init; } = "";
    [Required, StringLength(250)] public string InstitutionName { get; init; } = "";
    public int? GraduationYear { get; init; }
    [StringLength(80)] public string? ProfessionalLicense { get; init; }

    public void Apply(ResearchersDegrees row)
    {
        row.DegreeLevelId = DegreeLevelId;
        row.DegreeTitle = DegreeTitle.Trim();
        row.InstitutionName = InstitutionName.Trim();
        row.GraduationYear = GraduationYear;
        row.ProfessionalLicense = RecordActions.Clean(ProfessionalLicense);
        ApplyPresentation(row);
    }
}

public sealed class ResearchersDegreesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? DegreeLevelId { get; init; }
}
