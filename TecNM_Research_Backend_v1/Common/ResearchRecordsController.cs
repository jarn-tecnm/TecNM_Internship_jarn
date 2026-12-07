using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Common;

public abstract class ResearchRecordsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access) : ControllerBase
{
    protected AppDbContext Db => db;
    protected ResearchAccessProfile Access => access;
    protected long ActorId => actor.Id ?? throw new ApiFault(401, "Se requiere una sesión válida.");

    protected async Task<bool> IsAdministrator(CancellationToken ct) => (await access.GetAsync(ct)).Administrator;

    protected async Task RequireAdministrator(CancellationToken ct)
    {
        if (!await IsAdministrator(ct)) throw new ApiFault(403, "Se requieren permisos de administración.");
    }

    protected async Task RequireOwnProfile(long userId, CancellationToken ct)
    {
        if (ActorId != userId) await RequireAdministrator(ct);
    }

    protected async Task<IQueryable<Projects>> ReadableProjects(CancellationToken ct)
    {
        var profile = await access.GetAsync(ct);
        var projects = db.Projects.AsNoTracking();
        if (profile.Administrator) return projects;
        if (!profile.Permissions.Contains("projects.read")) return projects.Where(p => false);
        var id = ActorId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return projects.Where(p => p.IsActive && p.DeletedAt == null &&
            (p.ProjectsResearchers.Any(r => r.IsActive && r.DeletedAt == null && r.StartsOn <= today && (r.EndsOn == null || r.EndsOn >= today) && r.Researcher.UserId == id
                && r.Researcher.IsActive && r.Researcher.DeletedAt == null)
             || p.ProjectsStudents.Any(s => s.IsActive && s.DeletedAt == null && s.StartsOn <= today && (s.EndsOn == null || s.EndsOn >= today) && s.Student.UserId == id
                && s.Student.IsActive && s.Student.DeletedAt == null)));
    }

    protected async Task RequireProject(long projectId, bool write, CancellationToken ct, bool submission = false)
    {
        var profile = await access.GetAsync(ct);
        if (submission && !profile.Permissions.Contains("projects.submit"))
            throw new ApiFault(403, "Se requiere permiso de envío.");
        if (!await (await ReadableProjects(ct)).AnyAsync(p => p.Id == projectId && p.DeletedAt == null, ct))
            throw new ApiFault(404, "Proyecto no disponible.");
        if (profile.Administrator || !write) return;

        var userId = ActorId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if ((!submission && !profile.Permissions.Contains("projects.edit"))
            || !await db.ProjectsLeads.AnyAsync(l => l.IsCurrent && l.IsActive && l.DeletedAt == null
                && l.ProjectResearcher.ProjectId == projectId && l.ProjectResearcher.IsActive
                && l.ProjectResearcher.DeletedAt == null && l.ProjectResearcher.StartsOn <= today && l.ProjectResearcher.EndsOn == null
                && l.ProjectResearcher.Researcher.UserId == userId && l.ProjectResearcher.Researcher.IsActive
                && l.ProjectResearcher.Researcher.DeletedAt == null, ct))
            throw new ApiFault(403, "Se requiere autorización para editar este proyecto.");
    }

    protected Task LockProject(long id, CancellationToken ct) =>
        Db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM research.projects WHERE id = {id} FOR UPDATE", ct);

    protected async Task RequireFinancialAccess(long projectId, bool write, CancellationToken ct)
    {
        await RequireProject(projectId, write, ct);
        var profile = await access.GetAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (!profile.Administrator && !await db.ProjectsResearchers.AnyAsync(r => r.ProjectId == projectId
            && r.IsActive && r.DeletedAt == null && r.StartsOn <= today && (r.EndsOn == null || r.EndsOn >= today) && r.Researcher.UserId == ActorId
            && r.Researcher.IsActive && r.Researcher.DeletedAt == null, ct))
            throw new ApiFault(403, "La información financiera requiere autorización.");
    }

