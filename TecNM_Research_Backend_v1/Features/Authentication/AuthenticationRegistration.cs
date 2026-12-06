using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Threading.RateLimiting;
using TecNM.Research.Common;
using TecNM.Research.Data;

namespace TecNM.Research.Features.Authentication;

public static class AuthenticationRegistration
{
    public static IServiceCollection AddAuthenticationModule(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddOptions<ResearchAccessOptions>().Bind(configuration.GetSection("ResearchAccess"));
        services.AddOptions<LoginControlOptions>().Bind(configuration.GetSection("LoginControl")).ValidateOnStart();
        services.AddSingleton<IValidateOptions<LoginControlOptions>, AuthenticationOptionsValidator>();
        services.AddOptions<AuthenticationRetentionOptions>().Bind(configuration.GetSection("AuthenticationRetention"))
            .Validate(o => o.CleanupIntervalMinutes is >= 1 and <= 1440 && o.UnreferencedAttemptRetentionHours > 0
                && o.ClosedSessionRetentionDays > 0 && o.SecurityEventRetentionDays > 0, "Retención de autenticación inválida.").ValidateOnStart();
        var local = configuration.GetSection("ResearchAccess").Get<ResearchAccessOptions>() ?? new();
        var keys = local.DataProtectionKeysPath;
        if (!environment.IsDevelopment() && string.IsNullOrWhiteSpace(keys))
            throw new InvalidOperationException("Configura ResearchAccess:DataProtectionKeysPath para persistir las claves de cookies.");
        var protection = services.AddDataProtection().SetApplicationName("TecNM.Research");
        if (!string.IsNullOrWhiteSpace(keys)) protection.PersistKeysToFileSystem(new DirectoryInfo(keys));
        var development = new DevelopmentLoginSettings(environment);
        var transport = new ResearchTransport(environment, Options.Create(local));
        services.AddSingleton(development);
        services.AddSingleton(transport);
        services.AddOptions<ResearchMailOptions>().Bind(configuration.GetSection("ResearchMail"));
        services.AddOptions<LocalLoginOptions>().Bind(configuration.GetSection("ResearchLocalLogin"))
            .Validate(o => !o.Enabled || (!development.Enabled &&
                (configuration.GetSection("ResearchMail").Get<ResearchMailOptions>()?.IsConfigured() ?? false)),
                "ResearchLocalLogin requiere configurar ResearchMail y deshabilitar ResearchTestLogin.")
            .ValidateOnStart();
        services.AddSingleton<LocalPassword>();
        services.AddScoped<LocalAccounts>();
        services.AddScoped<IResearchAuthMail, ResearchAuthMail>();
        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
        services.AddScoped<AuthEvents>();
        services.AddScoped<LocalIdentity>();
        services.AddScoped<LocalSessions>();
        services.AddScoped<LoginControlAccess>();
        services.AddScoped<ResearchAccessProfile>();
        services.AddScoped<IAuthorizationHandler, ResearchAuthorizationHandler>();
        services.AddScoped<ResearchCookieEvents>();
        services.AddScoped<ResearchCsrfFilter>();
        services.Configure<MvcOptions>(o => { o.Filters.AddService<ResearchCsrfFilter>(); o.Filters.Add<SecurityProblemFilter>(); });
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF-TOKEN";
            o.Cookie.Name = transport.CsrfCookie;
            o.Cookie.HttpOnly = true; o.Cookie.SecurePolicy = transport.SecurePolicy;
            o.Cookie.SameSite = SameSiteMode.Lax; o.Cookie.Path = "/";
        });
        services.AddAuthentication(AccessCookies.Scheme).AddCookie(AccessCookies.Scheme, o =>
        {
            o.Cookie.Name = transport.SessionCookie; o.Cookie.Path = "/"; o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = transport.SecurePolicy; o.Cookie.SameSite = SameSiteMode.Lax;
            o.SlidingExpiration = false; o.ExpireTimeSpan = TimeSpan.FromMinutes(local.LocalSessionAbsoluteMinutes);
            o.EventsType = typeof(ResearchCookieEvents);
        });
        services.AddAuthorization(o =>
        {
            o.FallbackPolicy = new AuthorizationPolicyBuilder(AccessCookies.Scheme).RequireAuthenticatedUser().Build();
            o.AddPolicy(ResearchPolicies.Administrator, p => p.RequireAuthenticatedUser().AddRequirements(new ResearchRequirement()));
            o.AddPolicy(ResearchPolicies.Member, p => p.RequireAuthenticatedUser().AddRequirements(new ResearchRequirement(Member: true)));
            o.AddPolicy(ResearchPolicies.Upload, p => p.RequireAuthenticatedUser().AddRequirements(new ResearchRequirement(true)));
        });
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ResearchAuthorizationResults>();
        services.AddHttpClient<LoginControlClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        services.AddHostedService<AuthenticationCleanup>();
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            o.OnRejected = async (context, ct) =>
            {
                AuthMetrics.RateLimited.Add(1);
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await SecurityProblems.WriteAsync(context.HttpContext, 429, "rate_limited", ct);
            };
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (!context.Request.Path.StartsWithSegments("/api/v1/session")) return RateLimitPartition.GetNoLimiter("other");
                var key = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var info = context.Request.Path.Value?.EndsWith("/me") == true || context.Request.Path.Value?.EndsWith("/csrf") == true;
                var stage = context.Request.Query.ContainsKey("ticket") ? "ticket" : context.Request.Query.ContainsKey("code") ? "code" : context.Request.Path.Value;
                return RateLimitPartition.GetFixedWindowLimiter((info ? "info:" : stage + ":") + key,
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = info ? 120 : 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
            });
        });
        return services;
    }
}

