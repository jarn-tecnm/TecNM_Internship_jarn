using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ProjectManagement;

[ApiController]
[Route("api/v1/projects")]
public sealed class ProjectsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ProjectsQuery query, CancellationToken ct)
    {
        var rows = Filter(await ReadableProjects(ct), query);
        return await Page(rows, query, p => new { p.Id, p.ReferenceCode, p.Title, p.OrganizationId, p.IsManagedInPlatform,
            p.StartsOn, p.EndsOn, p.IsActive, p.IsVisible }, ct);
    }

    internal static IQueryable<Projects> Filter(IQueryable<Projects> scopedProjects, ProjectsQuery query)
    {
        var rows = scopedProjects.Where(p => query.IncludeDeleted || p.DeletedAt == null);
        if (query.OrganizationId is long organization) rows = rows.Where(p => p.OrganizationId == organization);
        if (query.ResearcherId is long researcher) rows = rows.Where(p => p.ProjectsResearchers.Any(r => r.ResearcherId == researcher && r.DeletedAt == null));
        if (query.StudentId is long student) rows = rows.Where(p => p.ProjectsStudents.Any(s => s.StudentId == student && s.DeletedAt == null));
        if (query.AcademicGroupId is long group) rows = rows.Where(p => p.ProjectsAcademicGroups.Any(g => g.AcademicGroupId == group && g.DeletedAt == null));
        if (query.ResearchLineId is long line) rows = rows.Where(p => p.ProjectsResearchLines.Any(l => l.ResearchLineId == line && l.DeletedAt == null));
        if (query.IsManagedInPlatform is bool managed) rows = rows.Where(p => p.IsManagedInPlatform == managed);
        if (query.StatusId is long status) rows = rows.Where(p => p.ProjectsStatusHistory.Where(h => h.DeletedAt == null && h.IsActive)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id).Select(h => (long?)h.StatusId).FirstOrDefault() == status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(p => EF.Functions.ILike(p.ReferenceCode, pattern) || EF.Functions.ILike(p.Title, pattern));
        }
        return rows;
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireProject(id, false, ct);
        var p = await Find(Db.Projects.AsNoTracking(), id, ct);
        var lead = await Leads(id).Where(l => l.IsCurrent && l.IsActive && l.DeletedAt == null)
            .Select(l => new { l.ProjectResearcherId, l.ProjectResearcher.ResearcherId, l.StartsAt,
                    ProjectResearcherName = l.ProjectResearcher.Researcher.User.GivenName + " " + l.ProjectResearcher.Researcher.User.FamilyName }).SingleOrDefaultAsync(ct);
        var status = await Db.ProjectsStatusHistory.Where(h => h.ProjectId == id && h.DeletedAt == null && h.IsActive)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new { h.StatusId, h.Status.Name, h.ChangedAt }).FirstOrDefaultAsync(ct);
        return Ok(new { p.Id, p.ReferenceCode, p.Title, p.OrganizationId, p.IsManagedInPlatform, p.CurrencyId,
            p.Abstract, p.ProblemStatement, p.Justification, p.TheoreticalFramework, p.Methodology, p.ExpectedResults,
            p.BibliographicReferences, p.StartsOn, p.EndsOn, p.ObjectivesProgressPercentage, p.MilestonesProgressPercentage,
            p.ActivitiesProgressPercentage, p.IsActive, p.IsVisible, p.DisplayOrder, p.Notes, p.CreatedAt, p.CreatedBy,
            p.UpdatedAt, p.UpdatedBy, lead, status });
    }

    [HttpGet("{id:long:min(1)}/summary")]
    public async Task<IActionResult> Summary(long id, CancellationToken ct)
    {
        await RequireProject(id, false, ct);
        var value = await Db.Projects.Where(p => p.Id == id && p.DeletedAt == null).Select(p => new
        {
            projectId = p.Id,
            currentStatus = p.ProjectsStatusHistory.Where(h => h.IsActive && h.DeletedAt == null)
                .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
                .Select(h => new { h.StatusId, h.Status.Name, h.ChangedAt }).FirstOrDefault(),
            lead = Db.ProjectsLeads.Where(l => l.ProjectResearcher.ProjectId == p.Id && l.IsCurrent && l.IsActive && l.DeletedAt == null)
                .Select(l => new { l.ProjectResearcherId, l.ProjectResearcher.ResearcherId, l.StartsAt,
                    ProjectResearcherName = l.ProjectResearcher.Researcher.User.GivenName + " " + l.ProjectResearcher.Researcher.User.FamilyName }).FirstOrDefault(),
            researchers = p.ProjectsResearchers.Count(r => r.DeletedAt == null),
            students = p.ProjectsStudents.Count(r => r.DeletedAt == null),
            objectives = Db.Objectives.Count(o => o.ProjectId == p.Id && o.DeletedAt == null),
            outputs = p.ResearchOutputs.Count(o => o.DeletedAt == null)
        }).SingleOrDefaultAsync(ct) ?? throw new ApiFault(404, "Proyecto no disponible.");
        var decision = await Db.ProjectsSubmissions.Where(s => s.ProjectId == id && s.DeletedAt == null)
            .OrderByDescending(s => s.VersionNumber)
            .Select(s => s.AcademicAuthorizationsHistory.Where(d => d.IsActive && d.DeletedAt == null)
                .OrderByDescending(d => d.DecidedAt).ThenByDescending(d => d.Id)
                .Select(d => new { d.SubmissionId, d.StatusId, d.DecidedAt }).FirstOrDefault())
            .FirstOrDefaultAsync(ct);
        return Ok(new { value.projectId, value.currentStatus, value.lead, value.researchers, value.students,
            value.objectives, value.outputs, currentDecision = decision });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateProjectRequest request, CancellationToken ct)
    {
        var profile = await Access.GetAsync(ct);
        if (!profile.Administrator && !profile.Permissions.Contains("projects.edit"))
            throw new ApiFault(403, "Se requiere permiso para crear proyectos.");

        var initial = request.InitialLead!;
        CheckDates(initial.StartsOn, null);
        await ValidateReferences(request, ct);
        if (!await Db.Researchers.AnyAsync(r => r.Id == initial.ResearcherId && r.IsActive && r.DeletedAt == null
            && (profile.Administrator || r.UserId == ActorId), ct)
            || !await Db.CResearchersRoles.AnyAsync(r => r.Id == initial.ResearcherRoleId && r.IsActive && r.DeletedAt == null, ct))
            throw new ApiFault(400, "Selecciona un investigador autorizado y un rol vigente.");

        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        var project = new Projects { IsActive = true };
        request.Apply(project);
        RecordActions.Created(project, ActorId);
        Db.Projects.Add(project);
        await Db.SaveChangesAsync(ct);
        var participant = new ProjectsResearchers { ProjectId = project.Id, ResearcherId = initial.ResearcherId,
            ResearcherRoleId = initial.ResearcherRoleId, StartsOn = initial.StartsOn, IsActive = true };
        RecordActions.Created(participant, ActorId);
        Db.ProjectsResearchers.Add(participant);
        await Db.SaveChangesAsync(ct);
        var lead = NewLead(participant.Id, initial.StartsAt?.UtcDateTime ?? DateTime.UtcNow, initial.ChangeReason);
        Db.ProjectsLeads.Add(lead);
        await Db.SaveChangesAsync(ct);
        Audit<Projects>("create", project.Id, project.Id);
        Audit<ProjectsResearchers>("create", participant.Id, project.Id);
        Audit<ProjectsLeads>("create", lead.Id, project.Id);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = project.Id }, new { project.Id, project.ReferenceCode, project.Title,
            lead = new { lead.Id, lead.ProjectResearcherId, lead.StartsAt } });
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, ProjectRequest request, CancellationToken ct)
    {
        await RequireProject(id, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(id, ct);
        var row = await Find(Db.Projects, id, ct);
        await ValidateReferences(request, ct);
        if ((row.IsManagedInPlatform != request.IsManagedInPlatform || row.CurrencyId != request.CurrencyId) &&
            (await Db.ProjectsSubmissions.AnyAsync(s => s.ProjectId == id, ct)
             || await Db.ProjectsBudgetItems.AnyAsync(b => b.ProjectId == id && b.DeletedAt == null, ct)
             || await Db.ProjectsFunding.AnyAsync(f => f.ProjectId == id && f.DeletedAt == null, ct)))
            throw new ApiFault(409, "Los registros asociados impiden cambiar la modalidad o moneda.");
        request.Apply(row);
        await Save(row, "update", id, ct);
        await transaction.CommitAsync(ct);
        return await Get(id, ct);
    }

    [HttpPatch("{id:long:min(1)}/active")]
    public async Task<IActionResult> Active(long id, ActiveRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Projects, id, ct);
        RecordActions.SetActive(row, request.IsActive!.Value, ActorId);
        await Save(row, "set_active", id, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/visibility")]
    public async Task<IActionResult> Visibility(long id, VisibilityRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Projects, id, ct);
        RecordActions.SetVisible(row, request.IsVisible!.Value, ActorId);
        await Save(row, "set_visibility", id, ct);
        return NoContent();
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(id, ct);
        var row = await Find(Db.Projects, id, ct);
        if (await Db.ProjectsSubmissions.AnyAsync(s => s.ProjectId == id, ct)
            || await Db.ProjectsApplications.AnyAsync(a => a.ProjectId == id && a.DeletedAt == null, ct)
            || await Db.ProjectsDocuments.AnyAsync(d => d.ProjectId == id && d.DeletedAt == null, ct)
            || await Db.ProjectsStatusHistory.AnyAsync(h => h.ProjectId == id, ct))
            throw new ApiFault(409, "El proyecto tiene expedientes o historial que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", id, ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Projects, id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El proyecto no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", id, ct);
        return NoContent();
    }

    [HttpGet("{projectId:long:min(1)}/lead-history")]
    public async Task<IActionResult> LeadHistory(long projectId, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        if (query.IncludeDeleted) await RequireAdministrator(ct);
        var rows = Leads(projectId).AsNoTracking().Where(l => query.IncludeDeleted || l.DeletedAt == null);
        return Ok(await Paging.ToPageAsync(rows.OrderByDescending(l => l.StartsAt).ThenByDescending(l => l.Id),
            query, l => new LeadResponse(l.Id, l.ProjectResearcherId, l.StartsAt, l.EndsAt, l.IsCurrent, l.ChangeReason) {
                ProjectResearcherName = l.ProjectResearcher.Researcher.User.GivenName + " " + l.ProjectResearcher.Researcher.User.FamilyName }, ct));
    }

    [HttpGet("{projectId:long:min(1)}/lead-history/{id:long:min(1)}")]
    public async Task<IActionResult> Lead(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Leads(projectId), id,
            l => new LeadResponse(l.Id, l.ProjectResearcherId, l.StartsAt, l.EndsAt, l.IsCurrent, l.ChangeReason) {
                ProjectResearcherName = l.ProjectResearcher.Researcher.User.GivenName + " " + l.ProjectResearcher.Researcher.User.FamilyName }, ct);
    }

    [HttpPost("{projectId:long:min(1)}/lead-changes")]
    public async Task<IActionResult> ChangeLead(long projectId, ChangeLeadRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        if (!await Db.ProjectsResearchers.AnyAsync(r => r.Id == request.ProjectResearcherId && r.ProjectId == projectId &&
            r.IsActive && r.DeletedAt == null && r.StartsOn <= today && r.EndsOn == null &&
            r.Researcher.IsActive && r.Researcher.DeletedAt == null, ct))
            throw new ApiFault(400, "El responsable debe ser un participante vigente del proyecto.");
        var previous = await Leads(projectId).Where(l => l.IsCurrent && l.IsActive && l.DeletedAt == null).SingleOrDefaultAsync(ct);
        if (previous is not null)
        {
            if (previous.ProjectResearcherId == request.ProjectResearcherId || now <= previous.StartsAt)
                throw new ApiFault(409, "El cambio de responsable no es válido para el periodo vigente.");
            previous.IsCurrent = false;
            previous.EndsAt = now;
            await Save(previous, "close", projectId, ct);
        }
        var lead = NewLead(request.ProjectResearcherId, now, request.ChangeReason);
        Db.ProjectsLeads.Add(lead);
        await Db.SaveChangesAsync(ct);
        Audit<ProjectsLeads>("create", lead.Id, projectId);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Lead), new { projectId, id = lead.Id },
            new LeadResponse(lead.Id, lead.ProjectResearcherId, lead.StartsAt, lead.EndsAt, lead.IsCurrent, lead.ChangeReason));
    }

    private IQueryable<ProjectsLeads> Leads(long projectId) => Db.ProjectsLeads.Where(l => l.ProjectResearcher.ProjectId == projectId);

    private ProjectsLeads NewLead(long participantId, DateTime startsAt, string reason)
    {
        var lead = new ProjectsLeads { ProjectResearcherId = participantId, StartsAt = startsAt,
            ChangeReason = reason.Trim(), IsCurrent = true, IsActive = true };
        RecordActions.Created(lead, ActorId);
        return lead;
    }

    private async Task ValidateReferences(ProjectRequest request, CancellationToken ct)
    {
        CheckDates(request.StartsOn, request.EndsOn);
        if (request.EndsOn == default) throw new ApiFault(400, "Indica la fecha de término.");
        if (!await Db.COrganizations.AnyAsync(o => o.Id == request.OrganizationId && o.IsActive && o.DeletedAt == null, ct)
            || !await Db.CCurrencies.AnyAsync(c => c.Id == request.CurrencyId && c.IsActive && c.DeletedAt == null, ct))
            throw new ApiFault(400, "Selecciona una organización y moneda vigentes.");
    }
}

