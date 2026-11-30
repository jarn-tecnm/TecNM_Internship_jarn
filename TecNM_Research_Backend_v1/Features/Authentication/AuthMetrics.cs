using System.Diagnostics.Metrics;

namespace TecNM.Research.Features.Authentication;

public static class AuthMetrics
{
    public static readonly Meter Meter = new("TecNM.Research.Authentication", "1.0");
    public static readonly Counter<long> AttemptsStarted = Meter.CreateCounter<long>("research.auth.attempts_started");
    public static readonly Counter<long> SessionsCreated = Meter.CreateCounter<long>("research.auth.sessions_created");
    public static readonly Counter<long> RateLimited = Meter.CreateCounter<long>("research.auth.rate_limited");
    public static readonly Histogram<double> ExchangeDuration = Meter.CreateHistogram<double>("research.auth.exchange_duration", "ms");
    private static long activeSessions;
    private static readonly ObservableGauge<long> ActiveGauge = Meter.CreateObservableGauge("research.auth.active_sessions", () => Interlocked.Read(ref activeSessions));
    public static void SampleActiveSessions(long count) => Interlocked.Exchange(ref activeSessions, count);
}
