using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/researchers/{researcherId:long:min(1)}/research-lines")]
public sealed class ResearchersResearchLinesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchersResearchLines, ResearchersResearchLinesResponse>> ToResponse = row =>
        new(row.Id, row.ResearcherId, row.ResearchLineId, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        {
            ResearchLineName = row.ResearchLine == null ? null : row.ResearchLine.Name,
            AcademicFieldName = row.ResearchLine == null || row.ResearchLine.AcademicField == null
                ? null : row.ResearchLine.AcademicField.Name
        };

    [HttpGet]
    public async Task<IActionResult> List(long researcherId, [FromQuery] ResearchersResearchLinesQuery query, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var rows = Records<ResearchersResearchLines>(query).Where(row => row.ResearcherId == researcherId);
        if (query.ResearchLineId is long researchLineId) rows = rows.Where(row => row.ResearchLineId == researchLineId);
        if (query.AcademicFieldId is long academicFieldId)
            rows = rows.Where(row => row.ResearchLine.AcademicFieldId == academicFieldId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.ResearchLine.Name, pattern) ||
                EF.Functions.ILike(row.ResearchLine.Code, pattern) || EF.Functions.ILike(row.ResearchLine.AcademicField.Name, pattern));
        }
        return await Page(rows, query, row => new
        {
            row.Id, row.ResearcherId, row.ResearchLineId, row.IsActive, row.IsVisible, row.DisplayOrder,
            row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy,
            ResearchLineName = row.ResearchLine.Name, AcademicFieldName = row.ResearchLine.AcademicField.Name
        }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        return await Detail(Db.ResearchersResearchLines.Where(row => row.ResearcherId == researcherId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long researcherId, ResearchersResearchLinesRequest request, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        if (!await Db.CResearchLines.AnyAsync(item => item.Id == request.ResearchLineId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Línea de investigación no disponible.");
        if (await Db.ResearchersResearchLines.AnyAsync(item => item.ResearcherId == researcherId &&
            item.ResearchLineId == request.ResearchLineId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(409, "La línea ya está vinculada a este perfil.");
        var row = new ResearchersResearchLines { ResearcherId = researcherId, IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { researcherId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersResearchLines.Where(row => row.ResearcherId == researcherId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long researcherId, long id, CancellationToken ct)
    {
        await RequireOwnProfile((await Find(Db.Researchers.AsNoTracking(), researcherId, ct)).UserId, ct);
        var row = await Find(Db.ResearchersResearchLines.Where(row => row.ResearcherId == researcherId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record ResearchersResearchLinesResponse(long Id, long ResearcherId, long ResearchLineId, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ResearchLineName { get; init; }
    public string? AcademicFieldName { get; init; }
}

public sealed class ResearchersResearchLinesRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long ResearchLineId { get; init; }

    public void Apply(ResearchersResearchLines row)
    {
        row.ResearchLineId = ResearchLineId;
        ApplyPresentation(row);
    }
}

public sealed class ResearchersResearchLinesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResearchLineId { get; init; }
    [Range(1, long.MaxValue)] public long? AcademicFieldId { get; init; }
}
