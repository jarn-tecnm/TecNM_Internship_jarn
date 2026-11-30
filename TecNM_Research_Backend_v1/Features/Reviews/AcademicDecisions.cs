using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Reviews;

[ApiController]
[Route("api/v1/submissions")]
public sealed class AcademicDecisionsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<AcademicAuthorizationsHistory, DecisionResponse>> Projection = d =>
        new(d.Id, d.SubmissionId, d.StatusId, d.AuthorizedBy, d.DecidedAt, d.Rationale, d.DocumentId)
        {
            DocumentName = d.Document == null ? null : d.Document.OriginalFileName,
            AuthorizedByName = d.AuthorizedByNavigation == null ? null :
                d.AuthorizedByNavigation.GivenName + " " + d.AuthorizedByNavigation.FamilyName
        };

    [HttpGet("{submissionId:long:min(1)}/academic-decisions")]
    public async Task<IActionResult> List(long submissionId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await ScopedSubmission(submissionId, ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var rows = Records<AcademicAuthorizationsHistory>(query).Where(d => d.SubmissionId == submissionId);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id), query, Projection, ct));
    }

    [HttpGet("{submissionId:long:min(1)}/academic-decisions/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long submissionId, long id, CancellationToken ct)
    {
        await ScopedSubmission(submissionId, ct);
        return await Detail(Db.AcademicAuthorizationsHistory.Where(d => d.SubmissionId == submissionId), id, Projection, ct);
    }

    [HttpGet("{submissionId:long:min(1)}/academic-decisions/current")]
    public async Task<IActionResult> Current(long submissionId, CancellationToken ct)
    {
        await ScopedSubmission(submissionId, ct);
        var value = await Db.AcademicAuthorizationsHistory.Where(d => d.SubmissionId == submissionId && d.IsActive && d.DeletedAt == null)
            .OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id).Select(Projection).FirstOrDefaultAsync(ct);
        return new JsonResult(value);
    }

    [HttpGet("for-decision")]
    public async Task<IActionResult> Inbox([FromQuery] DecisionInboxQuery query, CancellationToken ct)
    {
        await RequireAuthority(ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var projects = (await ReadableProjects(ct)).Where(p => p.DeletedAt == null);
        var rows = Db.ProjectsSubmissions.Where(s => s.IsActive && s.DeletedAt == null && projects.Any(p => p.Id == s.ProjectId));
        if (query.CommitteeId is long committeeId) rows = rows.Where(s => s.CommitteeId == committeeId);
        if (query.ProcessingStatus is string status) rows = rows.Where(s => s.ProcessingStatus == status);
        var page = await Paging.ToPageAsync(rows.OrderByDescending(s => s.SubmittedAt).ThenByDescending(s => s.Id), query,
            s => new { s.Id, s.ProjectId, s.SubmittedAt, s.VersionNumber, s.ProcessingStatus, s.Snapshot,
                currentDecisionStatusId = s.AcademicAuthorizationsHistory.Where(d => d.IsActive && d.DeletedAt == null)
                    .OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id).Select(d => (long?)d.StatusId).FirstOrDefault() }, ct);
        return Ok(new { items = page.Items.Select(s => new { s.Id, s.ProjectId, s.SubmittedAt, s.VersionNumber, s.ProcessingStatus,
                title = FrozenProject.Read(s.Snapshot, "title"), referenceCode = FrozenProject.Read(s.Snapshot, "reference_code"),
                s.currentDecisionStatusId }), page.TotalCount, page.PageNumber, page.PageSize, page.TotalPages,
            page.HasPreviousPage, page.HasNextPage });
    }

    [HttpPost("{submissionId:long:min(1)}/academic-decisions")]
    public async Task<IActionResult> Decide(long submissionId, DecisionRequest request, CancellationToken ct)
    {
        await RequireAuthority(ct);
        var submission = await ScopedSubmission(submissionId, ct);
        if (!await Db.CAcademicAuthorizationStatuses.AnyAsync(s => s.Id == request.StatusId && s.IsActive && s.DeletedAt == null, ct))
            throw new ApiFault(400, "El estado de autorización no está disponible.");
        var admin = await IsAdministrator(ct);
        var uid = ActorId;
        if (!await Db.Documents.AnyAsync(d => d.Id == request.DocumentId && d.IsActive && d.DeletedAt == null
            && (admin || d.UploadedBy == uid) && d.DocumentType.Code == "academic_authorization"
            && d.DocumentType.IsActive && d.DocumentType.DeletedAt == null
            && d.ProjectsDocuments.Any(link => link.ProjectId == submission.ProjectId && link.IsActive && link.DeletedAt == null), ct))
            throw new ApiFault(400, "Selecciona un oficio de autorización académica accesible.");
        var row = new AcademicAuthorizationsHistory
        {
            SubmissionId = submissionId, AuthorizedBy = uid, DecidedAt = DateTime.UtcNow, StatusId = request.StatusId,
            DocumentId = request.DocumentId, Rationale = request.Rationale.Trim(), IsActive = true, IsVisible = false
        };
        await Insert(row, submission.ProjectId, ct);
        return CreatedAtAction(nameof(Get), new { submissionId, id = row.Id }, Projection.Compile()(row));
    }

    private async Task RequireAuthority(CancellationToken ct)
    {
        var profile = await Access.GetAsync(ct);
        if (!profile.Roles.Contains("academic_authority") || !profile.Permissions.Contains("academic.authorize"))
            throw new ApiFault(403, "Se requiere el rol y permiso de autoridad académica.");
    }

    private async Task<ProjectsSubmissions> ScopedSubmission(long id, CancellationToken ct)
    {
        var submission = await Find(Db.ProjectsSubmissions.AsNoTracking(), id, ct);
        await RequireProject(submission.ProjectId, false, ct);
        return submission;
    }
}

public sealed record DecisionResponse(long Id, long SubmissionId, long StatusId, long AuthorizedBy, DateTime DecidedAt,
    string Rationale, long DocumentId)
{
    public string? DocumentName { get; init; }
    public string? AuthorizedByName { get; init; }
}
public sealed class DecisionRequest
{
    [Range(1, long.MaxValue)] public long StatusId { get; init; }
    [Required] public string Rationale { get; init; } = "";
    [Range(1, long.MaxValue)] public long DocumentId { get; init; }
}
public sealed class DecisionInboxQuery : PageQuery
{
    public long? CommitteeId { get; init; }
    [RegularExpression("^(in_process|completed|withdrawn)$")] public string? ProcessingStatus { get; init; }
}
