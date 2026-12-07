using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ReferenceData;

[ApiController]
[Authorize(Policy = ResearchPolicies.Administrator)]
[Route("api/v1/catalogs")]
public sealed class CatalogAdministrationController(AppDbContext db, ICurrentActor actor) : ControllerBase
{
    [HttpGet]
    public IActionResult Index() => Ok(ManagedCatalogs.All.Values.Select(catalog => catalog.Metadata));

    [HttpGet("{catalog}")]
    public async Task<IActionResult> List(string catalog, [FromQuery] CatalogQuery query, CancellationToken ct)
    {
        var rows = ManagedCatalogs.Get(catalog).Rows(db);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            rows = rows.Where(row => row.Name.ToLower().Contains(term) || row.Code.ToLower().Contains(term));
        }
        if (query.IsActive is bool active)
            rows = rows.Where(row => row.IsActive == active);

        return Ok(await rows.OrderBy(row => row.Name).ThenBy(row => row.Id).ToPageAsync(query, ct));
    }

    [HttpGet("{catalog}/{id:long:min(1)}")]
    public async Task<IActionResult> Get(string catalog, long id, CancellationToken ct) =>
        Ok(await ManagedCatalogs.Get(catalog).Rows(db).SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new ApiFault(404, "Registro no encontrado."));

    [HttpPost("{catalog}")]
    public async Task<IActionResult> Create(string catalog, CatalogCreateRequest request, CancellationToken ct)
    {
        var definition = ManagedCatalogs.Get(catalog);
        var row = await definition.CreateAsync(Changes(), request, ct);
        return CreatedAtAction(nameof(Get), new { catalog, id = row.Id }, row);
    }

    [HttpPut("{catalog}/{id:long:min(1)}/name")]
    public async Task<IActionResult> Rename(string catalog, long id, CatalogNameRequest request, CancellationToken ct)
    {
        await ManagedCatalogs.Get(catalog).ChangeAsync(Changes(), id, request, ct);
        return NoContent();
    }

    [HttpPatch("{catalog}/{id:long:min(1)}/deactivate")]
    public async Task<IActionResult> Deactivate(string catalog, long id, CancellationToken ct)
    {
        await ManagedCatalogs.Get(catalog).ChangeAsync(Changes(), id, null, ct);
        return NoContent();
    }

    private CatalogChanges Changes() => new(db, actor.Id ?? throw new ApiFault(401, "Se requiere una sesión válida."),
        HttpContext.TraceIdentifier);
}

