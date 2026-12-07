using Microsoft.AspNetCore.Authorization;
using System.Linq.Expressions;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Features.ReferenceData;

namespace TecNM.Research.Features.Documents;

[ApiController]
[Authorize(Policy = ResearchPolicies.Administrator)]
[Route("api/v1/document-types")]
public class DocumentTypesController(DocumentTypesService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] PageQuery query, CancellationToken ct) => Ok(await service.ListAsync(query, ct));
    [HttpGet("options")] public async Task<IActionResult> Options(CancellationToken ct) => Ok(await service.OptionsAsync(ct));
    [HttpGet("{id:long:min(1)}")] public async Task<IActionResult> Get(long id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));
    [HttpPost] public async Task<IActionResult> Create(DocumentTypesCreateRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }
    [HttpPut("{id:long:min(1)}")] public async Task<IActionResult> Update(long id, DocumentTypesUpdateRequest request, CancellationToken ct) => Ok(await service.UpdateAsync(id, request, ct));
    [HttpPatch("{id:long:min(1)}/active")] public async Task<IActionResult> Active(long id, ActiveRequest request, CancellationToken ct) { await service.ActiveAsync(id, request.IsActive!.Value, ct); return NoContent(); }
    [HttpPatch("{id:long:min(1)}/visibility")] public async Task<IActionResult> Visibility(long id, VisibilityRequest request, CancellationToken ct) { await service.VisibilityAsync(id, request.IsVisible!.Value, ct); return NoContent(); }
    [HttpDelete("{id:long:min(1)}")] public async Task<IActionResult> Delete(long id, CancellationToken ct) { await service.DeleteAsync(id, ct); return NoContent(); }
    [HttpPatch("{id:long:min(1)}/restore")] public async Task<IActionResult> Restore(long id, CancellationToken ct) { await service.RestoreAsync(id, ct); return NoContent(); }
}

