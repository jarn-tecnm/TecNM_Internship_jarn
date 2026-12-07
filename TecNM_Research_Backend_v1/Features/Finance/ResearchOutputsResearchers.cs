using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/outputs/{outputId:long:min(1)}/authors")]
public sealed class ResearchOutputsResearchersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ResearchOutputsResearchers, ResearchOutputsResearchersResponse>> ToResponse = row =>
        new(row.Id, row.ResearchOutputId, row.ResearcherId, row.AuthorOrder, row.IsCorrespondingAuthor, row.Contribution, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.FamilyName + " " + row.Researcher.User.GivenName };

    [HttpGet]
    public async Task<IActionResult> List(long outputId, [FromQuery] ResearchOutputsResearchersQuery query, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        var rows = Records<ResearchOutputsResearchers>(query).Where(row => row.ResearchOutputId == outputId);
        if (query.ResearcherId is long researcherId) rows = rows.Where(row => row.ResearcherId == researcherId);
        return await Page(rows, query, row => new { row.Id, row.ResearchOutputId, row.ResearcherId, row.AuthorOrder, row.IsCorrespondingAuthor, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.FamilyName + " " + row.Researcher.User.GivenName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long outputId, long id, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ResearchOutputsResearchers.Where(row => row.ResearchOutputId == outputId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long outputId, ResearchOutputsResearchersRequest request, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        var row = new ResearchOutputsResearchers { ResearchOutputId = outputId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { outputId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long outputId, long id, ResearchOutputsResearchersRequest request, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputsResearchers.Where(row => row.ResearchOutputId == outputId), id, ct);

        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long outputId, long id, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputsResearchers.Where(row => row.ResearchOutputId == outputId), id, ct);
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long outputId, long id, CancellationToken ct)
    {
        var projectId = await Db.ResearchOutputs.Where(row => row.Id == outputId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ResearchOutputsResearchers.Where(row => row.ResearchOutputId == outputId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ResearchOutputsResearchersResponse(long Id, long ResearchOutputId, long ResearcherId, int AuthorOrder, bool IsCorrespondingAuthor, string? Contribution, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ResearcherName { get; init; }
}

public sealed class ResearchOutputsResearchersRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long ResearcherId { get; init; }
    [Range(1, int.MaxValue)] public int AuthorOrder { get; init; }
    public bool IsCorrespondingAuthor { get; init; }
    public string? Contribution { get; init; }

    public void Apply(ResearchOutputsResearchers row)
    {
        row.ResearcherId = ResearcherId;
        row.AuthorOrder = AuthorOrder;
        row.IsCorrespondingAuthor = IsCorrespondingAuthor;
        row.Contribution = RecordActions.Clean(Contribution);
        ApplyPresentation(row);
    }
}

public sealed class ResearchOutputsResearchersQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResearcherId { get; init; }
}