public sealed class CatalogQuery : PageQuery
{
    public bool? IsActive { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CatalogCreateRequest(
    [Required, StringLength(80), RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9_.-]*$")] string Code,
    [Required, StringLength(250)] string Name,
    [Range(1, long.MaxValue)] long? RelatedId,
    [RegularExpression(@"^[A-Za-z]{2}$")] string? CountryCode);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CatalogNameRequest([Required, StringLength(250)] string Name);

internal sealed record CatalogMetadata(string Key, string Name, string Group, CatalogReference? Reference = null,
    bool HasCountry = false, int? CodeLength = null);

internal sealed record CatalogReference(string Catalog, string Label, bool Required = true);

internal sealed class CatalogRow
{
    public long Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public bool IsActive { get; init; }
    public bool CanDeactivate { get; init; }
}

internal sealed record CatalogChanges(AppDbContext Db, long ActorId, string RequestId);

internal abstract class ManagedCatalog(CatalogMetadata metadata)
{
    public CatalogMetadata Metadata { get; } = metadata;
    public abstract IQueryable<CatalogRow> Rows(AppDbContext db);
    public abstract Task<CatalogRow> CreateAsync(CatalogChanges changes, CatalogCreateRequest request, CancellationToken ct);
    public abstract Task ChangeAsync(CatalogChanges changes, long id, CatalogNameRequest? name, CancellationToken ct);
}

internal sealed class ManagedCatalog<T>(CatalogMetadata metadata, Func<long?, string?, T>? factory = null,
    bool uppercase = false, string[]? requiredCodes = null) : ManagedCatalog(metadata) where T : class, ICatalogRecord, new()
{
    private readonly string[] required = requiredCodes ?? [];

    public override IQueryable<CatalogRow> Rows(AppDbContext db) =>
        db.Set<T>().AsNoTracking().Where(row => row.DeletedAt == null)
            .Select(row => new CatalogRow
            {
                Id = row.Id, Code = row.Code, Name = row.Name, IsActive = row.IsActive,
                CanDeactivate = row.IsActive && !required.Contains(row.Code)
            });

    public override async Task<CatalogRow> CreateAsync(CatalogChanges changes, CatalogCreateRequest request, CancellationToken ct)
    {
        var db = changes.Db;
        var code = uppercase ? RecordActions.Code(request.Code) : request.Code.ToLowerInvariant();
        if (Metadata.CodeLength is int length && (code.Length != length || !code.All(char.IsAsciiLetter)))
            throw new ApiFault(400, $"El código debe contener {length} letras.");
        if (Metadata.HasCountry != !string.IsNullOrEmpty(request.CountryCode))
            throw new ApiFault(400, Metadata.HasCountry ? "Indica el código de país." : "Este catálogo no requiere país.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await CatalogReferences.ValidateAsync(db, Metadata.Reference, request.RelatedId, ct);
        await CatalogAudit.LockAsync(db, Metadata.Key, ct);
        var comparisonCode = code.ToUpperInvariant();
        if (await db.Set<T>().AnyAsync(row => row.Code.ToUpper() == comparisonCode, ct))
            throw new ApiFault(409, "El código ya está registrado.");

        var row = factory?.Invoke(request.RelatedId, request.CountryCode?.ToUpperInvariant()) ?? new T();
        row.Code = code;
        row.Name = request.Name.Trim();
        row.IsActive = true;
        row.IsVisible = true;
        RecordActions.Created(row, changes.ActorId);
        db.Add(row);
        await db.SaveChangesAsync(ct);
        ResearchAudit.Add<T>(db, "create", row.Id, null, changes.ActorId, changes.RequestId,
            new { after = new { row.Code, row.Name, row.IsActive, request.RelatedId, countryCode = request.CountryCode?.ToUpperInvariant() } });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new CatalogRow
        {
            Id = row.Id, Code = row.Code, Name = row.Name, IsActive = true, CanDeactivate = !required.Contains(row.Code)
        };
    }

    public override async Task ChangeAsync(CatalogChanges changes, long id, CatalogNameRequest? name, CancellationToken ct)
    {
        var db = changes.Db;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await CatalogAudit.LockAsync(db, Metadata.Key, ct);
        var row = await RecordActions.FindAsync<T>(db, id, ct);
        var before = new { row.Name, row.IsActive };
        if (name is null)
        {
            if (required.Contains(row.Code))
                throw new ApiFault(409, "El sistema requiere que este registro permanezca activo.");
            if (row.IsActive)
                RecordActions.SetActive(row, false, changes.ActorId);
        }
        else if (row.Name != name.Name.Trim())
        {
            row.Name = name.Name.Trim();
            RecordActions.Updated(row, changes.ActorId);
        }

        if (before.Name != row.Name || before.IsActive != row.IsActive)
        {
            ResearchAudit.Add<T>(db, name is null ? "deactivate" : "rename", id, null, changes.ActorId, changes.RequestId,
                new { row.Code, before, after = new { row.Name, row.IsActive } });
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
    }
}

internal static class CatalogAudit
{
    // Serializa altas y cambios de estado por catálogo. El log se escribe en la misma transacción.
    public static Task LockAsync(AppDbContext db, string catalog, CancellationToken ct)
    {
        var key = "research.catalog." + catalog;
        return db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
    }

    public static object Snapshot<T>(AppDbContext db, T row) where T : class, ICatalogRecord =>
        db.Entry(row).Properties.ToDictionary(property => property.Metadata.Name, property => property.CurrentValue);

    public static Task SaveAsync<T>(AppDbContext db, T row, long? actor, string? requestId, string action, object? before,
        CancellationToken ct) where T : class, ICatalogRecord
    {
        ResearchAudit.Add<T>(db, action, row.Id, null, actor, requestId, new { before, after = Snapshot(db, row) });
        return db.SaveChangesAsync(ct);
    }

}