public class DocumentTypesUpdateRequest
{
    [Required, StringLength(80)] public string Code { get; set; } = "";
    [Required, StringLength(250)] public string Name { get; set; } = "";
    public string? Description { get; set; }
    [Range(0, int.MaxValue)] public int DisplayOrder { get; set; }
    public string? Notes { get; set; }
    [Range(1, long.MaxValue)] public long? TemplateId { get; set; }
}
public sealed class DocumentTypesCreateRequest : DocumentTypesUpdateRequest { }
public record DocumentTypesResponse(long Id, string Code, string Name, string? Description, long? TemplateId, string? TemplateName, bool IsActive, bool IsVisible, int DisplayOrder, string? Notes, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

public sealed record DocumentTypeOption(long Id, string Code, string Name, string SystemCode);

public class DocumentTypesService(AppDbContext db, ICurrentActor actor, IHttpContextAccessor http)
{
    private IQueryable<CDocumentTypes> Read(bool includeDeleted = false) => db.CDocumentTypes.AsNoTracking().Where(e => includeDeleted || e.DeletedAt == null).OrderBy(e => e.DisplayOrder).ThenBy(e => e.Id);
    private static readonly Expression<Func<CDocumentTypes, DocumentTypesResponse>> Projection = e => new DocumentTypesResponse(e.Id, EF.Property<string?>(e, "DisplayCode") ?? e.Code, e.Name, e.Description, e.TemplateId, e.Template == null ? null : e.Template.Name, e.IsActive, e.IsVisible, e.DisplayOrder, e.Notes, e.CreatedAt, e.UpdatedAt, e.DeletedAt);
    public async Task<PageResponse<DocumentTypesResponse>> ListAsync(PageQuery query, CancellationToken ct)
    {
        var rows = Read(query.IncludeDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var term = query.Search.Trim().ToLowerInvariant(); rows = rows.Where(e => (EF.Property<string?>(e, "DisplayCode") ?? e.Code).ToLower().Contains(term) || e.Name.ToLower().Contains(term)); }
        return await rows.ToPageAsync(query, Projection, ct);
    }
    public async Task<DocumentTypesResponse> GetAsync(long id, CancellationToken ct) => await Read().Where(e => e.Id == id).Select(Projection).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Registro no encontrado.");
    public Task<List<DocumentTypeOption>> OptionsAsync(CancellationToken ct) =>
        db.CDocumentTypes.AsNoTracking().Where(e => e.IsActive && e.IsVisible && e.DeletedAt == null)
            .OrderBy(e => e.DisplayOrder).ThenBy(e => EF.Property<string?>(e, "DisplayCode") ?? e.Code)
            .ThenBy(e => e.Name).ThenBy(e => e.Id)
            .Select(e => new DocumentTypeOption(e.Id, EF.Property<string?>(e, "DisplayCode") ?? e.Code, e.Name, e.Code))
            .Take(200).ToListAsync(ct);
    public async Task<DocumentTypesResponse> CreateAsync(DocumentTypesCreateRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockTemplateAsync(request.TemplateId, ct);
        await CatalogAudit.LockAsync(db, "document-types", ct);
        await ValidateAsync(request, null, ct);
        var e = new CDocumentTypes { IsActive = true, IsVisible = true };
        Apply(request, e);
        RecordActions.Created(e, actor.Id);
        db.CDocumentTypes.Add(e);
        db.Entry(e).Property("DisplayCode").CurrentValue = RecordActions.Code(request.Code);
        await db.SaveChangesAsync(ct);
        await AuditAsync(e, "create", null, ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(e.Id, ct);
    }
    public async Task<DocumentTypesResponse> UpdateAsync(long id, DocumentTypesUpdateRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockTemplateAsync(request.TemplateId, ct);
        await CatalogAudit.LockAsync(db, "document-types", ct);
        var e = await RecordActions.FindAsync<CDocumentTypes>(db, id, ct);
        var before = CatalogAudit.Snapshot(db, e);
        await ValidateAsync(request, id, ct);
        Apply(request, e);
        db.Entry(e).Property("DisplayCode").CurrentValue = RecordActions.Code(request.Code);
        RecordActions.Updated(e, actor.Id);
        await AuditAsync(e, "update", before, ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(id, ct);
    }
    private async Task LockTemplateAsync(long? id, CancellationToken ct)
    {
        if (!id.HasValue) return;
        var code = await db.CDocumentTemplates.Where(t => t.Id == id.Value).Select(t => t.Code).SingleOrDefaultAsync(ct) ?? throw new ApiFault(400, "Plantilla no encontrada.");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({code}, 0))", ct);
    }
    private async Task ValidateAsync(DocumentTypesUpdateRequest request, long? id, CancellationToken ct)
    {
        Paging.Validate(request);
        var code = RecordActions.Code(request.Code);
        if (await db.CDocumentTypes.AnyAsync(e => e.Id != id && ((EF.Property<string?>(e, "DisplayCode") ?? e.Code).ToUpper() == code || id == null && e.Code.ToUpper() == code), ct)) throw new ApiFault(409, "El código ya está registrado, incluso entre registros eliminados.");
        if (request.TemplateId.HasValue && !await db.CDocumentTemplates.AnyAsync(t => t.Id == request.TemplateId && t.IsCurrent && t.IsActive && t.DeletedAt == null, ct)) throw new ApiFault(400, "La plantilla debe existir y ser una versión vigente y activa.");
    }
    private static void Apply(DocumentTypesUpdateRequest request, CDocumentTypes e)
    {
        var code = RecordActions.Code(request.Code);
        if (e.Id == 0)
            e.Code = string.Equals(code, ManagedCatalogs.AuthorizationDocumentCode, StringComparison.OrdinalIgnoreCase)
                ? ManagedCatalogs.AuthorizationDocumentCode : code;
        e.Name = request.Name.Trim();
        e.Description = RecordActions.Clean(request.Description);
        e.DisplayOrder = request.DisplayOrder;
        e.Notes = RecordActions.Clean(request.Notes);
        e.TemplateId = request.TemplateId;
    }
    public async Task ActiveAsync(long id, bool active, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var e = await RecordActions.FindAsync<CDocumentTypes>(db, id, ct);
        var templateId = e.TemplateId;
        await LockTemplateAsync(templateId, ct);
        await CatalogAudit.LockAsync(db, "document-types", ct);
        await db.Entry(e).ReloadAsync(ct);
        if (db.Entry(e).State == EntityState.Detached || e.DeletedAt != null) throw new ApiFault(404, "Tipo eliminado.");
        if (templateId != e.TemplateId) throw new ApiFault(409, "La plantilla cambió. Actualiza el registro e inténtalo de nuevo.");
        if (!active) RequireOptionalType(e);
        if (active && e.TemplateId.HasValue && !await db.CDocumentTemplates.AnyAsync(t => t.Id == e.TemplateId.Value && t.IsCurrent && t.IsActive && t.DeletedAt == null, ct)) throw new ApiFault(409, "Asigna una plantilla activa y vigente antes de activar el tipo.");
        var before = CatalogAudit.Snapshot(db, e);
        RecordActions.SetActive(e, active, actor.Id);
        await AuditAsync(e, active ? "activate" : "deactivate", before, ct);
        await transaction.CommitAsync(ct);
    }
    public Task VisibilityAsync(long id, bool visible, CancellationToken ct) =>
        ChangeAsync(id, "visibility", row => RecordActions.SetVisible(row, visible, actor.Id), ct);

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await CatalogAudit.LockAsync(db, "document-types", ct);
        var row = await RecordActions.FindAsync<CDocumentTypes>(db, id, ct);
        RequireOptionalType(row);
        if (await db.Documents.AnyAsync(d => d.DocumentTypeId == id && d.DeletedAt == null, ct) || await db.CallsDocumentRequirements.AnyAsync(r => r.DocumentTypeId == id && r.DeletedAt == null, ct))
            throw new ApiFault(409, "El catálogo está relacionado con registros vigentes. Desactívalo en lugar de eliminarlo.");
        var before = CatalogAudit.Snapshot(db, row);
        RecordActions.Delete(row, actor.Id);
        await AuditAsync(row, "delete", before, ct);
        await tx.CommitAsync(ct);
    }

    public Task RestoreAsync(long id, CancellationToken ct) =>
        ChangeAsync(id, "restore", row => RecordActions.Restore(row, actor.Id), ct);

    private async Task ChangeAsync(long id, string action, Action<CDocumentTypes> change, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await CatalogAudit.LockAsync(db, "document-types", ct);
        var restoring = action == "restore";
        var row = await RecordActions.FindAsync<CDocumentTypes>(db, id, ct, restoring);
        if (restoring && row.DeletedAt == null) return;
        var before = CatalogAudit.Snapshot(db, row);
        change(row);
        await AuditAsync(row, action, before, ct);
        await tx.CommitAsync(ct);
    }

    private static void RequireOptionalType(CDocumentTypes row)
    {
        if (row.Code == ManagedCatalogs.AuthorizationDocumentCode)
            throw new ApiFault(409, "El tipo documental de autorización académica debe permanecer disponible.");
    }

    private Task AuditAsync(CDocumentTypes row, string action, object? before, CancellationToken ct) =>
        CatalogAudit.SaveAsync(db, row, actor.Id, http.HttpContext?.TraceIdentifier, action, before, ct);
}
