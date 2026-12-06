using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Linq.Expressions;
using TecNM.Research.Features.Authentication;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.People;

[ApiController]
[Route("api/v1")]
public sealed class UsersController(AppDbContext db, ICurrentActor actor, ResearchAccessProfile access, IConfiguration configuration, DevelopmentLoginSettings development, IOptions<LoginControlOptions> central, TimeProvider clock,
    IOptions<LocalLoginOptions> localLogin, LocalAccounts accounts)
    : ResearchRecordsController(db, actor, access)
{
    private static readonly Expression<Func<Users, UserDirectoryEntry>> DirectoryEntry = u =>
        new(u.Id, u.GivenName, u.FamilyName, u.Email, u.IsActive,
            u.UsersRoles.Where(a => a.IsActive && a.DeletedAt == null && a.Role.IsActive && a.Role.DeletedAt == null)
                .OrderBy(a => a.Role.Name).Select(a => new UserDirectoryRole(a.RoleId, a.Role.Code, a.Role.Name)).ToArray());

    private bool TemporaryAccounts => development.AllowsUserAccounts(HttpContext, central.Value);

    [HttpGet("users/capabilities")]
    public async Task<IActionResult> Capabilities(CancellationToken ct)
    {
        await RequireAdministrator(ct);
        return Ok(new { temporaryAccounts = TemporaryAccounts, localAccounts = localLogin.Value.Enabled, manageRoles = TemporaryAccounts || localLogin.Value.Enabled ||
            configuration.GetValue<bool>("ResearchAccess:ManageRoleAssignments") });
    }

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
        return await Page(users, query, DirectoryEntry, ct);
    }

    [HttpGet("users/{id:long:min(1)}")]
    public async Task<IActionResult> Get(long id, CancellationToken ct)
    {
        await RequireOwnProfile(id, ct);
        var user = await Db.Users.AsNoTracking().Where(u => u.Id == id && u.DeletedAt == null)
            .Select(DirectoryEntry).SingleOrDefaultAsync(ct)
            ?? throw new ApiFault(404, "Usuario no disponible.");
        if (!TemporaryAccounts || !await IsAdministrator(ct)) return Ok(user);

        var diagnosis = user.Roles.Any(role => role.Code == "administrator")
            ? "Cuenta reservada. Usa las credenciales del administrador de pruebas."
            : await TestLoginBlockerAsync(user.Id, user.Email, user.IsActive, ct);
        return Ok(user with { TestLoginDetail = diagnosis ?? "Habilitado. Ingresa con el correo de esta ficha y la contraseña temporal." });
    }

    [HttpPost("users")]
    public async Task<IActionResult> Create(ManageUserRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (!TemporaryAccounts && !localLogin.Value.Enabled) throw new ApiFault(403, "El alta local no está habilitada.");
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        await DevelopmentLoginSettings.LockAccountsAsync(Db, ct);
        var email = await UniqueEmailAsync(request.Email, null, ct);
        var roles = await ValidateRolesAsync(request.RoleIds, ct);
        var user = new Users
        {
            IdentityProvider = localLogin.Value.Enabled ? LocalAccounts.Provider : DevelopmentLoginSettings.IdentityProvider,
            ExternalSubject = Guid.NewGuid().ToString("D"),
            GivenName = request.GivenName.Trim(), FamilyName = request.FamilyName.Trim(),
            Email = email, IsActive = request.IsActive!.Value
        };
        RecordActions.Created(user, ActorId);
        Db.Users.Add(user);
        await Db.SaveChangesAsync(ct);
        await ApplyRolesAsync(user.Id, roles, ct);
        Audit<Users>("create", user.Id, null);
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = user.Id }, await DirectoryAsync(user.Id, ct));
    }

    [HttpPut("users/{id:long:min(1)}")]
    public async Task<IActionResult> Update(long id, ManageUserRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        await DevelopmentLoginSettings.LockAccountsAsync(Db, ct);
        var user = await EditableUserAsync(id, ct);
        if (localLogin.Value.Enabled) await accounts.LockAsync(id, ct);
        var oldEmail = user.Email;
        user.Email = await UniqueEmailAsync(request.Email, id, ct);
        user.GivenName = request.GivenName.Trim();
        user.FamilyName = request.FamilyName.Trim();
        user.IsActive = request.IsActive!.Value;
        if (request.RoleIds is not null)
        {
            await RequireRoleManagement(id, ct);
            await ApplyRolesAsync(id, await ValidateRolesAsync(request.RoleIds, ct), ct);
        }
        if (!user.IsActive || !string.Equals(oldEmail, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            await RevokeSessionsAsync(id, "account_updated", false, ct);
            if (localLogin.Value.Enabled)
                await Db.Set<LocalAccessChallenge>().Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        }
        await Save(user, "update", null, ct);
        await tx.CommitAsync(ct);
        return Ok(await DirectoryAsync(id, ct));
    }

    [HttpPatch("users/{id:long:min(1)}/active")]
    public async Task<IActionResult> SetActive(long id, UserActiveRequest request, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        await DevelopmentLoginSettings.LockAccountsAsync(Db, ct);
        var user = await EditableUserAsync(id, ct);
        if (localLogin.Value.Enabled) await accounts.LockAsync(id, ct);
        user.IsActive = request.IsActive!.Value;
        if (!user.IsActive)
        {
            await RevokeSessionsAsync(id, "local_account_disabled", false, ct);
            if (localLogin.Value.Enabled)
                await Db.Set<LocalAccessChallenge>().Where(c => c.UserId == id).ExecuteDeleteAsync(ct);
        }
        await Save(user, user.IsActive ? "activate" : "deactivate", null, ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpPost("users/{id:long:min(1)}/reset-password")]
    public async Task<IActionResult> ResetPassword(long id, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if (localLogin.Value.Enabled)
        {
            var target = await EditableUserAsync(id, ct);
            if (target.IdentityProvider == DevelopmentLoginSettings.IdentityProvider &&
                target.ExternalSubject == DevelopmentLoginSettings.BootstrapSubject)
                throw new ApiFault(409, "La cuenta administradora de pruebas se gestiona por separado.");
            await accounts.SendPasswordLinkAsync(id, ct);
            return NoContent();
        }
        if (!TemporaryAccounts) throw new ApiFault(403, "El restablecimiento de contraseña no está habilitado.");
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        await DevelopmentLoginSettings.LockAccountsAsync(Db, ct);
        var user = await EditableUserAsync(id, ct);
        var blocker = await TestLoginBlockerAsync(id, user.Email, user.IsActive, ct);
        if (blocker is not null) throw new ApiFault(409, blocker);
        await RevokeSessionsAsync(id, "password_reset", true, ct);
        Audit<Users>("reset_password", id, null);
        await Db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private Task<UserDirectoryEntry> DirectoryAsync(long id, CancellationToken ct) =>
        Db.Users.Where(u => u.Id == id).Select(DirectoryEntry).SingleAsync(ct);

    private async Task<Users> EditableUserAsync(long id, CancellationToken ct)
    {
        var user = await Find(Db.Users, id, ct);
        if (id == ActorId || await Db.UsersRoles.AnyAsync(a => a.UserId == id && a.IsActive && a.DeletedAt == null
            && a.Role.Code == "administrator", ct))
            throw new ApiFault(403, "La cuenta administradora se gestiona por el procedimiento institucional.");
        return user;
    }

    private async Task<string?> TestLoginBlockerAsync(long id, string input, bool active, CancellationToken ct)
    {
        if (!active) return "Cuenta inactiva. Actívala para usar el acceso de pruebas.";
        if (!new EmailAddressAttribute().IsValid(input.Trim()))
            return "El correo de esta ficha no es válido. Corrígelo antes de ingresar.";
        return await EmailInUseAsync(input.Trim().ToLowerInvariant(), id, ct)
            ? "El correo aparece en más de una cuenta. Asigna un correo único para ingresar."
            : null;
    }

    private async Task<string> UniqueEmailAsync(string input, long? id, CancellationToken ct)
    {
        var email = input.Trim().ToLowerInvariant();
        if (await EmailInUseAsync(email, id, ct))
            throw new ApiFault(409, "Ya existe un usuario con ese correo.");
        return email;
    }

    private Task<bool> EmailInUseAsync(string email, long? id, CancellationToken ct) =>
        Db.Users.AnyAsync(u => (id == null || u.Id != id) && u.DeletedAt == null &&
            u.Email.Trim().ToLower() == email, ct);

    private async Task<long[]> ValidateRolesAsync(long[]? input, CancellationToken ct)
    {
        var ids = input?.Distinct().ToArray() ?? [];
        var roles = await Db.CRoles.Where(r => ids.Contains(r.Id) && r.IsActive && r.DeletedAt == null &&
            r.Code != "administrator").Select(r => r.Id).ToArrayAsync(ct);
        if (roles.Length != ids.Length) throw new ApiFault(400, "Selecciona roles vigentes y delegables.");
        var grants = await Db.RolesPermissions.Where(r => ids.Contains(r.RoleId) && r.IsActive && r.DeletedAt == null
            && r.Permission.IsActive && r.Permission.DeletedAt == null).Select(r => r.Permission.Code).Distinct().ToArrayAsync(ct);
        if (grants.Except((await Access.GetAsync(ct)).Permissions, StringComparer.Ordinal).Any())
            throw new ApiFault(403, "Un rol incluye permisos que no puedes asignar.");
        return roles;
    }

    private async Task ApplyRolesAsync(long id, long[] roles, CancellationToken ct)
    {
        var existing = await Db.UsersRoles.Where(r => r.UserId == id && r.IsActive && r.DeletedAt == null &&
            r.Role.IsActive && r.Role.DeletedAt == null).ToListAsync(ct);
        foreach (var assignment in existing.Where(r => !roles.Contains(r.RoleId)))
            RecordActions.Delete(assignment, ActorId);
        foreach (var roleId in roles.Except(existing.Select(r => r.RoleId)))
        {
            var assignment = new UsersRoles { UserId = id, RoleId = roleId, IsActive = true };
            RecordActions.Created(assignment, ActorId);
            Db.UsersRoles.Add(assignment);
        }
    }

    private Task<int> RevokeSessionsAsync(long id, string reason, bool onlyDevelopment, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return Db.Set<UserSession>().Where(s => s.UserId == id && s.RevokedAt == null &&
            (!onlyDevelopment || (s.SourceAttemptId == null && !s.PasswordAuthenticated)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now).SetProperty(x => x.RevokedReason, reason), ct);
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
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        if (localLogin.Value.Enabled) await accounts.LockAsync(id, ct);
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
        await tx.CommitAsync(ct);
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
        await using var tx = await Db.Database.BeginTransactionAsync(ct);
        if (localLogin.Value.Enabled) await accounts.LockAsync(id, ct);
        var assignment = await Find(Db.UsersRoles.Include(r => r.Role).Where(r => r.UserId == id), assignmentId, ct);
        if (assignment.Role.Code == "administrator") throw new ApiFault(403, "Usa el procedimiento institucional para revocar administradores.");
        RecordActions.Delete(assignment, ActorId);
        await Save(assignment, "revoke_role", null, ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private async Task RequireRoleManagement(long targetId, CancellationToken ct)
    {
        await RequireAdministrator(ct);
        if ((!TemporaryAccounts && !localLogin.Value.Enabled && !configuration.GetValue<bool>("ResearchAccess:ManageRoleAssignments")) || targetId == ActorId)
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


public sealed record UserDirectoryRole(long Id, string Code, string Name);
public sealed record UserDirectoryEntry(long Id, string GivenName, string FamilyName, string Email, bool IsActive, UserDirectoryRole[] Roles)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? TestLoginDetail { get; init; }
}
public sealed record UserActiveRequest([Required] bool? IsActive);
public sealed record ManageUserRequest(
    [Required, EmailAddress, StringLength(320)] string Email,
    [Required, StringLength(150)] string GivenName,
    [Required, StringLength(200)] string FamilyName,
    [Required] bool? IsActive,
    [MaxLength(100)] long[]? RoleIds);