public sealed class ResearchCookieEvents(LocalSessions sessions) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var session = context.Principal is null ? null : await sessions.ValidateAsync(context.Principal, context.HttpContext.RequestAborted);
        if (session is null) { context.RejectPrincipal(); context.Response.Cookies.Delete(context.Options.Cookie.Name!, context.Options.Cookie.Build(context.HttpContext)); }
        else context.HttpContext.Items[typeof(UserSession)] = session;
    }
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
        => SecurityProblems.WriteAsync(context.HttpContext, 401, "authentication_required", context.HttpContext.RequestAborted);
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
        => SecurityProblems.WriteAsync(context.HttpContext, 403, "permission_denied", context.HttpContext.RequestAborted);
}
public sealed class ResearchCsrfFilter(IAntiforgery antiforgery, IOptions<ResearchAccessOptions> settings) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)) return;
        var origin = request.Headers.Origin.ToString();
        var validOrigin = Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/"
            && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.UserInfo)
            && string.Equals(uri.GetLeftPart(UriPartial.Authority), settings.Value.PublicOrigin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
        if (!validOrigin) { context.Result = SecurityProblems.Result(403, "csrf_invalid"); return; }
        try { await antiforgery.ValidateRequestAsync(context.HttpContext); }
        catch (AntiforgeryValidationException) { context.Result = SecurityProblems.Result(403, "csrf_invalid"); }
    }
}
public static class SecurityProblems
{
    public static void Enrich(ProblemDetails problem, HttpContext context)
    {
        problem.Extensions.TryAdd("traceId", context.TraceIdentifier);
        problem.Extensions.TryAdd("code", problem.Status switch
        { 400 => "invalid_request", 401 => "authentication_required", 403 => "permission_denied",
          404 => "not_found", 409 => "conflict", 413 => "payload_too_large", 503 => "service_unavailable", _ => "request_failed" });
    }
    public static ObjectResult Result(int status, string code)
    {
        var problem = new ProblemDetails { Status = status, Title = code switch
        {
            "authentication_required" => "Se requiere una sesión válida de Investigación.",
            "permission_denied" => "No tienes permiso para esta operación.",
            "invalid_credentials" => "Usuario o contraseña incorrectos.",
            "invalid_local_challenge" => "El código o enlace es incorrecto, venció o ya fue utilizado.",
            "account_switch_required" => "Cierra la sesión actual antes de cambiar de cuenta.",
            "local_account_disabled" => "La cuenta de pruebas no está habilitada.",
            "administrator_role_unavailable" => "Falta un rol administrator activo en la base de Investigación.",
            "csrf_invalid" => "La comprobación de seguridad de la solicitud no es válida.",
            "rate_limited" => "Demasiadas solicitudes. Inténtalo nuevamente en un minuto.",
            _ => "El servicio no está disponible temporalmente."
        } };
        problem.Extensions["code"] = code;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
    public static async Task WriteAsync(HttpContext context, int status, string code, CancellationToken ct)
    {
        var result = Result(status, code);
        var problem = (ProblemDetails)result.Value!;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = status;
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.WriteAsJsonAsync(problem, options: (System.Text.Json.JsonSerializerOptions?)null, contentType: "application/problem+json", cancellationToken: ct);
    }
}
public sealed class ResearchAuthorizationResults(IServiceScopeFactory scopes, ILogger<ResearchAuthorizationResults> logger)
    : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler fallback = new();
    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
    {
        if (result.Forbidden)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var events = scope.ServiceProvider.GetRequiredService<AuthEvents>();
                long? userId = long.TryParse(context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : null;
                events.Add("permission_denied", "denied", Guid.NewGuid(), userId, LocalSessions.SessionId(context.User));
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().SaveChangesAsync(context.RequestAborted);
            }
            catch (Exception e) { logger.LogWarning("No se pudo registrar rechazo de permiso ({ErrorType}).", e.GetType().Name); }
        }
        await fallback.HandleAsync(next, context, policy, result);
    }
}

public sealed class SecurityProblemFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: ProblemDetails problem }) SecurityProblems.Enrich(problem, context.HttpContext);
    }
    public void OnResultExecuted(ResultExecutedContext context) { }
}
