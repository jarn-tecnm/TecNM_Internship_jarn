using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Infrastructure;

namespace TecNM.Research.Features.Operations;

[AllowAnonymous]
[ApiController]
[Route("api/v1/public")]
public sealed class PublicResearchController(AppDbContext db, IConfiguration configuration, ILocalFileStorage storage) : ControllerBase
{
    // D08: el operador habilita la consulta solo tras confirmar la política de publicación.
    // Mientras esté habilitada se exige visibilidad explícita y autorización del último envío.
    private IQueryable<Projects> PublishedProjects()
    {
        var projects = db.Projects.AsNoTracking();
        if (!configuration.GetValue<bool>("ResearchPublication:Enabled")) return projects.Where(p => false);
        var authorized = db.ProjectsSubmissions.Where(s => s.IsActive && s.DeletedAt == null && s.ProcessingStatus != "withdrawn")
            .Where(s => !db.ProjectsSubmissions.Any(newer => newer.ProjectId == s.ProjectId
                && newer.DeletedAt == null && newer.VersionNumber > s.VersionNumber))
            .Where(s => s.AcademicAuthorizationsHistory.Where(d => d.IsActive && d.DeletedAt == null)
                .OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id)
                .Select(d => d.Status.Code).FirstOrDefault() == "authorized");
        return projects.Where(p => p.IsActive && p.IsVisible && p.DeletedAt == null && p.Organization.IsActive
            && p.Organization.IsVisible && p.Organization.DeletedAt == null && authorized.Any(s => s.ProjectId == p.Id));
    }

    [HttpGet("projects")]
    public async Task<IActionResult> Projects([FromQuery] PublicProjectQuery query, CancellationToken ct)
    {
        GuardPublicQuery(query);
        var rows = PublishedProjects();
        if (query.OrganizationId is long organization) rows = rows.Where(p => p.OrganizationId == organization);
        if (query.ResearchLineId is long line) rows = rows.Where(p => p.ProjectsResearchLines.Any(l => l.ResearchLineId == line && l.IsActive && l.IsVisible && l.DeletedAt == null));
        if (query.Year is int year) rows = rows.Where(p => p.StartsOn.Year <= year && p.EndsOn.Year >= year);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(p => EF.Functions.ILike(p.Title, pattern) || EF.Functions.ILike(p.ReferenceCode, pattern));
        }
        return Ok(await Paging.ToPageAsync(rows.OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id), query, ProjectProjection, ct));
    }

    [HttpGet("projects/{id:long:min(1)}")]
    public async Task<IActionResult> Project(long id, CancellationToken ct)
    {
        var project = await PublishedProjects().Where(p => p.Id == id).Select(ProjectProjection).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Proyecto no disponible.");
        var documents = await PublicDocuments(id).OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id)
            .Select(d => new { d.Id, d.Title, d.Documents.MediaType, d.Documents.SizeBytes }).ToArrayAsync(ct);
        return Ok(new { project.Id, project.ReferenceCode, project.Title, project.Abstract, project.OrganizationName,
            project.StartsOn, project.EndsOn, documents });
    }

    [HttpGet("projects/{projectId:long:min(1)}/documents/{id:long:min(1)}/download")]
    public async Task<IActionResult> Download(long projectId, long id, CancellationToken ct)
    {
        var file = await PublicDocuments(projectId).Where(d => d.Id == id)
            .Select(d => new { d.Documents.StorageKey, d.Documents.OriginalFileName, d.Documents.MediaType })
            .SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Documento no disponible.");
        return File(storage.Open(file.StorageKey), file.MediaType, file.OriginalFileName, enableRangeProcessing: true);
    }

    [HttpGet("outputs")]
    public async Task<IActionResult> Outputs([FromQuery] PublicOutputQuery query, CancellationToken ct)
    {
        GuardPublicQuery(query);
        var rows = PublishedOutputs();
        if (query.OutputTypeId is long type) rows = rows.Where(o => o.OutputTypeId == type);
        if (query.ResearcherId is long researcher) rows = rows.Where(o => o.ResearchOutputsResearchers.Any(a =>
            a.ResearcherId == researcher && a.IsVisible && a.IsActive && a.DeletedAt == null
            && a.Researcher.IsVisible && a.Researcher.IsActive && a.Researcher.DeletedAt == null));
        if (query.Year is int year) rows = rows.Where(o => o.ProducedOn != null && o.ProducedOn.Value.Year == year);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(o => EF.Functions.ILike(o.Title, pattern));
        }
        return Ok(await Paging.ToPageAsync(rows.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id), query, OutputProjection, ct));
    }

    [HttpGet("reference-data/researchers/options")]
    public async Task<IActionResult> Researchers([FromQuery] PageQuery query, CancellationToken ct)
    {
        GuardPublicQuery(query);
        var published = PublishedOutputs();
        var rows = db.Researchers.AsNoTracking().Where(r => r.IsActive && r.IsVisible && r.DeletedAt == null &&
            r.User.IsActive && r.User.IsVisible && r.User.DeletedAt == null &&
            r.ResearchOutputsResearchers.Any(a => a.IsActive && a.IsVisible && a.DeletedAt == null &&
                published.Any(o => o.Id == a.ResearchOutputId)));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(r => EF.Functions.ILike(r.User.FamilyName + " " + r.User.GivenName, pattern));
        }
        return Ok(await rows.OrderBy(r => r.DisplayOrder).ThenBy(r => r.User.FamilyName).ThenBy(r => r.User.GivenName).ThenBy(r => r.Id)
            .ToPageAsync(query, r => new { r.Id, Label = r.User.FamilyName + " " + r.User.GivenName }, ct));
    }

    [HttpGet("outputs/{id:long:min(1)}")]
    public async Task<IActionResult> Output(long id, CancellationToken ct) =>
        Ok(await PublishedOutputs().Where(o => o.Id == id).Select(OutputProjection).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Producto no disponible."));

    private IQueryable<ResearchOutputs> PublishedOutputs()
    {
        var projects = PublishedProjects();
        return db.ResearchOutputs.AsNoTracking().Where(o => o.IsActive && o.IsVisible && o.DeletedAt == null
            && o.OutputType.IsActive && o.OutputType.IsVisible && o.OutputType.DeletedAt == null
            && projects.Any(p => p.Id == o.ProjectId));
    }

    private IQueryable<ProjectsDocuments> PublicDocuments(long projectId)
    {
        var projects = PublishedProjects();
        return db.ProjectsDocuments.AsNoTracking().Where(d => d.ProjectId == projectId && d.IsCurrent
            && d.IsActive && d.IsVisible && d.DeletedAt == null && d.Documents.IsActive && d.Documents.IsVisible
            && d.Documents.DeletedAt == null && projects.Any(p => p.Id == d.ProjectId)
            && d.Documents.DocumentType.Code != "academic_authorization");
    }

    private static void GuardPublicQuery(PageQuery query)
    {
        if (query.IncludeDeleted) throw new ApiFault(400, "No se admiten registros eliminados en la consulta pública.");
    }

    private static readonly Expression<Func<Projects, PublicProjectResponse>> ProjectProjection = p =>
        new(p.Id, p.ReferenceCode, p.Title, p.Abstract, p.Organization.Name, p.StartsOn, p.EndsOn);

    private static readonly Expression<Func<ResearchOutputs, PublicOutputResponse>> OutputProjection = o =>
        new(o.Id, o.ProjectId, o.Title, o.Description, o.ProducedOn, o.Doi,
            o.ExternalUrl != null && (o.ExternalUrl.StartsWith("https://") || o.ExternalUrl.StartsWith("http://")) ? o.ExternalUrl : null,
            o.BibliographicCitation);
}

public sealed record PublicProjectResponse(long Id, string ReferenceCode, string Title, string? Abstract,
    string OrganizationName, DateOnly StartsOn, DateOnly EndsOn);
public sealed record PublicOutputResponse(long Id, long ProjectId, string Title, string? Description, DateOnly? ProducedOn,
    string? Doi, string? ExternalUrl, string? BibliographicCitation);
public class PublicYearQuery : PageQuery
{
    [System.ComponentModel.DataAnnotations.Range(1, 9999)] public int? Year { get; init; }
}
public sealed class PublicProjectQuery : PublicYearQuery
{
    public long? OrganizationId { get; init; }
    public long? ResearchLineId { get; init; }
}
public sealed class PublicOutputQuery : PublicYearQuery
{
    public long? OutputTypeId { get; init; }
    public long? ResearcherId { get; init; }
}
