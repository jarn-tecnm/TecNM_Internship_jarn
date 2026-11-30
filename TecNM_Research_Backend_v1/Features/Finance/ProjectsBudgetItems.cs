using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/budget-items")]
public sealed class ProjectsBudgetItemsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsBudgetItems, ProjectsBudgetItemsResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.BudgetCategoryId, row.Description, row.Quantity, row.UnitCost, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes);

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsBudgetItemsQuery query, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        var rows = Records<ProjectsBudgetItems>(query).Where(row => row.ProjectId == projectId);
        if (query.BudgetCategoryId is long budgetCategoryId) rows = rows.Where(row => row.BudgetCategoryId == budgetCategoryId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Description, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.BudgetCategoryId, row.Description, row.Quantity, row.UnitCost, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        return await Detail(Db.ProjectsBudgetItems.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsBudgetItemsRequest request, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        if (!await Db.CBudgetCategories.AnyAsync(item => item.Id == request.BudgetCategoryId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rubro presupuestal no disponible.");
        var row = new ProjectsBudgetItems { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ProjectsBudgetItemsRequest request, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsBudgetItems.Where(row => row.ProjectId == projectId), id, ct);

        if (!await Db.CBudgetCategories.AnyAsync(item => item.Id == request.BudgetCategoryId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rubro presupuestal no disponible.");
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
        var row = await Find(Db.ProjectsBudgetItems.Where(row => row.ProjectId == projectId), id, ct);
        if (await Db.ProjectsExpenses.AnyAsync(item => item.BudgetItemId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        if (await Db.ProjectsBudgetDocuments.AnyAsync(item => item.BudgetItemId == id && item.DeletedAt == null, ct))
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
        var row = await Find(Db.ProjectsBudgetItems.Where(row => row.ProjectId == projectId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ProjectsBudgetItemsResponse(long Id, long ProjectId, long BudgetCategoryId, string Description, decimal Quantity, decimal UnitCost, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes);

public sealed class ProjectsBudgetItemsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long BudgetCategoryId { get; init; }
    [Required] public string Description { get; init; } = "";
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal Quantity { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal UnitCost { get; init; }

    public void Apply(ProjectsBudgetItems row)
    {
        row.BudgetCategoryId = BudgetCategoryId;
        row.Description = Description.Trim();
        row.Quantity = Quantity;
        row.UnitCost = UnitCost;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsBudgetItemsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? BudgetCategoryId { get; init; }
}