    protected IQueryable<T> Records<T>(PageQuery query) where T : class, IAuditedRecord =>
        db.Set<T>().AsNoTracking().Where(row => query.IncludeDeleted || row.DeletedAt == null);

    protected async Task<IActionResult> Page<T, TResponse>(IQueryable<T> source, PageQuery query,
        Expression<Func<T, TResponse>> response, CancellationToken ct) where T : class, IAuditedRecord
    {
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        return Ok(await source.ToPageAsync(query, response, ct));
    }

    protected async Task<T> Find<T>(IQueryable<T> source, long id, CancellationToken ct, bool deleted = false)
        where T : class, IAuditedRecord =>
        await source.SingleOrDefaultAsync(row => row.Id == id && (deleted || row.DeletedAt == null), ct)
        ?? throw new ApiFault(404, "Registro no encontrado.");

    protected async Task<IActionResult> Detail<T, TResponse>(IQueryable<T> source, long id,
        Expression<Func<T, TResponse>> response, CancellationToken ct) where T : class, IAuditedRecord where TResponse : class =>
        Ok(await source.AsNoTracking().Where(row => row.Id == id && row.DeletedAt == null).Select(response).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Registro no encontrado."));

    protected void Audit<T>(string action, long entityId, long? projectId) where T : class =>
        ResearchAudit.Add<T>(Db, action, entityId, projectId, ActorId, HttpContext.TraceIdentifier);

    protected async Task Insert<T>(T row, long? projectId, CancellationToken ct) where T : class, IAuditedRecord
    {
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        RecordActions.Created(row, ActorId);
        db.Set<T>().Add(row);
        await db.SaveChangesAsync(ct);
        Audit<T>("create", row.Id, projectId);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    protected async Task Save<T>(T row, string action, long? projectId, CancellationToken ct) where T : class, IAuditedRecord
    {
        RecordActions.Updated(row, ActorId);
        ResearchAudit.Add<T>(db, action, row.Id, projectId, ActorId, HttpContext.TraceIdentifier,
            action == "update" ? ResearchAudit.PresentationChange(db, row) : null);
        await db.SaveChangesAsync(ct);
    }

    protected static void CheckDates(DateOnly start, DateOnly? end)
    {
        if (start == default || end < start) throw new ApiFault(400, "Verifica el periodo indicado.");
    }
}

public class ResearchRecordRequest
{
    [Range(0, int.MaxValue)] public int DisplayOrder { get; init; }
    public string? Notes { get; init; }
    public void ApplyPresentation(IAuditedRecord row)
    {
        row.DisplayOrder = DisplayOrder;
        row.Notes = RecordActions.Clean(Notes);
    }
}

public static class ResearchAudit
{
    private static readonly string[] PresentationFields = ["DisplayOrder", "Code", "ReferenceCode", "Name", "Title", "GivenName", "FamilyName"];

    public static object? PresentationChange<T>(AppDbContext db, T row) where T : class
    {
        var changes = db.Entry(row).Properties.Where(property => PresentationFields.Contains(property.Metadata.Name)
            && !Equals(property.OriginalValue, property.CurrentValue)).ToArray();
        if (changes.Length == 0) return null;
        return new
        {
            before = changes.ToDictionary(p => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(p.Metadata.Name), p => p.OriginalValue),
            after = changes.ToDictionary(p => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(p.Metadata.Name), p => p.CurrentValue),
        };
    }

    public static void Add<T>(AppDbContext db, string action, long entityId, long? projectId, long? actorId, string? requestId, object? details = null)
        where T : class
    {
        var entity = db.Model.FindEntityType(typeof(T))!;
        db.AuditLogs.Add(new AuditLogs
        {
            ActorUserId = actorId, Action = action, EntityId = entityId, ProjectId = projectId,
            EntitySchema = entity.GetSchema()!, EntityTable = entity.GetTableName()!,
            RequestId = requestId, OccurredAt = DateTime.UtcNow, Details = details is null ? "{}" : System.Text.Json.JsonSerializer.Serialize(details, System.Text.Json.JsonSerializerOptions.Web)
        });
    }
}
