using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Json;
using TecNM.Research.Data;
using TecNM.Research.Features.Authentication;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace TecNM.Research.Tests;

public sealed class TestClock : TimeProvider
{
    private DateTimeOffset now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => now;
    public void Reset() => now = DateTimeOffset.UtcNow;
    public void Advance(TimeSpan span) => now += span;
}
public sealed class FakeLoginControl : HttpMessageHandler
{
    public CentralUser User { get; set; } = null!;
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public string? Raw { get; set; }
    public int Calls;
    public int DelayMs { get; set; }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref Calls);
        Assert.Equal("https://logincontrol.test/api/modules/exchange", request.RequestUri!.ToString());
        Assert.Equal("Bearer " + new string('a', 64), request.Headers.Authorization!.ToString());
        var input = await request.Content!.ReadFromJsonAsync<ExchangeInput>(ct);
        Assert.Equal(Guid.Parse("22222222-2222-4222-8222-222222222222"), input!.ModuleId);
        if (DelayMs > 0) await Task.Delay(DelayMs, ct);
        return new HttpResponseMessage(Status) { Content = Raw is null ? JsonContent.Create(new { user = User }) : new StringContent(Raw) };
    }
    private sealed record ExchangeInput(Guid ModuleId, string Code);
}
public sealed class AuthTestApp : WebApplicationFactory<Program>
{
    public bool ProvideLoginControlSettings { get; init; } = true;
    public string TestEnvironment { get; init; } = "Development";
    public CapturedMail DefaultMail { get; } = new();
    public IResearchAuthMail? Mail { get; init; }
    public bool EnableStatusChanges { get; set; }
    public bool DisableRateLimit { get; set; } = true;
    public readonly TestClock Clock = new();
    public readonly FakeLoginControl Central = new();
    public const string Origin = "https://research.test";
    public string Connection => Environment.GetEnvironmentVariable("RESEARCH_TEST_DATABASE")
        ?? throw new InvalidOperationException("RESEARCH_TEST_DATABASE debe apuntar a una base aislada terminada en _isolated.");
    private readonly string keys = Path.Combine(Path.GetTempPath(), "research-auth-tests-keys-" + Guid.NewGuid());
    public AuthTestApp()
    {
        var parsed = new Npgsql.NpgsqlConnectionStringBuilder(Connection);
        if (parsed.Database?.EndsWith("_isolated", StringComparison.Ordinal) != true)
            throw new InvalidOperationException("Base de pruebas no aislada.");
        // Minimal hosting lee estas dos opciones antes de los callbacks de WebApplicationFactory.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", Connection);
        Environment.SetEnvironmentVariable("ResearchAccess__DataProtectionKeysPath", keys);
    }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = new Npgsql.NpgsqlConnectionStringBuilder(Connection);
        if (connection.Database?.EndsWith("_isolated", StringComparison.Ordinal) != true)
            throw new InvalidOperationException("Las pruebas rechazan bases que no terminen en _isolated.");
        builder.UseEnvironment(TestEnvironment);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = Connection, ["AllowedHosts"] = "*",
            ["ResearchMail:Host"] = "smtp.example.invalid", ["ResearchMail:From"] = "research@example.invalid",
            ["ResearchWorkflow:EnableStatusChanges"] = EnableStatusChanges.ToString(),
            ["LoginControl:PortalUrl"] = ProvideLoginControlSettings ? "https://logincontrol.test/" : "",
            ["LoginControl:AuthorizeUrl"] = "https://logincontrol.test/api/modules/authorize",
            ["LoginControl:ExchangeUrl"] = "https://logincontrol.test/api/modules/exchange",
            ["LoginControl:ModuleId"] = "22222222-2222-4222-8222-222222222222", ["LoginControl:ApiKey"] = new string('a',64),
            ["ResearchAccess:PublicOrigin"] = Origin, ["ResearchAccess:DataProtectionKeysPath"] = keys
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IResearchAuthMail>();
            services.AddSingleton<IResearchAuthMail>(Mail ?? DefaultMail);
            services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient<LoginControlClient>().ConfigurePrimaryHttpMessageHandler(() => Central);
            // Los límites se verifican en pruebas específicas; evitar interferencia entre casos funcionales.
            if (DisableRateLimit) services.Configure<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>(o => o.GlobalLimiter = null);
        });
    }
    public void Reset()
    {
        Clock.Reset(); Central.Calls = 0; Central.Status = HttpStatusCode.OK; Central.Raw = null; Central.DelayMs = 0;
        var id = Guid.NewGuid(); Central.User = new(id, "Ana", "Prueba", null, null, $"{id:N}@monclova.tecnm.mx");
    }
    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(Origin), AllowAutoRedirect = false, HandleCookies = true });
    public async Task<T> Database<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope(); return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

public sealed class CapturedMail : IResearchAuthMail
{
    public string Recipient { get; private set; } = "";
    public string Body { get; private set; } = "";
    public Task SendAsync(string recipient, string subject, string message, CancellationToken ct)
    {
        Recipient = recipient;
        Body = message;
        return Task.CompletedTask;
    }
}