public sealed record LeadResponse(long Id, long ProjectResearcherId, DateTime StartsAt, DateTime? EndsAt, bool IsCurrent, string ChangeReason)
{
    public string? ProjectResearcherName { get; init; }
}

public class ProjectsQuery : PageQuery
{
    public long? OrganizationId { get; init; }
    public long? ResearcherId { get; init; }
    public long? StudentId { get; init; }
    public long? AcademicGroupId { get; init; }
    public long? ResearchLineId { get; init; }
    public long? StatusId { get; init; }
    public bool? IsManagedInPlatform { get; init; }
}

public class ProjectRequest : ResearchRecordRequest
{
    [Required, StringLength(100)] public string ReferenceCode { get; init; } = "";
    [Required, StringLength(500)] public string Title { get; init; } = "";
    [Range(1, long.MaxValue)] public long OrganizationId { get; init; }
    [Range(1, long.MaxValue)] public long CurrencyId { get; init; }
    public bool IsManagedInPlatform { get; init; }
    public string? Abstract { get; init; }
    public string? ProblemStatement { get; init; }
    public string? Justification { get; init; }
    public string? TheoreticalFramework { get; init; }
    public string? Methodology { get; init; }
    public string? ExpectedResults { get; init; }
    public string? BibliographicReferences { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly EndsOn { get; init; }

    public void Apply(Projects row)
    {
        row.ReferenceCode = RecordActions.Code(ReferenceCode);
        row.Title = Title.Trim();
        row.OrganizationId = OrganizationId;
        row.CurrencyId = CurrencyId;
        row.IsManagedInPlatform = IsManagedInPlatform;
        row.Abstract = RecordActions.Clean(Abstract);
        row.ProblemStatement = RecordActions.Clean(ProblemStatement);
        row.Justification = RecordActions.Clean(Justification);
        row.TheoreticalFramework = RecordActions.Clean(TheoreticalFramework);
        row.Methodology = RecordActions.Clean(Methodology);
        row.ExpectedResults = RecordActions.Clean(ExpectedResults);
        row.BibliographicReferences = RecordActions.Clean(BibliographicReferences);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class CreateProjectRequest : ProjectRequest
{
    [Required] public InitialProjectLeadRequest? InitialLead { get; init; }
}

public sealed class InitialProjectLeadRequest
{
    [Range(1, long.MaxValue)] public long ResearcherId { get; init; }
    [Range(1, long.MaxValue)] public long ResearcherRoleId { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateTimeOffset? StartsAt { get; init; }
    [Required] public string ChangeReason { get; init; } = "";
}

public sealed class ChangeLeadRequest
{
    [Range(1, long.MaxValue)] public long ProjectResearcherId { get; init; }
    [Required] public string ChangeReason { get; init; } = "";
}
