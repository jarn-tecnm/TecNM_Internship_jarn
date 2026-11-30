using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/outputs")]
public sealed class ResearchOutputsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchOutputs, ResearchOutputsResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.OutputTypeId, row.Title, row.Description, row.ProducedOn, row.Doi, row.ExternalUrl, row.BibliographicCitation, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ResearchOutputsQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ResearchOutputs>(query).Where(row => row.ProjectId == projectId);
        if (query.OutputTypeId is long outputTypeId) rows = rows.Where(row => row.OutputTypeId == outputTypeId);
        if (query.ProducedFrom > query.ProducedTo) throw new ApiFault(400, "Verifica el intervalo de producción.");
        if (query.ProducedFrom is DateOnly from) rows = rows.Where(row => row.ProducedOn >= from);
        if (query.ProducedTo is DateOnly to) rows = rows.Where(row => row.ProducedOn <= to);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Title, pattern) || EF.Functions.ILike(row.Doi ?? "", pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.OutputTypeId, row.Title, row.Description, row.ProducedOn, row.Doi, row.ExternalUrl, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ResearchOutputs.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ResearchOutputsRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.CResearchOutputsTypes.AnyAsync(item => item.Id == request.OutputTypeId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Tipo de producto no disponible.");
        if (request.ExternalUrl is { Length: > 0 } url && (!Uri.TryCreate(url, UriKind.Absolute, out var link) || link.Scheme is not ("http" or "https")))
            throw new ApiFault(400, "La URL debe usar HTTP o HTTPS.");
        var row = new ResearchOutputs { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ResearchOutputsRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputs.Where(row => row.ProjectId == projectId), id, ct);

        if (!await Db.CResearchOutputsTypes.AnyAsync(item => item.Id == request.OutputTypeId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Tipo de producto no disponible.");
        if (request.ExternalUrl is { Length: > 0 } url && (!Uri.TryCreate(url, UriKind.Absolute, out var link) || link.Scheme is not ("http" or "https")))
            throw new ApiFault(400, "La URL debe usar HTTP o HTTPS.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputs.Where(row => row.ProjectId == projectId), id, ct);
        if (await Db.ResearchOutputsResearchers.AnyAsync(item => item.ResearchOutputId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ResearchOutputsDocuments.AnyAsync(item => item.ResearchOutputId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputs.Where(row => row.ProjectId == projectId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ResearchOutputsResponse(long Id, long ProjectId, long OutputTypeId, string Title, string? Description, DateOnly? ProducedOn, string? Doi, string? ExternalUrl, string? BibliographicCitation, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ResearchOutputsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long OutputTypeId { get; init; }
    [Required, StringLength(500)] public string Title { get; init; } = "";
    public string? Description { get; init; }
    public DateOnly? ProducedOn { get; init; }
    [StringLength(180)] public string? Doi { get; init; }
    [StringLength(2048)] public string? ExternalUrl { get; init; }
    public string? BibliographicCitation { get; init; }

    public void Apply(ResearchOutputs row)
    {
        row.OutputTypeId = OutputTypeId;
        row.Title = Title.Trim();
        row.Description = RecordActions.Clean(Description);
        row.ProducedOn = ProducedOn;
        row.Doi = RecordActions.Clean(Doi);
        row.ExternalUrl = RecordActions.Clean(ExternalUrl);
        row.BibliographicCitation = RecordActions.Clean(BibliographicCitation);
        ApplyPresentation(row);
    }
}

public sealed class ResearchOutputsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? OutputTypeId { get; init; }
    public DateOnly? ProducedFrom { get; init; }
    public DateOnly? ProducedTo { get; init; }
}
