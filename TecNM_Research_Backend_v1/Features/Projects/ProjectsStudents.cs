using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.ProjectManagement;

[ApiController]
[Route("api/v1/projects/{projectId:long:min(1)}/students")]
public sealed class ProjectsStudentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<ProjectsStudents, ProjectsStudentsResponse>> ToResponse = row =>
        new(row.Id, row.ProjectId, row.StudentId, row.Activities, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { StudentNumber = row.Student == null ? null : row.Student.StudentNumber };

    [HttpGet]
    public async Task<IActionResult> List(long projectId, [FromQuery] ProjectsStudentsQuery query, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        var rows = Records<ProjectsStudents>(query).Where(row => row.ProjectId == projectId);
        if (query.StudentId is long studentId) rows = rows.Where(row => row.StudentId == studentId);
        return await Page(rows, query, row => new { row.Id, row.ProjectId, row.StudentId, row.Activities, row.StartsOn, row.EndsOn, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, StudentNumber = row.Student == null ? null : row.Student.StudentNumber }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long projectId, long id, CancellationToken ct)
    {
        await RequireProject(projectId, false, ct);
        return await Detail(Db.ProjectsStudents.Where(row => row.ProjectId == projectId), id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(long projectId, ProjectsStudentsRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        if (!await Db.Students.AnyAsync(item => item.Id == request.StudentId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Estudiante no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        var row = new ProjectsStudents { ProjectId = projectId, IsActive = true };
        request.Apply(row);
        await Insert(row, projectId, ct);
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { projectId, id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long projectId, long id, ProjectsStudentsRequest request, CancellationToken ct)
    {
        await RequireProject(projectId, true, ct);
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        await LockProject(projectId, ct);
        await RequireProject(projectId, true, ct);
        var row = await Find(Db.ProjectsStudents.Where(row => row.ProjectId == projectId), id, ct);

        if (row.StudentId != request.StudentId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Students.AnyAsync(item => item.Id == request.StudentId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Estudiante no disponible.");
        CheckDates(request.StartsOn, request.EndsOn);
        request.Apply(row);
        await Save(row, "update", projectId, ct);
        await transaction.CommitAsync(ct);
        return Ok(ToResponse.Compile()(row));
    }
}

public sealed record ProjectsStudentsResponse(long Id, long ProjectId, long StudentId, string? Activities, DateOnly StartsOn, DateOnly? EndsOn, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? StudentNumber { get; init; }
}

public sealed class ProjectsStudentsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long StudentId { get; init; }
    public string? Activities { get; init; }
    public DateOnly StartsOn { get; init; }
    public DateOnly? EndsOn { get; init; }

    public void Apply(ProjectsStudents row)
    {
        row.StudentId = StudentId;
        row.Activities = RecordActions.Clean(Activities);
        row.StartsOn = StartsOn;
        row.EndsOn = EndsOn;
        ApplyPresentation(row);
    }
}

public sealed class ProjectsStudentsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? StudentId { get; init; }
}
