using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TecNM.Research.Data;

namespace TecNM.Research.Common;

public static class ResearchPolicies
{
    public const string Administrator = "research.administrator";
    public const string Member = "research.member";
    public const string Upload = "research.upload";
}
public sealed record AccessProfile(string[] Roles, string[] Permissions)
{
    public bool Administrator => Roles.Contains("administrator", StringComparer.Ordinal);
}
public sealed class ResearchAccessProfile(AppDbContext db, ICurrentActor actor)
{
    private Task<AccessProfile>? value;
    public Task<AccessProfile> GetAsync(CancellationToken ct) => value ??= LoadAsync(ct);
    private async Task<AccessProfile> LoadAsync(CancellationToken ct)
    {
        if (actor.Id is not long id) return new([], []);
        var assignments = db.UsersRoles.AsNoTracking().Where(x => x.UserId == id && x.IsActive && x.DeletedAt == null
            && x.Role.IsActive && x.Role.DeletedAt == null);
        var roles = await assignments.Select(x => x.Role.Code).Distinct().OrderBy(x => x).ToArrayAsync(ct);
        var permissions = await db.RolesPermissions.AsNoTracking().Where(x => x.IsActive && x.DeletedAt == null
            && x.Permission.IsActive && x.Permission.DeletedAt == null
            && assignments.Any(a => a.RoleId == x.RoleId))
            .Select(x => x.Permission.Code).Distinct().OrderBy(x => x).ToArrayAsync(ct);
        return new(roles, permissions);
    }
}
public sealed record ResearchRequirement(bool Upload = false, bool Member = false) : IAuthorizationRequirement;
public sealed class ResearchAuthorizationHandler(ResearchAccessProfile profiles, AppDbContext db, ICurrentActor actor,
    IHttpContextAccessor http) : AuthorizationHandler<ResearchRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ResearchRequirement requirement)
    {
        var ct = http.HttpContext?.RequestAborted ?? default;
        var profile = await profiles.GetAsync(ct);
        if (profile.Administrator || (requirement.Member && profile.Roles.Length > 0) || (requirement.Upload && profile.Permissions.Contains("projects.edit", StringComparer.Ordinal)
            && await db.Researchers.AnyAsync(r => r.UserId == actor.Id && r.IsActive && r.DeletedAt == null, ct)))
            context.Succeed(requirement);
    }
}
public sealed class HttpCurrentActor(IHttpContextAccessor http) : ICurrentActor
{
    public long? Id => http.HttpContext?.User.Identity?.IsAuthenticated == true
        && http.HttpContext.User.Identity.AuthenticationType == Features.Authentication.AccessCookies.Scheme
        && long.TryParse(http.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
