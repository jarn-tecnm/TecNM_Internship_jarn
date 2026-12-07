using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.ReferenceData;

[ApiController]
[Route("api/v1/reference-data/{catalog}")]
public sealed class ReferenceOptionsController(AppDbContext db, ResearchAccessProfile access) : ControllerBase
{
    [HttpGet("options")]
    public async Task<IActionResult> Get(string catalog, [FromQuery] ReferenceOptionsQuery query, CancellationToken ct)
    {
        var profile = await access.GetAsync(ct);
        if (profile.Roles.Length == 0 || query.IncludeDeleted || (catalog == "roles" && !profile.Administrator) ||
            (catalog == "committees" && !profile.Administrator && !profile.Permissions.Contains("projects.submit") &&
                !profile.Permissions.Contains("academic.authorize")))
            throw new ApiFault(403, "No tienes acceso a estas opciones.");

        return await Options(Catalog(catalog, true, false, query.AcademicFieldId), query, ct);
    }

    [HttpGet("labels")]
    public async Task<IActionResult> Labels(string catalog, [FromQuery(Name = "ids")] long[] ids, CancellationToken ct)
    {
        var profile = await access.GetAsync(ct);
        if (profile.Roles.Length == 0 || (catalog == "roles" && !profile.Administrator))
            throw new ApiFault(403, "No tienes acceso a estas referencias.");
        if (ids.Length is < 1 or > 100 || ids.Any(id => id < 1))
            throw new ApiFault(400, "Selecciona entre una y cien referencias.");
        return Ok(await Catalog(catalog, false, false).Where(x => ids.Contains(x.Id)).ToArrayAsync(ct));
    }

    [AllowAnonymous]
    [HttpGet("/api/v1/public/reference-data/{catalog}/options")]
    public Task<IActionResult> PublicOptions(string catalog, [FromQuery] PageQuery query, CancellationToken ct)
    {
        if (catalog is not ("organizations" or "call-types" or "research-lines" or "output-types") || query.IncludeDeleted)
            throw new ApiFault(404, "Catálogo público no disponible.");
        return Options(Catalog(catalog, true, true), query, ct);
    }

    private async Task<IActionResult> Options(IQueryable<ReferenceOption> options, PageQuery query, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            options = options.Where(x => EF.Functions.ILike(x.Label, pattern) || (x.Code != null && EF.Functions.ILike(x.Code, pattern)));
        }
        return Ok(await options.OrderBy(x => x.Label).ThenBy(x => x.Id).ToPageAsync(query, ct));
    }

    private IQueryable<ReferenceOption> Catalog(string catalog, bool activeOnly, bool publicOnly, long? academicFieldId = null) => catalog switch
        {
        "organization-types" => db.COrganizationTypes.Where(x => !activeOnly || x.IsActive && x.DeletedAt == null)
            .Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "organizations" => db.COrganizations.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "academic-programs" => db.CAcademicPrograms.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "academic-fields" => db.CAcademicFields.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "research-lines" => db.CResearchLines.Where(x => (academicFieldId == null || x.AcademicFieldId == academicFieldId) && (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "degree-levels" => db.CDegreeLevels.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "academic-group-levels" => db.CAcademicGroupLevels.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "currencies" => db.CCurrencies.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "researcher-roles" => db.CResearchersRoles.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "project-statuses" => db.CProjectStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "objective-statuses" => db.CObjectiveStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "milestone-statuses" => db.CMilestoneStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "activity-statuses" => db.CActivityStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "budget-categories" => db.CBudgetCategories.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "funding-sources" => db.CFundingSources.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "output-types" => db.CResearchOutputsTypes.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "committee-roles" => db.CCommitteeRoles.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "review-statuses" => db.CReviewStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = EF.Property<string?>(x, "DisplayCode") ?? x.Code, SystemCode = x.Code }),
        "review-outcomes" => db.CReviewOutcomes.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "academic-authorization-statuses" => db.CAcademicAuthorizationStatuses.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = EF.Property<string?>(x, "DisplayCode") ?? x.Code, SystemCode = x.Code }),
        "roles" => db.CRoles.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible)).Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = EF.Property<string?>(x, "DisplayCode") ?? x.Code, SystemCode = x.Code }),
        "committees" when activeOnly && !publicOnly => db.Committees.Where(x => x.IsActive && x.DeletedAt == null)
            .Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = null }),
        "call-types" => db.CCallTypes.Where(x => (!activeOnly || x.IsActive && x.DeletedAt == null) && (!publicOnly || x.IsVisible))
            .Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        "document-types" => db.CDocumentTypes.Where(x => !activeOnly || x.IsActive && x.DeletedAt == null)
            .Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = EF.Property<string?>(x, "DisplayCode") ?? x.Code, SystemCode = x.Code }),
        "document-templates" => db.CDocumentTemplates.Where(x => !activeOnly || x.IsCurrent && x.IsActive && x.DeletedAt == null)
            .Select(x => new ReferenceOption { Id = x.Id, DisplayOrder = x.DisplayOrder, Label = x.Name, Code = x.Code }),
        _ => throw new ApiFault(404, "Catálogo no disponible.")
    };
}

public sealed class ReferenceOption
{
    public long Id { get; init; }
    public int DisplayOrder { get; init; }
    public string? SystemCode { get; init; }
    public required string Label { get; init; }
    public string? Code { get; init; }
}

public sealed class ReferenceOptionsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? AcademicFieldId { get; init; }
}
