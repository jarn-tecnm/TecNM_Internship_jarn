using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Authentication;

public sealed class AuthenticationCleanup(IServiceScopeFactory scopes, IOptions<AuthenticationRetentionOptions> settings,
    IOptions<LoginControlOptions> central, DevelopmentLoginSettings development, IOptions<LocalLoginOptions> localLogin,
    TimeProvider clock, ILogger<AuthenticationCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.Value.CleanupIntervalMinutes), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!central.Value.Enabled && !development.Enabled && !localLogin.Value.Enabled) continue;
            try { await CleanAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { logger.LogWarning("Limpieza de autenticación pendiente ({ErrorType}).", e.GetType().Name); }
        }
    }
    public async Task CleanAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var o = settings.Value; var now = clock.GetUtcNow().UtcDateTime;
        AuthMetrics.SampleActiveSessions(await db.Set<UserSession>().LongCountAsync(s => s.RevokedAt == null
            && s.AbsoluteExpiresAt > now && s.IdleExpiresAt > now && db.Users.Any(u => u.Id == s.UserId && u.IsActive && u.DeletedAt == null), ct));
        if (localLogin.Value.Enabled)
        {
            var tokens = db.Set<TecNM.Research.Entities.LocalAccessChallenge>();
            var ids = await tokens.Where(c => c.ExpiresAt <= now).OrderBy(c => c.ExpiresAt).Select(c => c.Id).Take(500).ToArrayAsync(ct);
            await tokens.Where(c => ids.Contains(c.Id)).ExecuteDeleteAsync(ct);
        }
        var expired = await db.Set<LoginAttempt>().Where(a => a.ExpiresAt <= now && (a.Status == "pending" || a.Status == "exchanging"))
            .OrderBy(a => a.ExpiresAt).Select(a => a.Id).Take(500).ToArrayAsync(ct);
        await db.Set<LoginAttempt>().Where(a => expired.Contains(a.Id) && (a.Status == "pending" || a.Status == "exchanging"))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.CompletedAt, now)
                .SetProperty(a => a.FailureCode, "attempt_expired"), ct);
        var sessionCutoff = now.AddDays(-o.ClosedSessionRetentionDays);
        var sessions = await db.Set<UserSession>().Where(s => s.RevokedAt < sessionCutoff
            || (s.RevokedAt == null && (s.AbsoluteExpiresAt < sessionCutoff || s.IdleExpiresAt < sessionCutoff)))
            .OrderBy(s => s.CreatedAt).Select(s => s.Id).Take(500).ToArrayAsync(ct);
        await db.Set<UserSession>().Where(s => sessions.Contains(s.Id)).ExecuteDeleteAsync(ct);
        var attemptsCutoff = now.AddHours(-o.UnreferencedAttemptRetentionHours);
        var attempts = await db.Set<LoginAttempt>().Where(a => a.CompletedAt < attemptsCutoff
            && (a.Status == "failed" || a.Status == "succeeded") && !db.Set<UserSession>().Any(s => s.SourceAttemptId == a.Id))
            .OrderBy(a => a.CompletedAt).Select(a => a.Id).Take(500).ToArrayAsync(ct);
        await db.Set<LoginAttempt>().Where(a => attempts.Contains(a.Id) && !db.Set<UserSession>().Any(s => s.SourceAttemptId == a.Id)).ExecuteDeleteAsync(ct);
        var eventsCutoff = now.AddDays(-o.SecurityEventRetentionDays);
        var events = await db.Set<AuthEvent>().Where(e => e.OccurredAt < eventsCutoff).OrderBy(e => e.OccurredAt).Select(e => e.Id).Take(500).ToArrayAsync(ct);
        await db.Set<AuthEvent>().Where(e => events.Contains(e.Id)).ExecuteDeleteAsync(ct);
    }
}
