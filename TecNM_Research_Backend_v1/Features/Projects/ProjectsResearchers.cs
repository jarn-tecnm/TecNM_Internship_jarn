using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ProjectManagement;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/researchers")]
public sealed class ProjectsResearchersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsResearchers, ProjectsResearchersResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.ResearcherId, row.ResearcherRoleId, row.Contribution, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.FamilyName + " " + row.Researcher.User.GivenName };

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsResearchersQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ProjectsResearchers>(query).Where(row => row.ProjectId == projectId);
        if (query.ResearcherId is long researcherId) rows = rows.Where(row => row.ResearcherId == researcherId);
        if (query.ResearcherRoleId is long researcherRoleId) rows = rows.Where(row => row.ResearcherRoleId == researcherRoleId);
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.ResearcherId, row.ResearcherRoleId, row.Contribution, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, ResearcherName = row.Researcher == null || row.Researcher.User == null ? null : row.Researcher.User.FamilyName + " " + row.Researcher.User.GivenName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ProjectsResearchers.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsResearchersRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        if (!await Db.CResearchersRoles.AnyAsync(item => item.Id == request.ResearcherRoleId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rol de participante no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new ProjectsResearchers { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ProjectsResearchersRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ProjectsResearchers.Where(row => row.ProjectId == projectId), id, ct);

        if (row.ResearcherId != request.ResearcherId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Researchers.AnyAsync(item => item.Id == request.ResearcherId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Investigador no disponible.");
        if (!await Db.CResearchersRoles.AnyAsync(item => item.Id == request.ResearcherRoleId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Rol de participante no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        if (request.EndsOn is not null && await Db.ProjectsLeads.AnyAsync(l => l.ProjectResearcherId == id && l.IsCurrent && l.IsActive && l.DeletedAt == null, ct))
            throw new ApiFault(409, "Designa otro responsable antes de cerrar su participación.");
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }
}

public sealed record ProjectsResearchersResponse(long Id, long ProjectId, long ResearcherId, long ResearcherRoleId, string? Contribution, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? ResearcherName { get; init; }
}

public sealed class ProjectsResearchersRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long ResearcherId { get; init; }
    [Range(1, long.MaxValue)] public long ResearcherRoleId { get; init; }
    public string? Contribution { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(ProjectsResearchers row)
    {
        row.ResearcherId = ResearcherId;
        row.ResearcherRoleId = ResearcherRoleId;
        row.Contribution = RecordActions.Clean(Contribution);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsResearchersQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? ResearcherId { get; init; }
    [Range(1, long.MaxValue)] public long? ResearcherRoleId { get; init; }
}
