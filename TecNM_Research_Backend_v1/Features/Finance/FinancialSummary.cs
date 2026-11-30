using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Finance;

[ApiController]
[Route("api/v1/projects/{id:long:min(1)}/financial-summary")]
public sealed class FinancialSummaryController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireFinancialAccess(id, false, ct);
        var summary = await Db.Projects.Where(p => p.Id == id && p.DeletedAt == null).Select(p => new
        {
            projectId = p.Id,
            p.CurrencyId,
            budgetTotal = p.ProjectsBudgetItems.Where(b => b.DeletedAt == null).Sum(b => b.TotalAmount ?? b.Quantity * b.UnitCost),
            requestedTotal = p.ProjectsFunding.Where(f => f.DeletedAt == null).Sum(f => f.RequestedAmount),
            approvedTotal = p.ProjectsFunding.Where(f => f.DeletedAt == null).Sum(f => f.ApprovedAmount),
            receivedTotal = p.ProjectsFunding.Where(f => f.DeletedAt == null).Sum(f => f.ReceivedAmount),
            expensesTotal = p.ProjectsBudgetItems.Where(b => b.DeletedAt == null).SelectMany(b => b.ProjectsExpenses)
                .Where(e => e.DeletedAt == null).Sum(e => e.Amount)
        }).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Proyecto no disponible.");
        return Ok(summary);
    }
}
