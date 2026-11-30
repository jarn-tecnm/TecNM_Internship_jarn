using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1")]
public sealed class CurrentStatusController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet("projects/{id:long:min(1)}/current-status")]
    public async Task<IActionResult> Project(long id, CancellationToken ct)
    {
        await RequireProject(id, false, ct);
        var row = await Db.ProjectsStatusHistory.Where(h => h.ProjectId == id && h.IsActive && h.DeletedAt == null)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new { h.Id, h.ProjectId, h.StatusId, h.ChangedBy, h.ChangedAt, h.Reason }).FirstOrDefaultAsync(ct);
        return new JsonResult(row);
    }

    [HttpGet("objectives/{id:long:min(1)}/current-status")]
    public async Task<IActionResult> Objective(long id, CancellationToken ct)
    {
        var projectId = await Db.Objectives.Where(o => o.Id == id && o.DeletedAt == null)
            .Select(o => (long?)o.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Objetivo no disponible.");
        await RequireProject(projectId, false, ct);
        var row = await Db.ObjectivesStatusHistory.Where(h => h.ObjectiveId == id && h.IsActive && h.DeletedAt == null)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new { h.Id, h.ObjectiveId, h.StatusId, h.CompletionPercentage, h.ChangedBy, h.ChangedAt, h.Reason })
            .FirstOrDefaultAsync(ct);
        return new JsonResult(row);
    }

    [HttpGet("milestones/{id:long:min(1)}/current-status")]
    public async Task<IActionResult> Milestone(long id, CancellationToken ct)
    {
        var projectId = await Db.Milestones.Where(m => m.Id == id && m.DeletedAt == null && m.Objective.DeletedAt == null)
            .Select(m => (long?)m.Objective.ProjectId).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Hito no disponible.");
        await RequireProject(projectId, false, ct);
        var row = await Db.MilestonesStatusHistory.Where(h => h.MilestoneId == id && h.IsActive && h.DeletedAt == null)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new { h.Id, h.MilestoneId, h.StatusId, h.CompletionPercentage, h.ChangedBy, h.ChangedAt, h.Reason })
            .FirstOrDefaultAsync(ct);
        return new JsonResult(row);
    }

    [HttpGet("activities/{id:long:min(1)}/current-status")]
    public async Task<IActionResult> Activity(long id, CancellationToken ct)
    {
        var projectId = await Db.Activities.Where(a => a.Id == id && a.DeletedAt == null
                && a.Milestone.DeletedAt == null && a.Milestone.Objective.DeletedAt == null)
            .Select(a => (long?)a.Milestone.Objective.ProjectId).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Actividad no disponible.");
        await RequireProject(projectId, false, ct);
        var row = await Db.ActivitiesStatusHistory.Where(h => h.ActivityId == id && h.IsActive && h.DeletedAt == null)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new { h.Id, h.ActivityId, h.StatusId, h.CompletionPercentage, h.ChangedBy, h.ChangedAt, h.Reason })
            .FirstOrDefaultAsync(ct);
        return new JsonResult(row);
    }
}
