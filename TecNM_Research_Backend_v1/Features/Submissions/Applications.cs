using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Features.Calls;

namespace TecNM.Research.Features.Submissions;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/applications")]
public sealed class ApplicationsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsApplications, ApplicationResponse>> Projection = a =>
        new(a.Id, a.ProjectId, a.CallId, a.ApplicationNumber, a.AppliedAt, a.RequestedAmount, a.IsActive, a.DisplayOrder, a.Notes) { CallName = a.Call == null ? null : a.Call.Name };

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        return await Page(Records<ProjectsApplications>(query).Where(a => a.ProjectId == projectId), query,
            a => new { a.Id, a.ProjectId, a.CallId, a.ApplicationNumber, a.AppliedAt, a.RequestedAmount, a.IsActive, CallName = a.Call.Name }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireFinancialAccess(projectId, false, ct);
        return await Detail(Db.ProjectsApplications.Where(a => a.ProjectId == projectId), id, Projection, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ApplicationRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct, submission: true);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await CallConcurrency.LockAsync(Db, request.CallId, ct);
        await RequireProject(projectId, true, ct, submission: true);
        var time = DateTime.UtcNow;
        if (!await Db.CCalls.AnyAsync(c => c.Id == request.CallId && c.IsActive && c.IsVisible && c.DeletedAt == null
            && c.OpensAt <= time && time < c.ClosesAt, ct))
            throw new ApiFault(409, "La convocatoria no recibe postulaciones.");
        var application = new ProjectsApplications
        {
            ProjectId = projectId, CallId = request.CallId, AppliedAt = time, IsActive = true, IsVisible = false
        };
        request.Apply(application);
        RecordActions.Created(application, ActorId);
        Db.ProjectsApplications.Add(application);
        await Db.SaveChangesAsync(ct);
        Audit<ProjectsApplications>("create", application.Id, projectId);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = application.Id }, Projection.Compile()(application));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ApplicationRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct, submission: true);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct, submission: true);
        var application = await Find(Db.ProjectsApplications.Where(a => a.ProjectId == projectId), id, ct);
        if (application.CallId != request.CallId || await Db.ProjectsSubmissions.AnyAsync(s => s.ApplicationId == id && s.DeletedAt == null, ct))
            throw new ApiFault(409, "La postulación no puede cambiar de convocatoria ni modificarse después del envío.");
        request.Apply(application);
        await Save(application, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(Projection.Compile()(application));
    }
}

public sealed record ApplicationResponse(long Id, long ProjectId, long CallId, string? ApplicationNumber, DateTime? AppliedAt,
    decimal RequestedAmount, bool IsActive, int DisplayOrder, string? Notes)
{
    public string? CallName { get; init; }
}

public sealed class ApplicationRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long CallId { get; init; }
    [StringLength(120)] public string? ApplicationNumber { get; init; }
    [Range(typeof(decimal), "0", "9999999999999.99")] public decimal RequestedAmount { get; init; }

    public void Apply(ProjectsApplications row)
    {
        row.ApplicationNumber = RecordActions.Clean(ApplicationNumber);
        row.RequestedAmount = RequestedAmount;
        ApplyPresentation(row);
    }
}
