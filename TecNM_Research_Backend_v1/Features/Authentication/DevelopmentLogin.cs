using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Authentication;

public sealed class DevelopmentLoginSettings
{
    public const string IdentityProvider = "tecnm-research-development";
    public const string BootstrapSubject = "test-administrator";
    public const string TemporaryPassword = "Temporal-2026";
    private static readonly byte[] TemporaryHash = AccessCookies.Hash(TemporaryPassword);
    private readonly byte[] usernameHash = [];
    private readonly byte[] passwordHash = [];

    public bool Enabled { get; }
    public bool UserAccountsEnabled { get; }

    public bool AllowsUserAccounts(HttpContext context, LoginControlOptions central) =>
        UserAccountsEnabled && !central.Enabled &&
        context.Request.Host.Host is ("localhost" or "127.0.0.1" or "[::1]" or "::1") && context.Connection.RemoteIpAddress is { } ip &&
        System.Net.IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    public static bool AcceptsTemporaryPassword(string password) =>
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(TemporaryHash, AccessCookies.Hash(password));

    public static Task LockAccountsAsync(AppDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(741025, 20261130)", ct);

    public DevelopmentLoginSettings(IWebHostEnvironment environment)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("ResearchTestLogin__Enabled"), "true", StringComparison.OrdinalIgnoreCase))
            return;

        if (!environment.IsDevelopment())
            throw new InvalidOperationException("ResearchTestLogin solo puede habilitarse en Development.");

        var username = Environment.GetEnvironmentVariable("ResearchTestLogin__Username");
        var password = Environment.GetEnvironmentVariable("ResearchTestLogin__Password");
        if (string.IsNullOrWhiteSpace(username) || username.Length > DevelopmentLoginRequest.UsernameLimit
            || string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > DevelopmentLoginRequest.PasswordLimit)
            throw new InvalidOperationException("Configura el usuario y una contraseña de al menos 12 caracteres para ResearchTestLogin.");

        usernameHash = AccessCookies.Hash(username);
        passwordHash = AccessCookies.Hash(password);
        Enabled = true;
        UserAccountsEnabled = string.Equals(Environment.GetEnvironmentVariable("ResearchTestLogin__EnableUserAccounts"),
            "true", StringComparison.OrdinalIgnoreCase);
    }

    public bool Accepts(string username, string password)
    {
        var correctUsername = System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(usernameHash, AccessCookies.Hash(username));
        var correctPassword = System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(passwordHash, AccessCookies.Hash(password));
        return Enabled && correctUsername && correctPassword;
    }
}

public sealed record DevelopmentLoginRequest(
    [Required, StringLength(DevelopmentLoginRequest.UsernameLimit)] string Username,
    [Required, StringLength(DevelopmentLoginRequest.PasswordLimit)] string Password)
{
    public const int UsernameLimit = 320;
    public const int PasswordLimit = 256;
}

