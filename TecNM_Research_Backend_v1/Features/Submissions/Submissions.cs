using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Features.Calls;
using TecNM.Research.Infrastructure;

namespace TecNM.Research.Features.Submissions;

[ApiController]
[Route("api/v1")]
public sealed class SubmissionsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access,
    ILocalFileStorage storage) : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsSubmissions, SubmissionResponse>> Projection = s =>
        new(s.Id, s.ProjectId, s.CommitteeId, s.ApplicationId, s.VersionNumber, s.SubmittedBy, s.SubmittedAt, s.ProcessingStatus)
        {
            CommitteeName = s.Committee == null ? null : s.Committee.Name,
            ApplicationNumber = s.ProjectsApplications == null ? null : s.ProjectsApplications.ApplicationNumber
        };

    private static readonly HashSet<string> SnapshotFields = new(StringComparer.Ordinal)
    {
        "project", "participants", "lead_history", "students", "objectives", "milestones", "activities", "tasks",
        "research_lines", "academic_groups", "association", "group", "memberships", "level_history",
        "document_requirements", "general_requirements", "documents", "file",
        "id", "title", "name", "code", "reference_code", "abstract", "problem_statement", "justification",
        "theoretical_framework", "methodology", "expected_results", "bibliographic_references", "description",
        "organization_id", "project_id", "researcher_id", "researcher_role_id", "student_id", "objective_id",
        "milestone_id", "objective_type", "responsible_participant_id", "starts_on", "ends_on", "due_on",
        "starts_at", "ends_at", "research_line_id", "document_type_id", "workflow_stage", "is_required",
        "document_id", "original_file_name", "media_type", "size_bytes", "sha256", "version_number"
    };

    [HttpGet("projects/{projectId:long:min(1)}/submissions")]
    public async Task<IActionResult> List(long projectId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var rows = Records<ProjectsSubmissions>(query).Where(s => s.ProjectId == projectId);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(s => s.VersionNumber), query, Projection, ct));
    }

    [HttpGet("projects/{projectId:long:min(1)}/submissions/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireSubmission(id, ct, projectId);
        return await Detail(Db.ProjectsSubmissions.Where(s => s.ProjectId == projectId), id, Projection, ct);
    }

    [HttpPost("projects/{projectId:long:min(1)}/submissions")]
    public async Task<IActionResult> Create(long projectId, SubmissionRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct, submission: true);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct, submission: true);
        var project = await Find(Db.Projects.AsNoTracking(), projectId, ct);
        if (!project.IsManagedInPlatform || !project.IsActive) throw new ApiFault(409, "El proyecto no admite envíos.");
        if (await Db.ProjectsSubmissions.AnyAsync(s => s.ProjectId == projectId && s.ProcessingStatus == "in_process" && s.DeletedAt == null, ct))
            throw new ApiFault(409, "El proyecto ya tiene un envío en proceso.");

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        if (!await Db.Committees.AnyAsync(c => c.Id == request.CommitteeId && c.IsActive && c.DeletedAt == null
            && c.StartsOn <= today && (c.EndsOn == null || c.EndsOn >= today), ct))
            throw new ApiFault(400, "El comité no está vigente.");
        if (request.ApplicationId is long applicationId)
        {
            var application = await Db.ProjectsApplications.SingleOrDefaultAsync(a =>
                a.Id == applicationId && a.ProjectId == projectId && a.IsActive && a.DeletedAt == null, ct)
                ?? throw new ApiFault(400, "La postulación no pertenece al proyecto o no está vigente.");
            await CallConcurrency.LockAsync(Db, application.CallId, ct);
            var missing = await Db.CallsDocumentRequirements.Where(r => r.CallId == application.CallId && r.IsRequired
                && r.IsActive && r.DeletedAt == null)
                .Where(r => (r.WorkflowStage == "application" && !Db.ProjectsApplicationsDocuments.Any(d => d.ApplicationId == applicationId
                    && d.DocumentTypeId == r.DocumentTypeId && d.IsActive && d.IsCurrent && d.DeletedAt == null))
                    || (r.WorkflowStage == "submission" && !Db.ProjectsDocuments.Any(d => d.ProjectId == projectId
                    && d.DocumentTypeId == r.DocumentTypeId && d.IsActive && d.IsCurrent && d.DeletedAt == null)))
                .Select(r => r.Title).ToArrayAsync(ct);
            if (missing.Length != 0) throw new ApiFault(409, "Faltan documentos obligatorios: " + string.Join(", ", missing));
        }

        var version = await Db.ProjectsSubmissions.Where(s => s.ProjectId == projectId).MaxAsync(s => (int?)s.VersionNumber, ct) ?? 0;
        var row = new ProjectsSubmissions
        {
            ProjectId = projectId, CommitteeId = request.CommitteeId, ApplicationId = request.ApplicationId, VersionNumber = version + 1,
            SubmittedBy = ActorId, SubmittedAt = now, ProcessingStatus = "in_process", Snapshot = "{}", IsActive = true, IsVisible = false
        };
        RecordActions.Created(row, ActorId);
        Db.ProjectsSubmissions.Add(row);
        // El trigger del manifiesto compara xmin con la transacción exterior. Un savepoint
        // de EF crea un subxid distinto. Si el INSERT falla, se revierte la transacción completa.
        Db.Database.AutoSavepointsEnabled = false;
        await Db.SaveChangesAsync(ct);
        Audit<ProjectsSubmissions>("submit", row.Id, projectId);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, Projection.Compile()(row));
    }

    [HttpPatch("submissions/{id:long:min(1)}/processing-status")]
    public async Task<IActionResult> ProcessingStatus(long id, ProcessingStatusRequest request, CancellationToken ct)
    {
        var row = await Find(Db.ProjectsSubmissions, id, ct);
        if (request.ProcessingStatus == "completed") await RequireAdministrator(ct);
        await RequireProject(row.ProjectId, true, ct, submission: request.ProcessingStatus == "withdrawn");
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(row.ProjectId, ct);
        await Db.Entry(row).ReloadAsync(ct);
        if (row.ProcessingStatus != "in_process") throw new ApiFault(409, "El envío ya está cerrado.");
        row.ProcessingStatus = request.ProcessingStatus;
        await Save(row, "set_processing_status", row.ProjectId, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpGet("submissions/{id:long:min(1)}/snapshot")]
    public async Task<IActionResult> Snapshot(long id, CancellationToken ct)
    {
        await RequireSubmission(id, ct);
        var json = await Db.ProjectsSubmissions.Where(s => s.Id == id).Select(s => s.Snapshot).SingleAsync(ct);
        using var snapshot = JsonDocument.Parse(json);
        return Ok(FilterSnapshot(snapshot.RootElement));
    }

    [HttpGet("submissions/{submissionId:long:min(1)}/documents")]
    public async Task<IActionResult> Documents(long submissionId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireSubmission(submissionId, ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var rows = Db.SubmissionsDocuments.Where(d => d.SubmissionId == submissionId && (query.IncludeDeleted || d.DeletedAt == null));
        return Ok(await Paging.ToPageAsync(rows.OrderBy(d => d.DisplayOrder).ThenBy(d => d.Id), query, Manifest, ct));
    }

    [HttpGet("submissions/{submissionId:long:min(1)}/documents/{id:long:min(1)}")]
    public async Task<IActionResult> Document(long submissionId, long id, CancellationToken ct)
    {
        await RequireSubmission(submissionId, ct);
        return Ok(await Db.SubmissionsDocuments.Where(d => d.SubmissionId == submissionId && d.Id == id && d.DeletedAt == null)
            .Select(Manifest).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Documento no disponible."));
    }

    [HttpGet("submissions/{submissionId:long:min(1)}/documents/{id:long:min(1)}/download")]
    public async Task<IActionResult> Download(long submissionId, long id, CancellationToken ct)
    {
        await RequireSubmission(submissionId, ct);
        var file = await Db.SubmissionsDocuments.Where(d => d.SubmissionId == submissionId && d.Id == id
                && d.DeletedAt == null && d.ProjectDocument.Documents.DeletedAt == null)
            .Select(d => new { d.ProjectDocument.Documents.OriginalFileName, d.ProjectDocument.Documents.StorageKey,
                d.ProjectDocument.Documents.MediaType }).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Documento no disponible.");
        return File(storage.Open(file.StorageKey), file.MediaType, file.OriginalFileName, enableRangeProcessing: true);
    }

    private async Task RequireSubmission(long id, CancellationToken ct, long? underProject = null)
    {
        var row = await Db.ProjectsSubmissions.AsNoTracking().Where(s => s.Id == id && s.DeletedAt == null
                && (underProject == null || s.ProjectId == underProject))
            .Select(s => new { s.ProjectId }).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Envío no disponible.");
        var profile = await Access.GetAsync(ct);
        if (profile.Permissions.Contains("reviews.write") && await Db.ProjectsReviews.AnyAsync(r => r.SubmissionId == id
            && r.IsActive && r.DeletedAt == null && r.CommitteesMembers.UserId == ActorId
            && r.CommitteesMembers.IsActive && r.CommitteesMembers.DeletedAt == null, ct)) return;
        await RequireProject(row.ProjectId, false, ct);
    }

    private static readonly Expression<Func<SubmissionsDocuments, ManifestDocument>> Manifest = d => new(
        d.Id, d.SubmissionId, d.ProjectDocumentId, d.ProjectDocument.DocumentTypeId, d.ProjectDocument.Title,
        d.ProjectDocument.VersionNumber, d.ProjectDocument.Documents.OriginalFileName, d.ProjectDocument.Documents.MediaType,
        d.ProjectDocument.Documents.SizeBytes, d.ProjectDocument.Documents.Sha256);

    private static object? FilterSnapshot(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Object => value.EnumerateObject().Where(p => SnapshotFields.Contains(p.Name))
            .ToDictionary(p => p.Name, p => FilterSnapshot(p.Value)),
        JsonValueKind.Array => value.EnumerateArray().Select(FilterSnapshot).ToArray(),
        JsonValueKind.Null => null,
        _ => value.Clone()
    };
}

public sealed record SubmissionResponse(long Id, long ProjectId, long CommitteeId, long? ApplicationId, int VersionNumber,
    long SubmittedBy, DateTime SubmittedAt, string ProcessingStatus)
{
    public string? CommitteeName { get; init; }
    public string? ApplicationNumber { get; init; }
}

public sealed record ManifestDocument(long Id, long SubmissionId, long ProjectDocumentId, long DocumentTypeId, string Title,
    int VersionNumber, string OriginalFileName, string MediaType, long SizeBytes, string Sha256);

public sealed class SubmissionRequest
{
    [Range(1, long.MaxValue)] public long CommitteeId { get; init; }
    [Range(1, long.MaxValue)] public long? ApplicationId { get; init; }
}

public sealed class ProcessingStatusRequest
{
    [Required, RegularExpression("^(completed|withdrawn)$")] public string ProcessingStatus { get; init; } = "";
}
