using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Authentication;

[ApiController]
[AllowAnonymous]
[Route("api/v1/session")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LoginControlAccessController(LoginControlAccess access, IOptions<LoginControlOptions> settings,
    IOptions<ResearchAccessOptions> local, IDataProtectionProvider protection) : ControllerBase
{
    [HttpGet("options")]
    public IActionResult Options() => Ok(new { localLoginEnabled = true, loginControlEnabled = true });

    [HttpGet("start")]
    public IActionResult Start([FromQuery] string? returnUrl)
    {
        if (!settings.Value.IsConfigured()) return Redirect("/auth/error?reason=general_unconfigured");
        if (!Request.IsHttps) return Redirect("/auth/error?reason=general_https_required");
        var path = returnUrl ?? local.Value.DefaultReturnPath;
        if (Request.Query.Any(x => x.Key != "returnUrl" || x.Value.Count != 1) || !NavigationPaths.IsAllowed(path)) return BadRequest();
        if (User.Identity?.IsAuthenticated == true) return Redirect(path);
        var value = protection.CreateProtector("Research.Return.v1").ToTimeLimitedDataProtector()
            .Protect(path, TimeSpan.FromMinutes(local.Value.ReturnPathLifetimeMinutes));
        Response.Cookies.Append(AccessCookies.Return, value,
            AccessCookies.Options(seconds: local.Value.ReturnPathLifetimeMinutes * 60));
        return Redirect(settings.Value.PortalUrl);
    }
    [HttpGet("logincontrol")]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!settings.Value.IsConfigured()) return Redirect("/auth/error?reason=general_unconfigured");
        if (!Request.IsHttps) return Redirect("/auth/error?reason=general_https_required");
        var q = Request.Query;
        if (q.Any(x => x.Value.Count != 1 || x.Key is not ("ticket" or "code" or "state"))) return Invalid();
        if (q.Count == 1 && AccessCookies.IsHex(q["ticket"], 64))
            return Redirect(await access.BeginAsync(HttpContext, q["ticket"].ToString(), ct));
        if (q.Count != 2 || !AccessCookies.IsHex(q["code"], 64) || !AccessCookies.IsHex(q["state"], 64)) return Invalid();
        var result = await access.CompleteAsync(HttpContext, q["code"].ToString(), q["state"].ToString(), ct);
        if (result is null) return Invalid();
        Response.StatusCode = StatusCodes.Status303SeeOther;
        Response.Headers.Location = result;
        return new EmptyResult();
    }
    private ContentResult Invalid() => new()
    {
        StatusCode = 400, ContentType = "text/html; charset=utf-8",
        Content = "<!doctype html><html lang=\"es\"><meta charset=\"utf-8\"><title>Acceso no válido</title><p>No fue posible completar este acceso.</p><a href=\"/auth/error?reason=invalid_request\">Volver a Investigación</a></html>"
    };
}

