using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TecNM.Research.Common;
using TecNM.Research.Data;
using TecNM.Research.Entities;

namespace TecNM.Research.Features.Authentication;

public sealed class LocalAccounts(AppDbContext db, IOptions<ResearchAccessOptions> access, IResearchAuthMail mail,
    TimeProvider clock, AuthEvents events, IDataProtectionProvider protection)
{
    public const string Provider = "tecnm-research-local";
    internal const string IdentityProvider = "tecnm-research-development";
    internal const string BootstrapSubject = "test-administrator";

    public static Task LockAccountsAsync(AppDbContext db, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(741025, 20261130)", ct);
    public const int CodeLifetimeSeconds = 300;
    private static readonly string[] PrivilegedRoles = ["administrator", "academic_authority", "committee_member"];
    private static readonly string[] PrivilegedPermissions = ["reviews.write", "academic.authorize", "reference_data.manage"];

    public IQueryable<Users> ByEmail(string email) =>
        db.Users.Where(u => u.DeletedAt == null && u.Email.Trim().ToLower() == email);

    public Task<bool> RequiresSecondFactorAsync(long userId, CancellationToken ct) =>
        db.UsersRoles.AnyAsync(assignment => assignment.UserId == userId && assignment.IsActive && assignment.DeletedAt == null &&
            assignment.Role.IsActive && assignment.Role.DeletedAt == null &&
            (PrivilegedRoles.Contains(assignment.Role.Code) ||
             db.RolesPermissions.Any(grant => grant.RoleId == assignment.RoleId && grant.IsActive && grant.DeletedAt == null &&
                 grant.Permission.IsActive && grant.Permission.DeletedAt == null && PrivilegedPermissions.Contains(grant.Permission.Code))), ct);

    // Todos los cambios de contraseña y verificaciones de esta cuenta se serializan en PostgreSQL.
    public Task LockAsync(long userId, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({userId})", ct);

    public async Task SavePasswordAsync(long userId, string hash, CancellationToken ct)
    {
        var credential = await db.Set<LocalCredential>().FindAsync([userId], ct);
        if (credential is null)
            db.Set<LocalCredential>().Add(new() { Id = userId, PasswordHash = hash });
        else
        {
            credential.PasswordHash = hash;
            credential.FailedAttempts = 0;
            credential.LockedUntil = null;
        }
        await db.Set<LocalAccessChallenge>().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        await db.Set<UserSession>().Where(s => s.UserId == userId && s.PasswordAuthenticated && s.RevokedAt == null)
            .ExecuteUpdateAsync(q => q.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.RevokedReason, "password_reset"), ct);
        events.Add("local_password_set", "success", Guid.NewGuid(), userId);
        await db.SaveChangesAsync(ct);
    }

    public async Task SendPasswordLinkAsync(long userId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(userId, ct);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId && u.IsActive && u.DeletedAt == null, ct)
            ?? throw new ApiFault(409, "La cuenta debe estar activa.");
        var email = user.Email.Trim();
        if (!new EmailAddressAttribute().IsValid(email) ||
            await ByEmail(email.ToLowerInvariant()).AnyAsync(u => u.Id != userId, ct))
            throw new ApiFault(409, "Asigna un correo válido y único a la cuenta.");
        var now = clock.GetUtcNow().UtcDateTime;
        var existing = await db.Set<LocalAccessChallenge>().FirstOrDefaultAsync(c => c.UserId == userId && c.Purpose == "password", ct);
        if (existing is not null && existing.ExpiresAt > now.AddMinutes(29))
            throw new ApiFault(429, "Espera un minuto antes de enviar otro enlace.");
        if (existing is not null)
        {
            db.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
        var proof = AccessCookies.NewState();
        var challenge = new LocalAccessChallenge { Id = Guid.NewGuid(), UserId = userId, Purpose = "password",
            Email = email, ProofHash = AccessCookies.Hash(proof), ExpiresAt = now.AddMinutes(30) };
        db.Add(challenge);
        events.Add("local_password_link_requested", "success", challenge.Id, userId);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var link = access.Value.PublicOrigin.TrimEnd('/') + "/auth/login#restablecer=" + Pack(challenge.Id, proof);
        await SendAsync(challenge, "Define tu contraseña de Investigación",
            "Abre este enlace de un solo uso. Vence en 30 minutos.\n\n" + link, ct);
    }

    public async Task SendAsync(LocalAccessChallenge challenge, string subject, string message, CancellationToken ct)
    {
        try { await mail.SendAsync(challenge.Email, subject, message, ct); }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            await db.Set<LocalAccessChallenge>().Where(c => c.Id == challenge.Id).ExecuteDeleteAsync(ct);
            throw new ApiFault(503, "No se pudo enviar el correo. Inténtalo nuevamente.");
        }
    }

    // El mismo desafío sirve para ambos accesos. La prueba queda vinculada al intento institucional.
    public async Task<(LocalAccessChallenge Challenge, string Proof, string Code)?> CreateLoginChallengeAsync(
        Users user, Guid? sourceAttemptId, DateTime now, CancellationToken ct)
    {
        var email = user.Email.Trim();
        if (!new EmailAddressAttribute().IsValid(email) ||
            await ByEmail(email.ToLowerInvariant()).AnyAsync(u => u.Id != user.Id, ct))
            throw new ApiFault(409, "Asigna un correo válido y único a la cuenta.");
        var existing = db.Set<LocalAccessChallenge>().Where(c => c.UserId == user.Id && c.Purpose == "login");
        if (await existing.AnyAsync(c => c.ExpiresAt > now.AddSeconds(CodeLifetimeSeconds - 60), ct))
            return null;
        await existing.ExecuteDeleteAsync(ct);
        var proof = AccessCookies.NewState();
        var code = RandomNumberGenerator.GetInt32(100_000_000).ToString("D8", CultureInfo.InvariantCulture);
        var challenge = new LocalAccessChallenge
        {
            Id = Guid.NewGuid(), UserId = user.Id, Purpose = "login", Email = email,
            ProofHash = LoginProofHash(proof, sourceAttemptId), CodeHash = AccessCookies.Hash(proof + code),
            ExpiresAt = now.AddSeconds(CodeLifetimeSeconds)
        };
        db.Add(challenge);
        events.Add("local_login_code_requested", "success", challenge.Id, user.Id);
        return (challenge, proof, code);
    }

    public async Task SendLoginCodeAsync(HttpContext context, ResearchTransport transport,
        (LocalAccessChallenge Challenge, string Proof, string Code) pending, Guid? sourceAttemptId, CancellationToken ct)
    {
        var (challenge, proof, code) = pending;
        await SendAsync(challenge, "Código de acceso a Investigación",
            $"Tu código es {code}. Vence en 5 minutos y solo se puede usar una vez. Si no lo solicitaste, ignora este correo.", ct);
        var packed = Pack(challenge.Id, proof);
        if (sourceAttemptId is Guid attemptId)
            packed = "general." + LoginProofProtector().Protect(attemptId.ToString("N") + "." + packed);
        context.Response.Cookies.Append(transport.ChallengeCookie, packed, transport.ChallengeOptions(CodeLifetimeSeconds));
    }

    public bool TryReadLoginProof(string? value, out Guid id, out string proof, out Guid? sourceAttemptId)
    {
        sourceAttemptId = null;
        if (value?.StartsWith("general.", StringComparison.Ordinal) != true) return TryUnpack(value, out id, out proof);
        id = default;
        proof = "";
        try
        {
            var unpacked = LoginProofProtector().Unprotect(value[8..]);
            if (unpacked.Length != 130 || unpacked[32] != '.' ||
                !Guid.TryParseExact(unpacked[..32], "N", out var attemptId)) return false;
            sourceAttemptId = attemptId;
            return TryUnpack(unpacked[33..], out id, out proof);
        }
        catch (CryptographicException) { return false; }
    }

    private IDataProtector LoginProofProtector() => protection.CreateProtector("Research.General.LoginChallenge.v1");

    public static byte[] LoginProofHash(string proof, Guid? sourceAttemptId) =>
        AccessCookies.Hash(sourceAttemptId is Guid attemptId ? $"{attemptId:N}:{proof}" : proof);

    public static string Pack(Guid id, string proof) => id.ToString("N") + "." + proof;

    public static bool TryUnpack(string? value, out Guid id, out string proof)
    {
        id = default;
        proof = "";
        if (value is not { Length: 97 } || value[32] != '.' ||
            !Guid.TryParseExact(value[..32], "N", out id) || !AccessCookies.IsHex(value[33..], 64))
            return false;
        proof = value[33..];
        return true;
    }

    public static bool Matches(byte[] expected, string value) =>
        CryptographicOperations.FixedTimeEquals(expected, AccessCookies.Hash(value));
}

