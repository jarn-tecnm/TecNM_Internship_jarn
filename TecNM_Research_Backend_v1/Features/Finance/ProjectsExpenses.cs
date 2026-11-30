using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/budget-items/{budgetItemId:long:min(1)}/expenses")]
public sealed class ProjectsExpensesController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsExpenses, ProjectsExpensesResponse>> ToResponse = row =>
        new(row.Id, row.BudgetItemId, row.FundingId, row.Description, row.SpentOn, row.Amount, row.SupplierName, row.ReceiptNumber, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { FundingNumber = row.Funding == null ? null : row.Funding.ReferenceNumber };

    [HttpGet]
    public async Task<IActionResult> List(long budgetItemId, [FromQuery] ProjectsExpensesQuery query, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, false, ct);
        var rows = Records<ProjectsExpenses>(query).Where(row => row.BudgetItemId == budgetItemId);
        if (query.FundingId is long fundingId) rows = rows.Where(row => row.FundingId == fundingId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.Description, pattern) || EF.Functions.ILike(row.SupplierName ?? "", pattern) || EF.Functions.ILike(row.ReceiptNumber ?? "", pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.BudgetItemId, row.FundingId, row.Description, row.SpentOn, row.Amount, row.SupplierName, row.ReceiptNumber, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, FundingNumber = row.Funding == null ? null : row.Funding.ReferenceNumber }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long budgetItemId, long id, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, false, ct);
        return await Detail(Db.ProjectsExpenses.Where(row => row.BudgetItemId == budgetItemId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long budgetItemId, ProjectsExpensesRequest request, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        if (request.Amount <= 0 || (request.FundingId is long fundingId && !await Db.ProjectsFunding.AnyAsync(f => f.Id == fundingId && f.ProjectId == projectId && f.DeletedAt == null, ct)))
            throw new ApiFault(400, "Verifica el importe y el financiamiento del proyecto.");
        var row = new ProjectsExpenses { BudgetItemId = budgetItemId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { budgetItemId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long budgetItemId, long id, ProjectsExpensesRequest request, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsExpenses.Where(row => row.BudgetItemId == budgetItemId), id, ct);

        if (request.Amount <= 0 || (request.FundingId is long fundingId && !await Db.ProjectsFunding.AnyAsync(f => f.Id == fundingId && f.ProjectId == projectId && f.DeletedAt == null, ct)))
            throw new ApiFault(400, "Verifica el importe y el financiamiento del proyecto.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long budgetItemId, long id, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsExpenses.Where(row => row.BudgetItemId == budgetItemId), id, ct);
        if (await Db.ProjectsExpensesDocuments.AnyAsync(item => item.ExpenseId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long budgetItemId, long id, CancellationToken ct)
    {
        var projectId = await Db.ProjectsBudgetItems.Where(row => row.Id == budgetItemId && row.DeletedAt == null)
            .Select(row => (long?)row.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
        await RequireFinancialAccess(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireFinancialAccess(projectId, true, ct);
        var row = await Find(Db.ProjectsExpenses.Where(row => row.BudgetItemId == budgetItemId), id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }
}

public sealed record ProjectsExpensesResponse(long Id, long BudgetItemId, long? FundingId, string Description, DateOnly SpentOn, decimal Amount, string? SupplierName, string? ReceiptNumber, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? FundingNumber { get; init; }
}

public sealed class ProjectsExpensesRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long? FundingId { get; init; }
    [Required] public string Description { get; init; } = "";
    public DateOnly SpentOn { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal Amount { get; init; }
    [StringLength(250)] public string? SupplierName { get; init; }
    [StringLength(120)] public string? ReceiptNumber { get; init; }

    public void Apply(ProjectsExpenses row)
    {
        row.FundingId = FundingId;
        row.Description = Description.Trim();
        row.SpentOn = SpentOn;
        row.Amount = Amount;
        row.SupplierName = RecordActions.Clean(SupplierName);
        row.ReceiptNumber = RecordActions.Clean(ReceiptNumber);
        ApplyPresentation(row);
    }
}

public sealed class ProjectsExpensesQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? FundingId { get; init; }
}
