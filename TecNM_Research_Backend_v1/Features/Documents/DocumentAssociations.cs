using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Infrastructure;

namespace TecNM.Research.Features.Documents;

public interface IVersionedDocument : IAuditedRecord
{
    long DocumentId { get; set; }
    long DocumentTypeId { get; set; }
    string Title { get; set; }
    int VersionNumber { get; set; }
    bool IsCurrent { get; set; }
    Entities.Documents Documents { get; set; }
}

[ApiController]
public abstract class DocumentAssociationsController<T>(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access,
    ILocalFileStorage storage) : ResearchRecordsController(db, actor, access) where T : class, IVersionedDocument, new()
{
    protected abstract IQueryable<T> ForOwner(long ownerId);
    protected abstract T NewAssociation(long ownerId);
    protected abstract string OwnerField { get; }
    protected abstract Task<long> AuthorizeOwner(long ownerId, bool write, CancellationToken ct);

    [HttpGet]
    public async Task<IActionResult> List(long ownerId, [FromQuery] AssociationsQuery query, CancellationToken ct)
    {
        await AuthorizeOwner(ownerId, false, ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var rows = ForOwner(ownerId).Where(x => (query.IncludeDeleted || x.DeletedAt == null)
            && (query.DocumentTypeId == null || query.DocumentTypeId == x.DocumentTypeId));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(x => EF.Functions.ILike(x.Title, pattern));
        }
        var page = await rows.OrderByDescending(x => x.VersionNumber).ThenByDescending(x => x.Id).Select(x => new
        {
            x.Id, x.DocumentId, x.DocumentTypeId, x.Title, x.VersionNumber, x.IsCurrent, x.IsVisible,
            x.Documents.OriginalFileName, x.Documents.MediaType, x.Documents.SizeBytes, x.Documents.Sha256
        }).ToPageAsync(query, ct);
        return Ok(new { items = page.Items.Select(x => FormatResponse(ownerId, x.Id, x.DocumentId, x.DocumentTypeId, x.Title,
            x.VersionNumber, x.IsCurrent, x.IsVisible, x.OriginalFileName, x.MediaType, x.SizeBytes, x.Sha256)),
            page.TotalCount, page.PageNumber, page.PageSize, page.TotalPages, page.HasPreviousPage, page.HasNextPage });
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long ownerId, long id, CancellationToken ct)
    {
        await AuthorizeOwner(ownerId, false, ct);
        return Ok(await ReadResponse(ownerId, id, ct));
    }

    [HttpGet("{id:long:min(1)}/download")]
    public async Task<IActionResult> Download(long ownerId, long id, CancellationToken ct)
    {
        await AuthorizeOwner(ownerId, false, ct);
        var file = await ForOwner(ownerId).Where(x => x.Id == id && x.DeletedAt == null && x.Documents.DeletedAt == null)
            .Select(x => new { x.Documents.StorageKey, x.Documents.MediaType, x.Documents.OriginalFileName })
            .SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Archivo no disponible.");
        return File(storage.Open(file.StorageKey), file.MediaType, file.OriginalFileName, enableRangeProcessing: true);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long ownerId, AssociationRequest request, CancellationToken ct)
    {
        var projectId = await AuthorizeOwner(ownerId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await AuthorizeOwner(ownerId, true, ct);
        var admin = await IsAdministrator(ct);
        var doc = await Db.Documents.SingleOrDefaultAsync(d => d.Id == request.DocumentId && d.IsActive && d.DeletedAt == null
            && (admin || d.UploadedBy == ActorId), ct) ?? throw new ApiFault(404, "Archivo no disponible.");
        var title = request.Title.Trim();
        var group = ForOwner(ownerId).Where(x => x.Title.Trim().ToLower() == title.ToLower() && x.DocumentTypeId == doc.DocumentTypeId);
        var previous = await group.SingleOrDefaultAsync(x => x.IsCurrent && x.DeletedAt == null, ct);
        var max = await group.MaxAsync(x => (int?)x.VersionNumber, ct) ?? 0;
        if (previous is not null)
        {
            previous.IsCurrent = false;
            await Save(previous, "set_current", projectId, ct);
        }
        var row = NewAssociation(ownerId);
        row.DocumentId = doc.Id;
        row.DocumentTypeId = doc.DocumentTypeId;
        row.Title = title;
        row.VersionNumber = max + 1;
        row.IsCurrent = true;
        row.IsActive = true;
        row.IsVisible = false;
        RecordActions.Created(row, ActorId);
        Db.Set<T>().Add(row);
        await Db.SaveChangesAsync(ct);
        Audit<T>("create", row.Id, projectId);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { ownerId, id = row.Id }, await ReadResponse(ownerId, row.Id, ct));
    }

    [HttpPatch("{id:long:min(1)}/current")]
    public async Task<IActionResult> Current(long ownerId, long id, CancellationToken ct)
    {
        var projectId = await AuthorizeOwner(ownerId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await AuthorizeOwner(ownerId, true, ct);
        var row = await Find(ForOwner(ownerId), id, ct);
        if (row.IsCurrent) return NoContent();
        var previous = await ForOwner(ownerId).SingleOrDefaultAsync(x => x.IsCurrent && x.DeletedAt == null
            && x.DocumentTypeId == row.DocumentTypeId && x.Title.Trim().ToLower() == row.Title.Trim().ToLower(), ct);
        if (previous is not null)
        {
            previous.IsCurrent = false;
            await Save(previous, "set_current", projectId, ct);
        }
        row.IsCurrent = true;
        await Save(row, "set_current", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/visibility")]
    public async Task<IActionResult> Visibility(long ownerId, long id, VisibilityRequest request, CancellationToken ct)
    {
        var projectId = await AuthorizeOwner(ownerId, true, ct);
        await RequireAdministrator(ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await AuthorizeOwner(ownerId, true, ct);
        var row = await Find(ForOwner(ownerId), id, ct);
        RecordActions.SetVisible(row, request.IsVisible!.Value, ActorId);
        await Save(row, "set_visibility", projectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    private async Task<Dictionary<string, object?>> ReadResponse(long ownerId, long id, CancellationToken ct)
    {
        var x = await ForOwner(ownerId).Where(x => x.Id == id && x.DeletedAt == null).Select(x => new
        {
            x.Id, x.DocumentId, x.DocumentTypeId, x.Title, x.VersionNumber, x.IsCurrent, x.IsVisible,
            x.Documents.OriginalFileName, x.Documents.MediaType, x.Documents.SizeBytes, x.Documents.Sha256
        }).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Asociación documental no disponible.");
        return FormatResponse(ownerId, x.Id, x.DocumentId, x.DocumentTypeId, x.Title, x.VersionNumber, x.IsCurrent, x.IsVisible,
            x.OriginalFileName, x.MediaType, x.SizeBytes, x.Sha256);
    }

    private Dictionary<string, object?> FormatResponse(long ownerId, long id, long documentId, long documentTypeId, string title,
        int versionNumber, bool isCurrent, bool isVisible, string originalFileName, string mediaType, long sizeBytes, string sha256) =>
        new()
        {
            [OwnerField] = ownerId, ["id"] = id, ["documentId"] = documentId, ["documentTypeId"] = documentTypeId,
            ["title"] = title, ["versionNumber"] = versionNumber, ["isCurrent"] = isCurrent, ["isVisible"] = isVisible,
            ["originalFileName"] = originalFileName, ["mediaType"] = mediaType, ["sizeBytes"] = sizeBytes, ["sha256"] = sha256
        };
}

public sealed class AssociationsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? DocumentTypeId { get; init; }
}

public sealed class AssociationRequest
{
    [Range(1, long.MaxValue)] public long DocumentId { get; init; }
    [Required, StringLength(300)] public string Title { get; init; } = "";
}
