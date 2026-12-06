using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Authentication;

public sealed class LocalSessions(AppDbContext db, TimeProvider clock, IOptions<ResearchAccessOptions> settings,
    IOptions<LoginControlOptions> central, DevelopmentLoginSettings development, AuthEvents events, IHttpContextAccessor http,
    IOptions<LocalLoginOptions> localLogin, LocalAccounts accounts, ResearchTransport transport)
{
    public static Guid? SessionId(ClaimsPrincipal user) => Guid.TryParse(user.FindFirstValue("session_id"), out var id) ? id : null;
    public async Task<UserSession?> ValidateAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        if ((!central.Value.Enabled && !development.Enabled && !localLogin.Value.Enabled) || SessionId(user) is not Guid sid
            || !long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var session = await db.Set<UserSession>().AsNoTracking().SingleOrDefaultAsync(s => s.Id == sid && s.UserId == uid, ct);
        if (session is null || session.RevokedAt != null) return null;
        var testSession = session.SourceAttemptId is null && !session.PasswordAuthenticated;
        var methodEnabled = session.PasswordAuthenticated ? localLogin.Value.Enabled
            : testSession ? development.Enabled : central.Value.Enabled;
        if (!methodEnabled) return null;
        var temporaryAllowed = http.HttpContext is { } context && development.AllowsUserAccounts(context, central.Value);
        var active = await db.Users.AnyAsync(u => u.Id == uid && u.IsActive && u.DeletedAt == null &&
            (!session.PasswordAuthenticated || db.Set<TecNM.Research.Entities.LocalCredential>().Any(c => c.Id == uid)) &&
            (!testSession || (u.IdentityProvider == DevelopmentLoginSettings.IdentityProvider &&
                u.ExternalSubject == DevelopmentLoginSettings.BootstrapSubject) ||
                (temporaryAllowed && !u.UsersRoles.Any(r => r.IsActive && r.DeletedAt == null &&
                    r.Role.IsActive && r.Role.DeletedAt == null && r.Role.Code == "administrator"))), ct);
        var needsSecondFactor = localLogin.Value.Enabled && !session.SecondFactorVerified &&
            await accounts.RequiresSecondFactorAsync(uid, ct);
        if (!active || needsSecondFactor || session.AbsoluteExpiresAt <= now || session.IdleExpiresAt <= now)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (await db.Set<UserSession>().Where(s => s.Id == sid && s.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now)
                    .SetProperty(x => x.RevokedReason, !active ? "local_account_disabled" :
                        needsSecondFactor ? "second_factor_required" : "expired"), ct) > 0)
            {
                events.Add(active && !needsSecondFactor ? "session_expired" : "session_revoked", "info", Guid.NewGuid(), uid, sid);
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
            return null;
        }
        if ((now - session.LastSeenAt).TotalSeconds >= settings.Value.ActivityWriteIntervalSeconds)
        {
            var next = new[] { now.AddMinutes(settings.Value.LocalSessionIdleMinutes), session.AbsoluteExpiresAt }.Min();
            var changed = await db.Set<UserSession>().Where(s => s.Id == sid && s.RevokedAt == null
                && s.IdleExpiresAt > now && s.AbsoluteExpiresAt > now && s.LastSeenAt <= session.LastSeenAt)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSeenAt, now).SetProperty(x => x.IdleExpiresAt, next), ct);
            if (changed > 0) { session.LastSeenAt = now; session.IdleExpiresAt = next; }
            // Otro nodo puede haber revocado entre lectura y actualización.
            if (!await db.Set<UserSession>().AnyAsync(s => s.Id == sid && s.RevokedAt == null
                && s.IdleExpiresAt > now && s.AbsoluteExpiresAt > now, ct)) return null;
        }
        return session;
    }
    public UserSession Create(long userId, Guid? attemptId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var session = new UserSession { Id = Guid.NewGuid(), UserId = userId, SourceAttemptId = attemptId, CreatedAt = now, LastSeenAt = now,
            AbsoluteExpiresAt = now.AddMinutes(settings.Value.LocalSessionAbsoluteMinutes),
            IdleExpiresAt = now.AddMinutes(settings.Value.LocalSessionIdleMinutes) };
        db.Set<UserSession>().Add(session);
        return session;
    }
    public static Task SignInAsync(HttpContext context, UserSession session)
    {
        var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, session.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new("session_id", session.Id.ToString("D"))], AccessCookies.Scheme);
        return context.SignInAsync(AccessCookies.Scheme, new ClaimsPrincipal(identity), new AuthenticationProperties
        { IsPersistent = false, AllowRefresh = false, ExpiresUtc = new DateTimeOffset(session.AbsoluteExpiresAt, TimeSpan.Zero) });
    }

    public async Task LogoutAsync(HttpContext context, bool all, CancellationToken ct)
    {
        // Leer un ticket protegido aunque esté vencido permite revocar su fila sin aceptar credenciales del cuerpo.
        var cookie = context.Request.Cookies[transport.SessionCookie];
        var cookieOptions = context.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(AccessCookies.Scheme);
        var ticket = cookie is null ? null : cookieOptions.TicketDataFormat.Unprotect(cookie);
        var sid = ticket is null ? null : SessionId(ticket.Principal);
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (localLogin.Value.Enabled && LocalAccounts.TryUnpack(context.Request.Cookies[transport.ChallengeCookie], out var challengeId, out var proof))
        {
            var proofHash = AccessCookies.Hash(proof);
            await db.Set<TecNM.Research.Entities.LocalAccessChallenge>().Where(c => c.Id == challengeId &&
                c.Purpose == "login" && c.ProofHash == proofHash).ExecuteDeleteAsync(ct);
        }

        var ids = new List<Guid>();
        foreach (var pair in context.Request.Cookies.Where(c => c.Key.StartsWith(AccessCookies.AttemptPrefix, StringComparison.Ordinal)))
        {
            if (!Guid.TryParseExact(pair.Key[AccessCookies.AttemptPrefix.Length..], "N", out var id)
                || !AccessCookies.IsHex(pair.Value, 64)) continue;
            var hash = AccessCookies.Hash(pair.Value);
            // UPDATE sin cambiar el estado obtiene el mismo lock que usa el callback antes de confirmar.
            var query = db.Set<LoginAttempt>().Where(a => a.Id == id && a.StateHash == hash);
            if (await query.ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, a => a.Status), ct) == 0) continue;
            ids.Add(id);
            await query.Where(a => a.Status == "pending" || a.Status == "exchanging")
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.CompletedAt, now)
                    .SetProperty(a => a.FailureCode, "logout"), ct);
        }
        var uid = all && long.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? (long?)userId : null;
        if (uid.HasValue)
            await db.Set<LoginAttempt>().Where(a => a.InitiatingUserId == uid && (a.Status == "pending" || a.Status == "exchanging"))
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.CompletedAt, now)
                    .SetProperty(a => a.FailureCode, "logout_all"), ct);
        var sessions = await db.Set<UserSession>().Where(s => s.RevokedAt == null
            && ((uid != null && s.UserId == uid) || s.Id == sid || (s.SourceAttemptId.HasValue && ids.Contains(s.SourceAttemptId.Value)))).ToListAsync(ct);
        foreach (var session in sessions)
        {
            session.RevokedAt = now; session.RevokedReason = all ? "logout_all" : "logout";
            events.Add("session_revoked", "success", Guid.NewGuid(), session.UserId, session.Id);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await context.SignOutAsync(AccessCookies.Scheme);
        context.Response.Cookies.Delete(AccessCookies.Return, AccessCookies.Options());
        context.Response.Cookies.Delete(transport.ChallengeCookie, transport.ChallengeOptions(0));
        foreach (var name in context.Request.Cookies.Keys.Where(x => x.StartsWith(AccessCookies.AttemptPrefix, StringComparison.Ordinal)))
            context.Response.Cookies.Delete(name, AccessCookies.Options(AccessCookies.AttemptPath));
    }
}

[ApiController]
[Route("api/v1/session")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LocalSessionsController(AppDbContext db, ResearchAccessProfile profile, ICurrentActor actor,
    LocalSessions sessions, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public IActionResult Csrf() => Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var session = HttpContext.Items[typeof(UserSession)] as UserSession
            ?? await sessions.ValidateAsync(User, ct);
        if (session is null || actor.Id is not long uid) return Unauthorized();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == uid, ct);
        var access = await profile.GetAsync(ct);
        var roleNames = await db.CRoles.Where(r => access.Roles.Contains(r.Code))
            .OrderBy(r => r.Name).Select(r => r.Name).ToArrayAsync(ct);
        return Ok(new { user = new { user.Id, user.GivenName, user.FamilyName, user.Email,
            roles = access.Roles, roleNames, permissions = access.Permissions },
            session = new { expiresAt = session.AbsoluteExpiresAt, idleExpiresAt = session.IdleExpiresAt },
            accessStatus = access.Roles.Length > 0 ? "ready" : "pending_permissions" });
    }
    [HttpPost("logout"), AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken ct) { await sessions.LogoutAsync(HttpContext, false, ct); return NoContent(); }
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken ct) { await sessions.LogoutAsync(HttpContext, true, ct); return NoContent(); }
}
