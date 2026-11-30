using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.ReferenceData;

[ApiController]
[Route("api/v1/reference-data/{catalog}/options")]
public sealed class ReferenceOptionsController(AppDbContext db, ResearchAccessProfile access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(string catalog, [FromQuery] PageQuery query, CancellationToken ct)
    {
        var profile = await access.GetAsync(ct);
        if (profile.Roles.Length == 0 || query.IncludeDeleted || (catalog == "roles" && !profile.Administrator))
            throw new ApiFault(403, "No tienes acceso a estas opciones.");

        var options = catalog switch
        {
            "organizations" => db.COrganizations.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "academic-programs" => db.CAcademicPrograms.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "academic-fields" => db.CAcademicFields.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "research-lines" => db.CResearchLines.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "degree-levels" => db.CDegreeLevels.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "academic-group-levels" => db.CAcademicGroupLevels.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "currencies" => db.CCurrencies.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "researcher-roles" => db.CResearchersRoles.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "project-statuses" => db.CProjectStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "objective-statuses" => db.CObjectiveStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "milestone-statuses" => db.CMilestoneStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "activity-statuses" => db.CActivityStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "budget-categories" => db.CBudgetCategories.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "funding-sources" => db.CFundingSources.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "output-types" => db.CResearchOutputsTypes.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "committee-roles" => db.CCommitteeRoles.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "review-statuses" => db.CReviewStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "review-outcomes" => db.CReviewOutcomes.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "academic-authorization-statuses" => db.CAcademicAuthorizationStatuses.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            "roles" => db.CRoles.Where(x => x.IsActive && x.DeletedAt == null).Select(x => new { x.Id, Label = x.Name, Code = (string?)x.Code }),
            _ => throw new ApiFault(404, "Catálogo no disponible.")
        };
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            options = options.Where(x => EF.Functions.ILike(x.Label, pattern) || (x.Code != null && EF.Functions.ILike(x.Code, pattern)));
        }
        return Ok(await options.OrderBy(x => x.Label).ThenBy(x => x.Id).ToPageAsync(query, x => new ReferenceOption(x.Id, x.Label, x.Code), ct));
    }
}

public sealed record ReferenceOption(long Id, string Label, string? Code);
