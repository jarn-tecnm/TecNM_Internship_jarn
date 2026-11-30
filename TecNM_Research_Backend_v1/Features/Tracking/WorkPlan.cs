using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Tracking;

[ApiController]
[Route("api/v1")]
public sealed class WorkPlanController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet("projects/{id:long:min(1)}/work-plan")]
    public async Task<IActionResult> Plan(long id, CancellationToken ct)
    {
        await RequireProject(id, false, ct);
        var objectives = await Db.Objectives.Where(o => o.ProjectId == id && o.DeletedAt == null)
            .OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id)
            .Select(o => new { o.Id, o.ObjectiveType, o.Description, currentStatus = o.ObjectivesStatusHistory
                .Where(h => h.IsActive && h.DeletedAt == null).OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
                .Select(h => new WorkStatus(h.StatusId, h.CompletionPercentage, h.ChangedAt)).FirstOrDefault(),
                milestones = o.Milestones.Where(m => m.DeletedAt == null).OrderBy(m => m.DisplayOrder).ThenBy(m => m.Id)
                    .Select(m => new { m.Id, m.Title, m.DueOn, currentStatus = m.MilestonesStatusHistory
                        .Where(h => h.IsActive && h.DeletedAt == null).OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
                        .Select(h => new WorkStatus(h.StatusId, h.CompletionPercentage, h.ChangedAt)).FirstOrDefault(),
                        activities = m.Activities.Where(a => a.DeletedAt == null).OrderBy(a => a.DisplayOrder).ThenBy(a => a.Id)
                            .Select(a => new { a.Id, a.Title, a.StartsOn, a.EndsOn, a.ResponsibleParticipantId,
                                currentStatus = a.ActivitiesStatusHistory.Where(h => h.IsActive && h.DeletedAt == null)
                                    .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
                                    .Select(h => new WorkStatus(h.StatusId, h.CompletionPercentage, h.ChangedAt)).FirstOrDefault()
                            }).ToList()
                    }).ToList()
            }).ToArrayAsync(ct);
        return Ok(new { projectId = id, objectives });
    }
}

public sealed record WorkStatus(long StatusId, decimal CompletionPercentage, DateTime ChangedAt);
