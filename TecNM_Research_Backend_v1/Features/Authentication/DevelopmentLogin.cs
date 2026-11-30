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
    private readonly byte[] usernameHash = [];
    private readonly byte[] passwordHash = [];

    public bool Enabled { get; }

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
    public const int UsernameLimit = 128;
    public const int PasswordLimit = 256;
}

[ApiController]
[AllowAnonymous]
[Route("api/v1/session")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DevelopmentLoginController(DevelopmentLoginSettings settings, IOptions<LoginControlOptions> central,
    AppDbContext db, LocalSessions sessions, ICurrentActor actor, AuthEvents events, TimeProvider clock) : ControllerBase
{
    private const string Subject = "test-administrator";

    [HttpGet("options")]
    public IActionResult Options() => Ok(new { loginControlEnabled = central.Value.Enabled, testLoginEnabled = settings.Enabled });

    [HttpPost("test-login")]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Login(DevelopmentLoginRequest request, CancellationToken ct)
    {
        if (!settings.Enabled) return NotFound();

        var correlation = Guid.NewGuid();
        if (!settings.Accepts(request.Username, request.Password))
        {
            events.Add("test_login_rejected", "denied", correlation, error: "invalid_credentials");
            await db.SaveChangesAsync(ct);
            return SecurityProblems.Result(401, "invalid_credentials");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Serializa el primer acceso aunque dos navegadores ingresen al mismo tiempo.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(741025, 20261130)", ct);

        var user = await db.Users.SingleOrDefaultAsync(row =>
            row.IdentityProvider == DevelopmentLoginSettings.IdentityProvider && row.ExternalSubject == Subject, ct);
        if (actor.Id is long existingUserId && user?.Id != existingUserId)
            return SecurityProblems.Result(409, "account_switch_required");
        if (user is not null && (!user.IsActive || user.DeletedAt != null))
            return SecurityProblems.Result(403, "local_account_disabled");

        var roleId = await db.CRoles.Where(role => role.Code == "administrator" && role.IsActive && role.DeletedAt == null)
            .Select(role => (long?)role.Id).SingleOrDefaultAsync(ct);
        if (roleId is null)
            return SecurityProblems.Result(503, "administrator_role_unavailable");

        var now = clock.GetUtcNow().UtcDateTime;
        if (user is null)
        {
            user = new Users
            {
                IdentityProvider = DevelopmentLoginSettings.IdentityProvider, ExternalSubject = Subject,
                Email = "research-test-administrator@example.invalid", GivenName = "Administración", FamilyName = "de pruebas",
                IsActive = true, CreatedAt = now, UpdatedAt = now
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);
            db.UsersRoles.Add(new UsersRoles
            {
                UserId = user.Id, RoleId = roleId.Value, IsActive = true, CreatedAt = now, UpdatedAt = now
            });
        }
        // Si se retiró la asignación, respetar esa deshabilitación administrativa.
        else if (!await db.UsersRoles.AnyAsync(role => role.UserId == user.Id && role.RoleId == roleId
                && role.IsActive && role.DeletedAt == null, ct))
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
}
