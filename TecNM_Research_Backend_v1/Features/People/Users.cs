using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1")]
public sealed class UsersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, IConfiguration configuration)
    : ResearchRecordsController(db, actor, access)
{
    [HttpGet("users")]
    public async Task<IActionResult> List([FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        var users = Records<Users>(query);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            users = users.Where(u => EF.Functions.ILike(u.GivenName + " " + u.FamilyName, pattern)
                || EF.Functions.ILike(u.Email, pattern));
        }
        return await Page(users, query, u => new { u.Id, u.GivenName, u.FamilyName, u.IsActive }, ct);
    }

    [HttpGet("users/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireOwnProfile(id, ct);
        return await Detail(Db.Users, id, u => new { u.Id, u.GivenName, u.FamilyName, u.Email, u.IsActive }, ct);
    }

    [HttpGet("users/{id:long:min(1)}/roles")]
    public async Task<IActionResult> Roles(long id, [FromQuery] PageQuery query, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await Find(Db.Users.AsNoTracking(), id, ct);
        return await Page(Records<UsersRoles>(query).Where(r => r.UserId == id), query,
            r => new { r.Id, r.UserId, r.RoleId, r.Role.Code, r.Role.Name, r.IsActive, r.DeletedAt }, ct);
    }

    [HttpPost("users/{id:long:min(1)}/roles")]
    public async Task<IActionResult> Assign(long id, AssignRoleRequest request, CancellationToken ct)
    {
        await RequireRoleManagement(id, ct);
        if (!await Db.Users.AnyAsync(u => u.Id == id && u.IsActive && u.DeletedAt == null, ct))
            throw new ApiFault(404, "Usuario no disponible.");
        var role = await Db.CRoles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == request.RoleId && r.IsActive && r.DeletedAt == null, ct)
            ?? throw new ApiFault(400, "Rol no disponible.");
        if (role.Code == "administrator") throw new ApiFault(403, "Usa el procedimiento institucional para asignar administradores.");
        var grants = await Db.RolesPermissions.Where(r => r.RoleId == role.Id && r.IsActive && r.DeletedAt == null
            && r.Permission.IsActive && r.Permission.DeletedAt == null).Select(r => r.Permission.Code).ToArrayAsync(ct);
        var profile = await Access.GetAsync(ct);
        if (grants.Except(profile.Permissions, StringComparer.Ordinal).Any())
            throw new ApiFault(403, "El rol incluye permisos que no puedes asignar.");
        var assignment = new UsersRoles { UserId = id, RoleId = role.Id, IsActive = true };
        await Insert(assignment, null, ct);
        return CreatedAtAction(nameof(Role), new { id, assignmentId = assignment.Id },
            new { assignment.Id, assignment.UserId, assignment.RoleId, role.Code });
    }

    [HttpGet("users/{id:long:min(1)}/roles/{assignmentId:long:min(1)}")]
    public async Task<IActionResult> Role(long id, long assignmentId, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        return await Detail(Db.UsersRoles.Where(r => r.UserId == id), assignmentId,
            r => new { r.Id, r.UserId, r.RoleId, r.Role.Code, r.Role.Name, r.IsActive }, ct);
    }

    [HttpDelete("users/{id:long:min(1)}/roles/{assignmentId:long:min(1)}")]
    public async Task<IActionResult> Revoke(long id, long assignmentId, CancellationToken ct)
    {
        await RequireRoleManagement(id, ct);
        var assignment = await Find(Db.UsersRoles.Include(r => r.Role).Where(r => r.UserId == id), assignmentId, ct);
        if (assignment.Role.Code == "administrator") throw new ApiFault(403, "Usa el procedimiento institucional para revocar administradores.");
        RecordActions.Delete(assignment, ActorId);
        await Save(assignment, "revoke_role", null, ct);
        return NoContent();
    }

    private async Task RequireRoleManagement(long targetId, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (!configuration.GetValue<bool>("ResearchAccess:ManageRoleAssignments") || targetId == ActorId)
            throw new ApiFault(403, "La operación de asignación de roles no está habilitada para este usuario.");
    }

    [HttpGet("profiles/me")]
    public async Task<IActionResult> MyProfiles(CancellationToken ct)
    {
        var id = ActorId;
        var researcherId = await Db.Researchers.Where(r => r.UserId == id && r.IsActive && r.DeletedAt == null)
            .Select(r => (long?)r.Id).SingleOrDefaultAsync(ct);
        var studentId = await Db.Students.Where(s => s.UserId == id && s.IsActive && s.DeletedAt == null)
            .Select(s => (long?)s.Id).SingleOrDefaultAsync(ct);
        return Ok(new { researcherId, studentId });
    }
}

public sealed class AssignRoleRequest
{
    [Range(1, long.MaxValue)] public long RoleId { get; init; }
}
