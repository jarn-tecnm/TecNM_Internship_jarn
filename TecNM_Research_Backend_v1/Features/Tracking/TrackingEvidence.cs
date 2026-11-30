using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Features.Documents;

namespace TecNM.Research.Features.Tracking;

public abstract class ResearchTrackingController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    protected async Task AddEvidence<T>(IEnumerable<TrackingEvidenceRequest> requests, long projectId, long historyId,
        Func<long, Entities.Documents, string, T> create, CancellationToken ct) where T : class, IVersionedDocument
    {
        var admin = await IsAdministrator(ct);
        var keys = new HashSet<(string, long)>();
        foreach (var request in requests)
        {
            var doc = await Db.Documents.SingleOrDefaultAsync(d => d.Id == request.DocumentId
                    && d.IsActive && d.DeletedAt == null && (admin || d.UploadedBy == ActorId), ct)
                ?? throw new ApiFault(404, "Documento de evidencia no disponible.");
            var title = request.Title.Trim();
            if (!keys.Add((title.ToUpperInvariant(), doc.DocumentTypeId)))
                throw new ApiFault(400, "La evidencia contiene títulos y tipos repetidos.");
            await Insert(create(historyId, doc, title), projectId, ct);
        }
    }
}

public sealed class TrackingEvidenceRequest
{
    [Range(1, long.MaxValue)] public long DocumentId { get; init; }
    [Required, StringLength(300)] public string Title { get; init; } = "";
}
