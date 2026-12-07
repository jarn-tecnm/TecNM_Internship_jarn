using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Reviews;

[ApiController]
[Route("api/v1")]
public sealed class ReviewsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsReviews, ReviewResponse>> Projection = r =>
        new(r.Id, r.SubmissionId, r.CommitteeId, r.CommitteeMemberId, r.StatusId, r.OutcomeId, r.Assessment, r.ReviewedAt)
        {
            CommitteeMemberName = r.CommitteesMembers == null || r.CommitteesMembers.User == null ? null :
                r.CommitteesMembers.User.FamilyName + " " + r.CommitteesMembers.User.GivenName
        };

    [HttpGet("submissions/{submissionId:long:min(1)}/reviews")]
    public async Task<IActionResult> List(long submissionId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        var rows = await ReadableReviews(submissionId, ct);
        return await Page(rows.Where(r => query.IncludeDeleted || r.DeletedAt == null), query, Projection, ct);
    }

    [HttpGet("submissions/{submissionId:long:min(1)}/reviews/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long submissionId, long id, CancellationToken ct)
    {
        return await Detail(await ReadableReviews(submissionId, ct), id, Projection, ct);
    }

    [HttpGet("reviews/assigned")]
    public async Task<IActionResult> Assigned([FromQuery] ReviewInboxQuery query, CancellationToken ct)
    {
        if (!(await Access.GetAsync(ct)).Permissions.Contains("reviews.write") || query.IncludeDeleted)
            throw new ApiFault(403, "Se requiere permiso de revisión.");
        var uid = ActorId;
        var rows = Db.ProjectsReviews.Where(r => r.IsActive && r.DeletedAt == null && r.ProjectsSubmissions.DeletedAt == null)
            .Where(r => r.CommitteesMembers.UserId == uid && r.CommitteesMembers.IsActive && r.CommitteesMembers.DeletedAt == null);
        if (query.CallId is long call) rows = rows.Where(r => r.ProjectsSubmissions.ProjectsApplications != null
            && r.ProjectsSubmissions.ProjectsApplications.CallId == call);
        if (query.StatusId is long status) rows = rows.Where(r => r.StatusId == status);
        var page = await Paging.ToPageAsync(rows.OrderByDescending(r => r.ProjectsSubmissions.SubmittedAt).ThenByDescending(r => r.Id),
            query, r => new { r.Id, r.SubmissionId, r.ProjectsSubmissions.ProjectId, r.ProjectsSubmissions.Snapshot,
                r.ProjectsSubmissions.SubmittedAt, r.ProjectsSubmissions.ProcessingStatus, r.ProjectsSubmissions.VersionNumber,
                ReviewStatusId = r.StatusId }, ct);
        return Ok(new { items = page.Items.Select(r => new { r.Id, r.SubmissionId, r.ProjectId,
                referenceCode = FrozenProject.Read(r.Snapshot, "reference_code"), title = FrozenProject.Read(r.Snapshot, "title"),
                r.SubmittedAt, r.ProcessingStatus, r.VersionNumber, r.ReviewStatusId }),
            page.TotalCount, page.PageNumber, page.PageSize, page.TotalPages, page.HasPreviousPage, page.HasNextPage });
    }

    [HttpPost("submissions/{submissionId:long:min(1)}/reviews")]
    public async Task<IActionResult> Assign(long submissionId, ReviewAssignment request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var submission = await Find(Db.ProjectsSubmissions.AsNoTracking(), submissionId, ct);
        if (submission.ProcessingStatus != "in_process") throw new ApiFault(409, "El envío ya está cerrado.");
        var date = DateOnly.FromDateTime(submission.SubmittedAt);
        if (!await Db.CommitteesMembers.AnyAsync(m => m.Id == request.CommitteeMemberId && m.CommitteeId == submission.CommitteeId
            && m.IsActive && m.DeletedAt == null && m.StartsOn <= date && (m.EndsOn == null || m.EndsOn >= date)
            && m.User.IsActive && m.User.DeletedAt == null, ct))
            throw new ApiFault(400, "Selecciona un integrante vigente del comité del envío.");
        var status = await StatusId("pending", ct);
        var row = new ProjectsReviews
        {
            SubmissionId = submissionId, CommitteeId = submission.CommitteeId,
            CommitteeMemberId = request.CommitteeMemberId, StatusId = status, IsActive = true, IsVisible = false
        };
        await Insert(row, submission.ProjectId, ct);
        return CreatedAtAction(nameof(Get), new { submissionId, id = row.Id }, Projection.Compile()(row));
    }

    [HttpPut("reviews/{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, ReviewDraft request, CancellationToken ct)
    {
        var row = await EditableReview(id, ct);
        row.Assessment = RecordActions.Clean(request.Assessment);
        await Save(row, "update", row.ProjectsSubmissions.ProjectId, ct);
        return Ok(Projection.Compile()(row));
    }

    [HttpPatch("reviews/{id:long:min(1)}/status")]
    public async Task<IActionResult> Status(long id, ReviewStatus request, CancellationToken ct)
    {
        var row = await EditableReview(id, ct);
        if (!await Db.CReviewStatuses.AnyAsync(s => s.Id == request.StatusId && s.IsActive && s.DeletedAt == null
            && (s.Code == "pending" || s.Code == "in_progress"), ct))
            throw new ApiFault(400, "El estado seleccionado no corresponde a un dictamen abierto.");
        row.StatusId = request.StatusId;
        await Save(row, "set_status", row.ProjectsSubmissions.ProjectId, ct);
        return NoContent();
    }

    [HttpPost("reviews/{id:long:min(1)}/complete")]
    public async Task<IActionResult> Complete(long id, CompleteReview request, CancellationToken ct)
    {
        var row = await EditableReview(id, ct);
        if (!await Db.CReviewOutcomes.AnyAsync(o => o.Id == request.OutcomeId && o.IsActive && o.DeletedAt == null, ct))
            throw new ApiFault(400, "El resultado del dictamen no está disponible.");
        row.StatusId = await StatusId("completed", ct);
        row.OutcomeId = request.OutcomeId;
        row.Assessment = request.Assessment.Trim();
        row.ReviewedAt = DateTime.UtcNow;
        await Save(row, "complete", row.ProjectsSubmissions.ProjectId, ct);
        return Ok(Projection.Compile()(row));
    }

    private async Task<IQueryable<ProjectsReviews>> ReadableReviews(long submissionId, CancellationToken ct)
    {
        var submission = await Find(Db.ProjectsSubmissions.AsNoTracking(), submissionId, ct);
        var profile = await Access.GetAsync(ct);
        var rows = Db.ProjectsReviews.Where(r => r.SubmissionId == submissionId);
        if (profile.Administrator) return rows;
        var uid = ActorId;
        if (profile.Permissions.Contains("reviews.write") && await rows.AnyAsync(r => r.IsActive && r.DeletedAt == null
            && r.CommitteesMembers.IsActive && r.CommitteesMembers.DeletedAt == null && r.CommitteesMembers.UserId == uid, ct))
            return rows.Where(r => r.CommitteesMembers.IsActive && r.CommitteesMembers.DeletedAt == null && r.CommitteesMembers.UserId == uid);
        if (await Db.ProjectsLeads.AnyAsync(l => l.ProjectResearcher.ProjectId == submission.ProjectId && l.IsActive && l.IsCurrent
            && l.DeletedAt == null && l.ProjectResearcher.IsActive && l.ProjectResearcher.DeletedAt == null
            && l.ProjectResearcher.Researcher.UserId == uid, ct))
        {
            await RequireProject(submission.ProjectId, false, ct);
            return rows.Where(r => r.ReviewedAt != null);
        }
        throw new ApiFault(404, "Dictámenes no disponibles.");
    }

    private async Task<ProjectsReviews> EditableReview(long id, CancellationToken ct)
    {
        if (!(await Access.GetAsync(ct)).Permissions.Contains("reviews.write"))
            throw new ApiFault(403, "Se requiere permiso de revisión.");
        var uid = ActorId;
        var row = await Db.ProjectsReviews.Include(r => r.ProjectsSubmissions).Include(r => r.Status)
            .SingleOrDefaultAsync(r => r.Id == id && r.IsActive && r.DeletedAt == null
                && r.CommitteesMembers.UserId == uid && r.CommitteesMembers.IsActive && r.CommitteesMembers.DeletedAt == null
                && r.ProjectsSubmissions.DeletedAt == null, ct) ?? throw new ApiFault(404, "Dictamen no disponible.");
        if (row.Status.Code == "completed" || row.ProjectsSubmissions.ProcessingStatus != "in_process")
            throw new ApiFault(409, "El dictamen o el envío ya está cerrado.");
        return row;
    }

    private async Task<long> StatusId(string code, CancellationToken ct) => await Db.CReviewStatuses
        .Where(s => s.Code == code && s.IsActive && s.DeletedAt == null).Select(s => (long?)s.Id).SingleOrDefaultAsync(ct)
        ?? throw new ApiFault(503, "El catálogo de revisión no está preparado.");
}

internal static class FrozenProject
{
    internal static string? Read(string snapshot, string field)
    {
        using var document = System.Text.Json.JsonDocument.Parse(snapshot);
        return document.RootElement.TryGetProperty("project", out var project)
            && project.ValueKind == System.Text.Json.JsonValueKind.Object && project.TryGetProperty(field, out var value)
            && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() : null;
    }
}

public sealed record ReviewResponse(long Id, long SubmissionId, long CommitteeId, long CommitteeMemberId,
    long StatusId, long? OutcomeId, string? Assessment, DateTime? ReviewedAt)
{
    public string? CommitteeMemberName { get; init; }
}
public sealed class ReviewInboxQuery : PageQuery
{
    public long? CallId { get; init; }
    public long? StatusId { get; init; }
}
public sealed class ReviewAssignment
{
    [Range(1, long.MaxValue)] public long CommitteeMemberId { get; init; }
}

public sealed class ReviewStatus
{
    [Range(1, long.MaxValue)] public long StatusId { get; init; }
}

public sealed class ReviewDraft
{
    public string? Assessment { get; init; }
}

public sealed class CompleteReview
{
    [Range(1, long.MaxValue)] public long OutcomeId { get; init; }
    [Required] public string Assessment { get; init; } = "";
}
