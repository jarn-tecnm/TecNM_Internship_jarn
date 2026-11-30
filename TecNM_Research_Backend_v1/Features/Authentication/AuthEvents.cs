using TecNM.Research.Data;

namespace TecNM.Research.Features.Authentication;

public sealed class AuthEvents(AppDbContext db, TimeProvider clock)
{
    public void Add(string type, string result, Guid correlation, long? user = null, Guid? session = null, string? error = null)
        => db.Set<AuthEvent>().Add(new() { EventType = type, Result = result, CorrelationId = correlation,
            UserId = user, SessionId = session, ErrorCode = error, OccurredAt = clock.GetUtcNow().UtcDateTime });
}
