using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Operations;

[ApiController]
[Route("api/v1/audit-logs")]
public sealed class AuditLogController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] AuditLogQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (query.From > query.To) throw new ApiFault(400, "Verifica el intervalo de fechas.");
        var rows = Db.AuditLogs.AsNoTracking().Where(a => query.IncludeDeleted || a.DeletedAt == null);
        if (query.ProjectId is long project) rows = rows.Where(a => a.ProjectId == project);
        if (query.ActorUserId is long actorId) rows = rows.Where(a => a.ActorUserId == actorId);
        if (query.EntityId is long entity) rows = rows.Where(a => a.EntityId == entity);
        if (query.EntitySchema is { Length: > 0 } schema) rows = rows.Where(a => a.EntitySchema == schema);
        if (query.EntityTable is { Length: > 0 } table) rows = rows.Where(a => a.EntityTable == table);
        if (query.From is DateTimeOffset from) rows = rows.Where(a => a.OccurredAt >= from.UtcDateTime);
        if (query.To is DateTimeOffset to) rows = rows.Where(a => a.OccurredAt <= to.UtcDateTime);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.Id), query,
            a => new { a.Id, a.ActorUserId, a.Action, a.EntitySchema, a.EntityTable, a.EntityId, a.ProjectId,
                a.OccurredAt, a.RequestId, ProjectCode = a.Project == null ? null : a.Project.ReferenceCode,
                ActorUserName = a.ActorUser == null ? null : a.ActorUser.FamilyName + " " + a.ActorUser.GivenName }, ct));
    }
}

public sealed class AuditLogQuery : PageQuery
{
    public long? ProjectId { get; init; }
    public long? ActorUserId { get; init; }
    public long? EntityId { get; init; }
    public string? EntitySchema { get; init; }
    public string? EntityTable { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