public sealed class LoginControlAccess(AppDbContext db, LocalIdentity identities, LocalSessions sessions,
    LoginControlClient central, IOptions<LoginControlOptions> provider, IOptions<ResearchAccessOptions> settings,
    IDataProtectionProvider protection, ICurrentActor actor, AuthEvents events, TimeProvider clock,
    ILogger<LoginControlAccess> logger, LocalAccounts accounts, ResearchTransport transport)
{
    public async Task<string> BeginAsync(HttpContext context, string ticket, CancellationToken ct)
    {
        var previous = context.Request.Cookies.Where(c => c.Key.StartsWith(AccessCookies.AttemptPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(c.Key[AccessCookies.AttemptPrefix.Length..], "N", out _) && AccessCookies.IsHex(c.Value, 64))
            .Select(c => new { Name = c.Key, Id = Guid.ParseExact(c.Key[AccessCookies.AttemptPrefix.Length..], "N") }).Take(33).ToArray();
        if (previous.Length > 32) throw new ApiFault(429, "Demasiados intentos pendientes en este navegador.");
        var now = clock.GetUtcNow().UtcDateTime;
        var state = AccessCookies.NewState();
        string? destination = null;
        var cookie = context.Request.Cookies[AccessCookies.Return];
        if (cookie is not null)
        {
            try { destination = protection.CreateProtector("Research.Return.v1").ToTimeLimitedDataProtector().Unprotect(cookie); }
            catch (System.Security.Cryptography.CryptographicException) { /* Cookie vencida o de otro entorno. */ }
            if (!NavigationPaths.IsAllowed(destination)) destination = null;
        }
        var attempt = new LoginAttempt { Id = Guid.NewGuid(), CorrelationId = Guid.NewGuid(), Status = "pending", StateHash = AccessCookies.Hash(state), CreatedAt = now,
            ExpiresAt = now.AddSeconds(settings.Value.CorrelationLifetimeSeconds), ReturnPath = destination, InitiatingUserId = actor.Id };
        db.Add(attempt);
        events.Add("login_started", "info", attempt.CorrelationId, actor.Id);
        await db.SaveChangesAsync(ct);
        AuthMetrics.AttemptsStarted.Add(1);
        context.Response.Cookies.Append(AccessCookies.Attempt(attempt.Id), state,
            AccessCookies.Options(AccessCookies.AttemptPath, settings.Value.CorrelationLifetimeSeconds));
        // Retirar cookies de intentos que ya no existen o vencieron, sin invalidar otras pestañas.
        var previousIds = previous.Select(c => c.Id).ToArray();
        var live = await db.Set<LoginAttempt>().Where(a => previousIds.Contains(a.Id) && a.ExpiresAt > now).Select(a => a.Id).ToArrayAsync(ct);
        foreach (var item in previous.Where(c => !live.Contains(c.Id)))
            context.Response.Cookies.Delete(item.Name, AccessCookies.Options(AccessCookies.AttemptPath));
        return QueryHelpers.AddQueryString(provider.Value.AuthorizeUrl, new Dictionary<string, string?> { ["ticket"] = ticket, ["state"] = state });
    }

    // null significa solicitud sin correlación. No se consume ni canjea en ese caso.
    public async Task<string?> CompleteAsync(HttpContext context, string code, string state, CancellationToken ct)
    {
        var hash = AccessCookies.Hash(state);
        var now = clock.GetUtcNow().UtcDateTime;
        var attempt = await db.Set<LoginAttempt>().AsNoTracking().SingleOrDefaultAsync(a => a.StateHash == hash, ct);
        if (attempt is null || !context.Request.Cookies.TryGetValue(AccessCookies.Attempt(attempt.Id), out var cookie)
            || !AccessCookies.Matches(cookie, state)) return null;
        if (await db.Set<LoginAttempt>().Where(a => a.Id == attempt.Id && a.Status == "pending" && a.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "exchanging").SetProperty(a => a.ConsumedAt, now), ct) != 1)
            return "/auth/error?reason=invalid_attempt";
        context.Response.Cookies.Delete(AccessCookies.Attempt(attempt.Id), AccessCookies.Options(AccessCookies.AttemptPath));
        try
        {
            var identity = await central.ExchangeAsync(code, ct); // Un único canje, fuera de transacción local.
            for (var retry = 0; ; retry++)
            {
                try
                {
                    await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                    var user = await identities.ResolveAsync(identity, attempt.CorrelationId, ct);
                    if ((actor.Id is long current && current != user.Id)
                        || (attempt.InitiatingUserId is long original && original != user.Id))
                        throw new AccessRejected("account_switch_required");
                    // CAS: logout y callback compiten sobre la misma fila, antes de crear sesión.
                    var changed = await db.Set<LoginAttempt>().Where(a => a.Id == attempt.Id && a.Status == "exchanging")
                        .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "succeeded").SetProperty(a => a.CompletedAt, clock.GetUtcNow().UtcDateTime)
                            .SetProperty(a => a.ResolvedUserId, user.Id), ct);
                    if (changed != 1) throw new AccessRejected("invalid_attempt");
                    if (await accounts.RequiresSecondFactorAsync(user.Id, ct))
                    {
                        await accounts.LockAsync(user.Id, ct);
                        var pending = await accounts.CreateLoginChallengeAsync(user, attempt.Id, clock.GetUtcNow().UtcDateTime, ct);
                        if (pending is null) throw new AccessRejected("verification_rate_limited");
                        await db.SaveChangesAsync(ct);
                        await tx.CommitAsync(ct);
                        context.Response.Cookies.Delete(AccessCookies.Return, AccessCookies.Options());
                        try { await accounts.SendLoginCodeAsync(context, transport, pending.Value, attempt.Id, ct); }
                        catch (ApiFault) { return "/auth/error?reason=verification_delivery_failed"; }
                        return "/auth/login?verificar=1";
                    }
                    if (LocalSessions.SessionId(context.User) is Guid previous)
                    {
                        var replaced = await db.Set<UserSession>().SingleOrDefaultAsync(s => s.Id == previous && s.UserId == user.Id && s.RevokedAt == null, ct);
                        if (replaced is not null)
                        {
                            replaced.RevokedAt = clock.GetUtcNow().UtcDateTime; replaced.RevokedReason = "replaced";
                            events.Add("session_revoked", "success", attempt.CorrelationId, user.Id, previous);
                        }
                    }
                    var session = sessions.Create(user.Id, attempt.Id);
                    events.Add("session_created", "success", attempt.CorrelationId, user.Id, session.Id);
                    var hasRole = await db.UsersRoles.AnyAsync(r => r.UserId == user.Id && r.IsActive && r.DeletedAt == null
                        && r.Role.IsActive && r.Role.DeletedAt == null, ct);
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                    AuthMetrics.SessionsCreated.Add(1);
                    await LocalSessions.SignInAsync(context, session);
                    context.Response.Cookies.Delete(AccessCookies.Return, AccessCookies.Options());
                    return hasRole ? (attempt.ReturnPath ?? settings.Value.DefaultReturnPath) : "/auth/pending";
                }
                catch (Exception e) when (retry == 0 && IsRetryable(e))
                { db.ChangeTracker.Clear(); /* Solo reintento LOCAL; nunca repetir el POST de canje. */ }
            }
        }
        catch (AccessRejected e)
        {
            if (e.Reason == "integration_error") logger.LogError("Revisar configuración/contrato de LoginControl ({CorrelationId}).", attempt.CorrelationId);
            await FailAsync(attempt.Id, attempt.CorrelationId, e.Reason, ct);
            return "/auth/error?reason=" + e.Reason;
        }
        catch (ApiFault)
        {
            await FailAsync(attempt.Id, attempt.CorrelationId, "verification_email_invalid", ct);
            return "/auth/error?reason=verification_email_invalid";
        }
        catch (Exception e) when (DatabaseErrors.IsDatabase(e) || e is OperationCanceledException)
        {
            logger.LogWarning("No se pudo completar el acceso local ({ErrorType}, {CorrelationId}).", e.GetType().Name, attempt.CorrelationId);
            await FailAsync(attempt.Id, attempt.CorrelationId, "provider_unavailable", CancellationToken.None);
            return "/auth/error?reason=provider_unavailable";
        }
    }
    private static bool IsRetryable(Exception e)
    {
        var pg = DatabaseErrors.Postgres(e);
        return pg?.SqlState is "40001" or "40P01" || (pg?.SqlState == "23505"
            && pg.ConstraintName == "users_identity_provider_external_subject_key");
    }
    private async Task FailAsync(Guid id, Guid correlation, string reason, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var now = clock.GetUtcNow().UtcDateTime;
            if (await db.Set<LoginAttempt>().Where(a => a.Id == id && a.Status == "exchanging")
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.CompletedAt, now)
                    .SetProperty(a => a.FailureCode, reason), ct) > 0)
            {
                events.Add(reason == "identity_conflict" ? "identity_conflict" : "login_rejected", "failure", correlation, error: reason);
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        catch (Exception e) when (DatabaseErrors.IsDatabase(e) || e is OperationCanceledException)
        { logger.LogWarning("No se pudo registrar el rechazo ({ErrorType}, {CorrelationId}).", e.GetType().Name, correlation); }
    }
}
