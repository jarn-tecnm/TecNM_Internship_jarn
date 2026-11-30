using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/funding")]
public sealed class ProjectsFundingController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsFunding, ProjectsFundingResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.FundingSourceId, row.ApplicationId, row.ReferenceNumber, row.RequestedAmount, row.ApprovedAmount, row.ReceivedAmount, row.AwardedOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { ApplicationNumber = row.ProjectsApplications == null ? null : row.ProjectsApplications.ApplicationNumber };

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsFundingQuery query, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        var rows = Records<ProjectsFunding>(query).Where(row => row.ProjectId == projectId);
        if (query.FundingSourceId is long fundingSourceId) rows = rows.Where(row => row.FundingSourceId == fundingSourceId);
        if (query.ApplicationId is long applicationId) rows = rows.Where(row => row.ApplicationId == applicationId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.ReferenceNumber ?? "", pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.FundingSourceId, row.ApplicationId, row.ReferenceNumber, row.RequestedAmount, row.ApprovedAmount, row.ReceivedAmount, row.AwardedOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, ApplicationNumber = row.ProjectsApplications == null ? null : row.ProjectsApplications.ApplicationNumber }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        return await Detail(Db.ProjectsFunding.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsFundingRequest request, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        if (!await Db.CFundingSources.AnyAsync(item => item.Id == request.FundingSourceId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Fuente de financiamiento no disponible.");
        if (request.ApplicationId is long applicationId && !await Db.ProjectsApplications.AnyAsync(a => a.Id == applicationId && a.ProjectId == projectId && a.DeletedAt == null, ct))
            throw new ApiFault(400, "La postulación debe pertenecer al proyecto.");
        var row = new ProjectsFunding { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ProjectsFundingRequest request, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsFunding.Where(row => row.ProjectId == projectId), id, ct);

        if (!await Db.CFundingSources.AnyAsync(item => item.Id == request.FundingSourceId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Fuente de financiamiento no disponible.");
        if (request.ApplicationId is long applicationId && !await Db.ProjectsApplications.AnyAsync(a => a.Id == applicationId && a.ProjectId == projectId && a.DeletedAt == null, ct))
            throw new ApiFault(400, "La postulación debe pertenecer al proyecto.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long projectId, long id, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsFunding.Where(row => row.ProjectId == projectId), id, ct);
        if (await Db.ProjectsExpenses.AnyAsync(item => item.FundingId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ProjectsFundingDocuments.AnyAsync(item => item.FundingId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long projectId, long id, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsFunding.Where(row => row.ProjectId == projectId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ProjectsFundingResponse(long Id, long ProjectId, long FundingSourceId, long? ApplicationId, string? ReferenceNumber, decimal RequestedAmount, decimal ApprovedAmount, decimal ReceivedAmount, DateOnly? AwardedOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ApplicationNumber { get; init; }
}

public sealed class ProjectsFundingRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long FundingSourceId { get; init; }
    [Range(1, long.MaxValue)] public long? ApplicationId { get; init; }
    [StringLength(120)] public string? ReferenceNumber { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal RequestedAmount { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal ApprovedAmount { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal ReceivedAmount { get; init; }
    public DateOnly? AwardedOn { get; init; }

    public void Apply(ProjectsFunding row)
    {
        row.FundingSourceId = FundingSourceId;
        row.ApplicationId = ApplicationId;
        row.ReferenceNumber = RecordActions.Clean(ReferenceNumber);
        row.RequestedAmount = RequestedAmount;
        row.ApprovedAmount = ApprovedAmount;
        row.ReceivedAmount = ReceivedAmount;
        row.AwardedOn = AwardedOn;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsFundingQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? FundingSourceId { get; init; }
    [Range(1, long.MaxValue)] public long? ApplicationId { get; init; }
}
