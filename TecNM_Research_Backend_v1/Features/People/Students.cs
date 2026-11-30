using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1/students")]
public sealed class StudentsController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Students, StudentsResponse>> ToResponse = row =>
        new(row.Id, row.UserId, row.AcademicProgramId, row.StudentNumber, row.Semester, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, row.Notes)
        { UserName = row.User == null ? null : row.User.GivenName + " " + row.User.FamilyName };

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] StudentsQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var rows = Records<Students>(query);
        if (query.UserId is long userId) rows = rows.Where(row => row.UserId == userId);
        if (query.AcademicProgramId is long academicProgramId) rows = rows.Where(row => row.AcademicProgramId == academicProgramId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(row => EF.Functions.ILike(row.StudentNumber, pattern));
        }
        return await Page(rows, query, row => new { row.Id, row.UserId, row.AcademicProgramId, row.StudentNumber, row.Semester, row.IsActive, row.IsVisible, row.DisplayOrder, row.CreatedAt, row.CreatedBy, row.UpdatedAt, row.UpdatedBy, row.DeletedAt, row.DeletedBy, UserName = row.User == null ? null : row.User.GivenName + " " + row.User.FamilyName }, ct);
    }

    [HttpGet("{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        var profile = await Find(Db.Students.AsNoTracking(), id, ct);
        await RequireOwnProfile(profile.UserId, ct);
        return await Detail(Db.Students, id, ToResponse, ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(StudentsRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        if (!await Db.CAcademicPrograms.AnyAsync(item => item.Id == request.AcademicProgramId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Programa académico no disponible.");
        var row = new Students { IsActive = true };
        request.Apply(row);
        await Insert(row, null, ct);
        return CreatedAtAction(nameof(Get), new { id = row.Id }, ToResponse.Compile()(row));
    }

    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, StudentsRequest request, CancellationToken ct)
    {

        var row = await Find(Db.Students, id, ct);
        await RequireOwnProfile(row.UserId, ct);
        if (row.UserId != request.UserId) throw new ApiFault(409, "No se puede cambiar la identidad asociada.");
        if (!await Db.Users.AnyAsync(item => item.Id == request.UserId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Usuario no disponible.");
        if (!await Db.CAcademicPrograms.AnyAsync(item => item.Id == request.AcademicProgramId && item.IsActive && item.DeletedAt == null, ct))
            throw new ApiFault(400, "Programa académico no disponible.");
        request.Apply(row);
        await Save(row, "update", null, ct);
        return Ok(ToResponse.Compile()(row));
    }

    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Students, id, ct);
        if (await Db.ProjectsStudents.AnyAsync(item => item.StudentId == id && item.DeletedAt == null, ct))
            throw new ApiFault(409, "El registro tiene dependencias que deben conservarse.");
        RecordActions.Delete(row, ActorId);
        await Save(row, "delete", null, ct);
        return NoContent();
    }

    [HttpPatch("{id:long:min(1)}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var row = await Find(Db.Students, id, ct, deleted: true);
        if (row.DeletedAt is null) throw new ApiFault(409, "El registro no está eliminado.");
        RecordActions.Restore(row, ActorId);
        await Save(row, "restore", null, ct);
        return NoContent();
    }
}

public sealed record StudentsResponse(long Id, long UserId, long AcademicProgramId, string StudentNumber, int? Semester, bool IsActive, bool IsVisible, int DisplayOrder, DateTime CreatedAt, long? CreatedBy, DateTime UpdatedAt, long? UpdatedBy, DateTime? DeletedAt, long? DeletedBy, string? Notes)
{
    public string? UserName { get; init; }
}

public sealed class StudentsRequest : ResearchRecordRequest
{
    [Range(1, long.MaxValue)] public long UserId { get; init; }
    [Range(1, long.MaxValue)] public long AcademicProgramId { get; init; }
    [Required, StringLength(50)] public string StudentNumber { get; init; } = "";
    [Range(1, int.MaxValue)] public int? Semester { get; init; }

    public void Apply(Students row)
    {
        row.UserId = UserId;
        row.AcademicProgramId = AcademicProgramId;
        row.StudentNumber = StudentNumber.Trim();
        row.Semester = Semester;
        ApplyPresentation(row);
    }
}

public sealed class StudentsQuery : PageQuery
{
    [Range(1, long.MaxValue)] public long? UserId { get; init; }
    [Range(1, long.MaxValue)] public long? AcademicProgramId { get; init; }
}
