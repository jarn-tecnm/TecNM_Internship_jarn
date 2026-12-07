using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using Swashbuckle.AspNetCore.SwaggerUI;

// Common
using TecNM.Research.Common;
using TecNM.Research.Data;

// Features
using TecNM.Research.Features.Authentication;
using TecNM.Research.Features.Calls;
using TecNM.Research.Features.Documents;

//
var operatorCommand = args.Length == 2 && args[0] is "--create-local-admin" or "--set-local-password";
var builder = WebApplication.CreateBuilder(operatorCommand ? [] : args);
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);
builder.Services.AddControllers();
builder.Services.AddResearchSharedServices();
builder.Services.AddAuthenticationModule(builder.Configuration, builder.Environment);
builder.Services.AddCallsModule();
builder.Services.AddDocumentsModule();
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 32 * 1024 * 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 32 * 1024 * 1024);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    var trusted = builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [];
    // Listas vacías no deben equivaler a confiar en todos los emisores de X-Forwarded-*.
    o.ForwardedHeaders = trusted.Length > 0 ? ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto : ForwardedHeaders.None;
    o.KnownProxies.Clear(); o.KnownIPNetworks.Clear();
    foreach (var address in trusted)
    {
        if (!IPAddress.TryParse(address, out var ip)) throw new InvalidOperationException("ReverseProxy:KnownProxies inválido.");
        o.KnownProxies.Add(ip);
    }
});
var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (origins.Any(x => !Uri.TryCreate(x, UriKind.Absolute, out var uri) || uri.Scheme != "https"
    || uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0))
    throw new InvalidOperationException("Cors:AllowedOrigins requiere orígenes HTTPS exactos.");
builder.Services.AddCors(o => o.AddPolicy("ResearchFrontend", p =>
{
    if (origins.Length > 0) p.WithOrigins(origins.Select(x => x.TrimEnd('/')).ToArray()).AllowCredentials().AllowAnyMethod().AllowAnyHeader();
}));
if (builder.Environment.IsDevelopment()) { builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(); }

var app = builder.Build();
if (operatorCommand)
{
    await LocalAccessOperator.RunAsync(app, args[0], args[1]);
    return;
}

var transport = app.Services.GetRequiredService<ResearchTransport>();
app.UseForwardedHeaders();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.Use(async (context, next) =>
{
    if (!context.Request.IsHttps && !transport.Allows(context) && !context.Request.Path.StartsWithSegments("/api/health"))
    { await SecurityProblems.WriteAsync(context, 400, "https_required", context.RequestAborted); return; }
    await next();
});
if (!transport.LocalHttp) app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("ResearchFrontend");
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'none'";
    }
    await next();
});
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocExpansion(DocExpansion.None));
}
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/api/v1/health/live", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/api/health/ready", Ready).AllowAnonymous();
app.MapGet("/api/v1/health/ready", Ready).AllowAnonymous();
app.MapControllers();
app.Run();

static async Task<IResult> Ready(AppDbContext db, IDataProtectionProvider keys,
    Microsoft.Extensions.Options.IOptions<LocalLoginOptions> localLogin, CancellationToken ct)
{
    try
    {
        var protector = keys.CreateProtector("Research.Readiness.v1");
        if (protector.Unprotect(protector.Protect("ready")) != "ready") return Results.Json(new { status = "unavailable" }, statusCode: 503);
        await db.Set<UserSession>().AsNoTracking().AnyAsync(ct);
        await db.Set<LoginAttempt>().AsNoTracking().AnyAsync(ct);
        await db.Set<AuthEvent>().AsNoTracking().AnyAsync(ct);
        if (localLogin.Value.Enabled)
        {
            await db.Set<TecNM.Research.Entities.LocalCredential>().AsNoTracking().AnyAsync(ct);
            await db.Set<TecNM.Research.Entities.LocalAccessChallenge>().AsNoTracking().AnyAsync(ct);
        }
        return Results.Ok(new { status = "ok" });
    }
    catch { return Results.Json(new { status = "unavailable" }, statusCode: 503); }
}

public partial class Program { }