[ApiController]
[AllowAnonymous]
[Route("api/v1/session")]
[RequestSizeLimit(8192)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LocalLoginController(AppDbContext db, LocalAccounts accounts, LocalPassword passwords,
    LocalSessions sessions, ICurrentActor actor, AuthEvents events, TimeProvider clock, ResearchTransport transport,
    IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost("local-login")]
    public async Task<IActionResult> Login(LocalLoginRequest request, CancellationToken ct)
    {
        var email = request.Username.Trim().ToLowerInvariant();
        var matches = await accounts.ByEmail(email).AsNoTracking().OrderBy(u => u.Id).Take(2).ToListAsync(ct);
        var user = matches.Count == 1 ? matches[0] : null;
        var snapshot = user is null ? null : await db.Set<LocalCredential>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == user.Id, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var locked = snapshot?.LockedUntil > now;
        var verified = await passwords.VerifyAsync(request.Password, locked ? null : snapshot?.PasswordHash, ct);
        if (locked) return InvalidCredentials();
        if (user is null || snapshot is null) return InvalidCredentials();
        if (!environment.IsDevelopment() && !LocalPassword.IsAllowed(request.Password, false)) verified = false;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await accounts.LockAsync(user.Id, ct);
        var credential = await db.Set<LocalCredential>().FindAsync([user.Id], ct);
        if (credential is null || credential.PasswordHash != snapshot.PasswordHash || credential.LockedUntil > now ||
            !await accounts.ByEmail(email).AnyAsync(u => u.Id == user.Id && u.IsActive && (u.IdentityProvider != LocalAccounts.IdentityProvider ||
                u.ExternalSubject != LocalAccounts.BootstrapSubject), ct))
            return InvalidCredentials();
        if (await accounts.ByEmail(email).AnyAsync(u => u.Id != user.Id, ct)) return InvalidCredentials();

        if (!verified)
        {
            if (credential.LockedUntil is not null) credential.FailedAttempts = 0;
            credential.FailedAttempts++;
            credential.LockedUntil = credential.FailedAttempts >= 8 ? now.AddMinutes(15) : null;
            events.Add("local_login_rejected", "denied", Guid.NewGuid(), user.Id, error: "invalid_credentials");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return InvalidCredentials();
        }
        if (actor.Id is long activeUser && activeUser != user.Id) return SecurityProblems.Result(409, "account_switch_required");
        credential.FailedAttempts = 0;
        credential.LockedUntil = null;

        if (!await accounts.RequiresSecondFactorAsync(user.Id, ct))
        {
            var session = await CreateSessionAsync(user.Id, false, ct);
            await tx.CommitAsync(ct);
            Response.Cookies.Delete(transport.ChallengeCookie, transport.ChallengeOptions(0));
            await LocalSessions.SignInAsync(HttpContext, session);
            return NoContent();
        }

        if (credential.LastCodeAt > now.AddMinutes(-1))
        {
            Response.Headers.RetryAfter = "60";
            return SecurityProblems.Result(429, "rate_limited");
        }

        var pending = await accounts.CreateLoginChallengeAsync(user, null, now, ct);
        if (pending is null)
        {
            Response.Headers.RetryAfter = "60";
            return SecurityProblems.Result(429, "rate_limited");
        }
        credential.LastCodeAt = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await accounts.SendLoginCodeAsync(HttpContext, transport, pending.Value, null, ct);
        return Accepted(new { codeRequired = true });
    }

    [HttpPost("local-login/verify")]
    public async Task<IActionResult> Verify(LocalCodeRequest request, CancellationToken ct)
    {
        if (!accounts.TryReadLoginProof(Request.Cookies[transport.ChallengeCookie], out var id, out var proof, out var sourceAttemptId))
            return InvalidChallenge();

        var snapshot = await FindChallengeAsync(id, "login", ct);
        if (snapshot is null || !CryptographicOperations.FixedTimeEquals(snapshot.ProofHash, LocalAccounts.LoginProofHash(proof, sourceAttemptId)))
            return InvalidChallenge();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await accounts.LockAsync(snapshot.UserId, ct);
        var challenge = await db.Set<LocalAccessChallenge>().FindAsync([id], ct);
        if (challenge is null || challenge.FailedAttempts >= 5 || !await IsValidAsync(challenge, ct))
            return InvalidChallenge();

        if (actor.Id is long activeUser && activeUser != challenge.UserId)
            return SecurityProblems.Result(409, "account_switch_required");
        if (!LocalAccounts.Matches(challenge.CodeHash!, proof + request.Code))
        {
            challenge.FailedAttempts++;
            if (challenge.FailedAttempts == 5) db.Remove(challenge);
            events.Add("local_login_code_rejected", "denied", id, challenge.UserId, error: "invalid_code");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return InvalidChallenge();
        }

        LoginAttempt? attempt = null;
        if (sourceAttemptId is Guid attemptId)
        {
            attempt = await db.Set<LoginAttempt>().AsNoTracking().SingleOrDefaultAsync(a =>
                a.Id == attemptId && a.Status == "succeeded" && a.ResolvedUserId == challenge.UserId, ct);
            if (attempt is null) return InvalidChallenge();
        }
        db.Remove(challenge);
        var session = await CreateSessionAsync(challenge.UserId, true, ct, attempt?.Id);
        await tx.CommitAsync(ct);
        Response.Cookies.Delete(transport.ChallengeCookie, transport.ChallengeOptions(0));
        await LocalSessions.SignInAsync(HttpContext, session);
        return attempt is null ? NoContent() : Ok(new { returnPath = attempt.ReturnPath });
    }

    [HttpPost("local-password")]
    public async Task<IActionResult> SetPassword(LocalPasswordRequest request, CancellationToken ct)
    {
        if (!LocalPassword.IsAllowed(request.Password, environment.IsDevelopment()))
            throw new ApiFault(400, "Usa una contraseña de al menos 15 caracteres, distinta de la contraseña de pruebas.");
        if (!LocalAccounts.TryUnpack(request.Token, out var id, out var proof)) return InvalidChallenge();
        var snapshot = await FindChallengeAsync(id, "password", ct);
        if (snapshot is null || !LocalAccounts.Matches(snapshot.ProofHash, proof) || !await IsValidAsync(snapshot, ct))
            return InvalidChallenge();

        var hash = await passwords.HashAsync(request.Password, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await accounts.LockAsync(snapshot.UserId, ct);
        var challenge = await FindChallengeAsync(id, "password", ct);
        if (challenge is null || !await IsValidAsync(challenge, ct)) return InvalidChallenge();

        await accounts.SavePasswordAsync(challenge.UserId, hash, ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private Task<LocalAccessChallenge?> FindChallengeAsync(Guid id, string purpose, CancellationToken ct) =>
        db.Set<LocalAccessChallenge>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == id && c.Purpose == purpose, ct);

    private async Task<bool> IsValidAsync(LocalAccessChallenge challenge, CancellationToken ct)
    {
        if (challenge.ExpiresAt <= clock.GetUtcNow().UtcDateTime) return false;
        var users = accounts.ByEmail(challenge.Email.ToLowerInvariant());
        return await users.AnyAsync(u => u.Id == challenge.UserId && u.IsActive &&
            (u.IdentityProvider != LocalAccounts.IdentityProvider ||
                u.ExternalSubject != LocalAccounts.BootstrapSubject), ct) &&
            !await users.AnyAsync(u => u.Id != challenge.UserId, ct);
    }

    private async Task<UserSession> CreateSessionAsync(long userId, bool secondFactorVerified, CancellationToken ct, Guid? attemptId = null)
    {
        if (LocalSessions.SessionId(User) is Guid previous)
        {
            var now = clock.GetUtcNow().UtcDateTime;
            await db.Set<UserSession>().Where(s => s.Id == previous && s.UserId == userId && s.RevokedAt == null)
                .ExecuteUpdateAsync(q => q.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.RevokedReason, "replaced"), ct);
        }
        var session = sessions.Create(userId, attemptId);
        session.PasswordAuthenticated = attemptId is null;
        session.SecondFactorVerified = secondFactorVerified;
        events.Add(secondFactorVerified ? "local_login_code_verified" : "local_login_succeeded",
            "success", Guid.NewGuid(), userId, session.Id);
        await db.SaveChangesAsync(ct);
        return session;
    }

    private static IActionResult InvalidCredentials() => SecurityProblems.Result(401, "invalid_credentials");
    private static IActionResult InvalidChallenge() => SecurityProblems.Result(401, "invalid_local_challenge");
}

public sealed record LocalCodeRequest([Required, RegularExpression("^[0-9]{8}$")] string Code);
public sealed record LocalPasswordRequest([Required, StringLength(97)] string Token, [Required, StringLength(256)] string Password);

public sealed record LocalLoginRequest(
    [Required, StringLength(LocalLoginRequest.UsernameLimit)] string Username,
    [Required, StringLength(LocalLoginRequest.PasswordLimit)] string Password)
{
    public const int UsernameLimit = 320;
    public const int PasswordLimit = 256;
}
