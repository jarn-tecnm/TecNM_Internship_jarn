using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Calls;

[ApiController]
[AllowAnonymous]
[Route("api/v1")]
public sealed class PublicCallsController(AppDbContext db) : ControllerBase
{
    private static readonly Expression<Func<CCalls, PublicCall>> Projection = c =>
        new(c.Id, c.Code, c.Name, c.Description, c.Organization.Name, c.CallType.Name, c.OpensAt, c.ClosesAt);

    private IQueryable<CCalls> Published() => db.CCalls.AsNoTracking().Where(c => c.IsActive && c.IsVisible && c.DeletedAt == null
        && c.Organization.IsActive && c.Organization.IsVisible && c.Organization.DeletedAt == null
        && c.CallType.IsActive && c.CallType.IsVisible && c.CallType.DeletedAt == null);

    [HttpGet("calls/open")]
    public async Task<IActionResult> Open([FromQuery] CallsQuery query, CancellationToken ct)
    {
        if (query.IncludeDeleted) throw new ApiFault(400, "No se admiten registros eliminados en la consulta pública.");
        var now = DateTime.UtcNow;
        var rows = Published().Where(c => c.OpensAt <= now && c.ClosesAt > now);
        if (query.OrganizationId is long organization) rows = rows.Where(c => c.OrganizationId == organization);
        if (query.CallTypeId is long type) rows = rows.Where(c => c.CallTypeId == type);
        if (query.StatusId != null && query.StatusId != 3) rows = rows.Where(c => false);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(c => EF.Functions.ILike(c.Name, pattern) || EF.Functions.ILike(c.Code, pattern));
        }
        return Ok(await Paging.ToPageAsync(rows.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id), query, Projection, ct));
    }

    [HttpGet("public/calls/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var call = await Published().Where(c => c.Id == id).Select(Projection).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Convocatoria no disponible.");
        var requirements = await db.CallsRequirements.Where(r => r.CallId == id && r.IsActive && r.IsVisible && r.DeletedAt == null)
            .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Title).ThenBy(r => r.Id)
            .Select(r => new { r.Id, r.Title, r.Description, r.IsRequired }).ToArrayAsync(ct);
        var documentRequirements = await db.CallsDocumentRequirements.Where(r => r.CallId == id && r.IsActive && r.IsVisible
            && r.DeletedAt == null && r.DocumentType.IsActive && r.DocumentType.DeletedAt == null && r.DocumentType.IsVisible)
            .OrderBy(r => r.DisplayOrder).ThenBy(r => r.Title).ThenBy(r => r.Id)
            .Select(r => new { r.Id, r.Title, r.WorkflowStage, r.IsRequired, r.DocumentTypeId, documentTypeName = r.DocumentType.Name })
            .ToArrayAsync(ct);
        return Ok(new { call, requirements, documentRequirements });
    }
}

public sealed record PublicCall(long Id, string Code, string Name, string? Description,
    string OrganizationName, string CallTypeName, DateTime OpensAt, DateTime ClosesAt);

internal static class CallConcurrency
{
    public static Task LockAsync(AppDbContext db, long callId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM calls.c_calls WHERE id = {callId} FOR UPDATE", ct);
}