[ApiController]
[AllowAnonymous]
[Route("api/v1/session")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DevelopmentLoginController(DevelopmentLoginSettings settings, IOptions<LoginControlOptions> central,
    AppDbContext db, LocalSessions sessions, ICurrentActor actor, AuthEvents events, TimeProvider clock,
    IOptions<LocalLoginOptions> localLogin) : ControllerBase
{
    [HttpGet("options")]
    public IActionResult Options() => Ok(new { loginControlEnabled = central.Value.Enabled, localLoginEnabled = localLogin.Value.Enabled,
        testLoginEnabled = settings.Enabled, testUserAccountsEnabled = settings.AllowsUserAccounts(HttpContext, central.Value) });

    [HttpPost("test-login")]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Login(DevelopmentLoginRequest request, CancellationToken ct)
    {
        if (!settings.Enabled) return NotFound();

        var correlation = Guid.NewGuid();
        var bootstrap = settings.Accepts(request.Username, request.Password);
        var temporary = settings.AllowsUserAccounts(HttpContext, central.Value)
            && DevelopmentLoginSettings.AcceptsTemporaryPassword(request.Password.Trim());
        if (!bootstrap && !temporary) return await RejectAsync(correlation, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await DevelopmentLoginSettings.LockAccountsAsync(db, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        Users? user;
        if (bootstrap)
        {
            user = await GetBootstrapUserAsync(now, ct);
            if (user is null) return SecurityProblems.Result(503, "administrator_role_unavailable");
            if (!await IsAdministratorAsync(user.Id, ct))
                return SecurityProblems.Result(403, "local_account_disabled");
        }
        else
        {
            var email = request.Username.Trim().ToLowerInvariant();
            var matches = await db.Users.Where(u => u.DeletedAt == null && u.Email.Trim().ToLower() == email).OrderBy(u => u.Id).Take(2).ToListAsync(ct);
            user = matches.Count == 1 ? matches[0] : null;
            if (user is null || (user.IdentityProvider == DevelopmentLoginSettings.IdentityProvider &&
                user.ExternalSubject == DevelopmentLoginSettings.BootstrapSubject) || await IsAdministratorAsync(user.Id, ct))
            {
                await transaction.CommitAsync(ct);
                return await RejectAsync(correlation, ct);
            }
        }
        if (actor.Id is long existingUserId && user.Id != existingUserId)
            return SecurityProblems.Result(409, "account_switch_required");
        if (!user.IsActive || user.DeletedAt != null)
            return SecurityProblems.Result(403, "local_account_disabled");

        // Reemplaza la sesión previa de este navegador si vuelve a ingresar con la misma cuenta.
        if (LocalSessions.SessionId(User) is Guid previousSessionId)
        {
            await db.Set<UserSession>().Where(session => session.Id == previousSessionId && session.UserId == user.Id && session.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAt, now)
                    .SetProperty(session => session.RevokedReason, "replaced"), ct);
            events.Add("session_revoked", "success", correlation, user.Id, previousSessionId);
        }

        var session = sessions.Create(user.Id, attemptId: null);
        events.Add("test_session_created", "success", correlation, user.Id, session.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await LocalSessions.SignInAsync(HttpContext, session);
        return NoContent();
    }

    private async Task<IActionResult> RejectAsync(Guid correlation, CancellationToken ct)
    {
        events.Add("test_login_rejected", "denied", correlation, error: "invalid_credentials");
        await db.SaveChangesAsync(ct);
        return SecurityProblems.Result(401, "invalid_credentials");
    }

    private Task<bool> IsAdministratorAsync(long id, CancellationToken ct) =>
        db.UsersRoles.AnyAsync(r => r.UserId == id && r.IsActive && r.DeletedAt == null &&
            r.Role.Code == "administrator" && r.Role.IsActive && r.Role.DeletedAt == null, ct);

    private async Task<Users?> GetBootstrapUserAsync(DateTime now, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(row =>
            row.IdentityProvider == DevelopmentLoginSettings.IdentityProvider &&
            row.ExternalSubject == DevelopmentLoginSettings.BootstrapSubject, ct);
        if (user is not null) return user;
        var roleId = await db.CRoles.Where(role => role.Code == "administrator" && role.IsActive && role.DeletedAt == null)
            .Select(role => (long?)role.Id).SingleOrDefaultAsync(ct);
        if (roleId is null) return null;
        user = new Users
        {
            IdentityProvider = DevelopmentLoginSettings.IdentityProvider, ExternalSubject = DevelopmentLoginSettings.BootstrapSubject,
            Email = "research-test-administrator@example.invalid", GivenName = "Administración", FamilyName = "de pruebas",
            IsActive = true, CreatedAt = now, UpdatedAt = now
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        db.UsersRoles.Add(new UsersRoles
        {
            UserId = user.Id, RoleId = roleId.Value, IsActive = true, CreatedAt = now, UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);
        return user;
    }

}
