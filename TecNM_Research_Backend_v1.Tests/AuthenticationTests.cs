using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using TecNM.Research.Data;
using TecNM.Research.Entities;
using TecNM.Research.Features.Authentication;
using Xunit;

namespace TecNM.Research.Tests;

public sealed class AuthenticationTests(AuthTestApp app) : IClassFixture<AuthTestApp>
{
    private async Task<(string State, string Cookie)> Begin(HttpClient browser)
    {
        var response = await browser.GetAsync("/api/v1/session/logincontrol?ticket=" + new string('1',64));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var uri = response.Headers.Location!;
        Assert.Equal("logincontrol.test", uri.Host);
        var state = QueryHelpers.ParseQuery(uri.Query)["state"].ToString();
        Assert.Equal(64, state.Length);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith(AccessCookies.AttemptPrefix)).Split(';')[0];
        Assert.Contains("httponly", response.Headers.GetValues("Set-Cookie").First().ToLowerInvariant());
        return (state, cookie);
    }
    private static string Callback(string state) => "/api/v1/session/logincontrol?code=" + new string('2',64) + "&state=" + state;
    private async Task<HttpResponseMessage> Login(HttpClient browser)
    { var start = await Begin(browser); return await browser.GetAsync(Callback(start.State)); }
    private async Task<long> UserId() => await app.Database(db => db.Users.Where(u => u.ExternalSubject == app.Central.User.Id.ToString("D")).Select(u => u.Id).SingleAsync());
    private async Task Grant(long id, string code = "administrator")
    {
        await app.Database(async db =>
        {
            var role = await db.CRoles.SingleAsync(r => r.Code == code);
            db.UsersRoles.Add(new UsersRoles { UserId = id, RoleId = role.Id, IsActive = true, IsVisible = true,
                CreatedAt = app.Clock.GetUtcNow().UtcDateTime, UpdatedAt = app.Clock.GetUtcNow().UtcDateTime });
            if (code == "administrator")
            {
                // Estos casos verifican permisos y sesiones después de acreditar el segundo factor.
                await db.Set<UserSession>().Where(s => s.UserId == id && s.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(row => row.SecondFactorVerified, true));
            }
            return await db.SaveChangesAsync();
        });
    }
    private static async Task<JsonElement> Json(HttpResponseMessage response) => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
    private static async Task<string> Csrf(HttpClient browser) => (await Json(await browser.GetAsync("/api/v1/session/csrf"))).GetProperty("requestToken").GetString()!;
    private async Task<HttpResponseMessage> VerifyGeneralCode(HttpClient browser)
    {
        var code = Regex.Match(app.DefaultMail.Body, @"\b[0-9]{8}\b").Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/local-login/verify")
            { Content = JsonContent.Create(new { code }) };
        request.Headers.Add("Origin", AuthTestApp.Origin);
        request.Headers.Add("X-CSRF-TOKEN", await Csrf(browser));
        return await browser.SendAsync(request);
    }
    private static async Task<HttpResponseMessage> Post(HttpClient browser, string path, string? token = null, string? origin = AuthTestApp.Origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (token is not null) request.Headers.Add("X-CSRF-TOKEN", token);
        if (origin is not null) request.Headers.Add("Origin", origin);
        return await browser.SendAsync(request);
    }
    [Fact]
    public async Task HealthAndAnonymousApiHaveDistinctContracts()
    {
        app.Reset(); using var browser = app.Browser();
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/health")).StatusCode);
        var response = await browser.GetAsync("/api/v1/calls");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); Assert.Null(response.Headers.Location);
        Assert.Equal("authentication_required", (await Json(response)).GetProperty("code").GetString());
    }
    [Fact]
    public async Task LoginCreatesUserWithoutPrivilegesAndProtectedSession()
    {
        app.Reset(); using var browser = app.Browser();
        var response = await Login(browser);
        Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode); Assert.Equal("/auth/pending", response.Headers.Location!.ToString());
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), x => x.StartsWith(AccessCookies.Session) && x.Contains("secure") && x.Contains("httponly"));
        var me = await Json(await browser.GetAsync("/api/v1/session/me"));
        Assert.Equal("pending_permissions", me.GetProperty("accessStatus").GetString());
        Assert.Empty(me.GetProperty("user").GetProperty("roles").EnumerateArray());
        Assert.DoesNotContain("externalSubject", me.ToString()); Assert.DoesNotContain("session_id", me.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync("/api/v1/calls")).StatusCode);
        var id = await UserId();
        Assert.False(await app.Database(db => db.Researchers.AnyAsync(r => r.UserId == id)));
        Assert.False(await app.Database(db => db.Students.AnyAsync(r => r.UserId == id)));
        Assert.Equal(1, app.Central.Calls);
    }
    [Theory]
    [InlineData("")]
    [InlineData("?ticket=x")]
    [InlineData("?code=x&state=y")]
    [InlineData("?ticket=abc&ticket=def")]
    [InlineData("?ticket=abc&unknown=1")]
    public async Task MalformedCallbackNeverCallsCentral(string query)
    {
        app.Reset(); using var browser = app.Browser();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/v1/session/logincontrol" + query)).StatusCode);
        Assert.Equal(0, app.Central.Calls);
    }
    [Fact]
    public async Task MissingCookieDoesNotConsumeLegitimateAttempt()
    {
        app.Reset(); using var browser = app.Browser(); var start = await Begin(browser);
        using var attacker = app.Browser();
        Assert.Equal(HttpStatusCode.BadRequest, (await attacker.GetAsync(Callback(start.State))).StatusCode);
        Assert.Equal(0, app.Central.Calls);
        Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(Callback(start.State))).StatusCode);
        Assert.Equal(1, app.Central.Calls);
    }
    [Fact]
    public async Task DuplicateConcurrentCallbacksExchangeExactlyOnce()
    {
        app.Reset(); app.Central.DelayMs = 150; using var browser = app.Browser(); var start = await Begin(browser);
        using var second = app.Browser(); second.DefaultRequestHeaders.Add("Cookie", start.Cookie);
        var responses = await Task.WhenAll(browser.GetAsync(Callback(start.State)), second.GetAsync(Callback(start.State)));
        Assert.Equal(1, app.Central.Calls);
        Assert.Single(responses, r => r.Headers.Location?.ToString() == "/auth/pending");
        Assert.Equal(1, await app.Database(db => db.Set<UserSession>().CountAsync(s => s.UserId == db.Users.Where(u => u.ExternalSubject == app.Central.User.Id.ToString()).Select(u => u.Id).Single())));
    }
    [Fact]
    public async Task TwoTabsKeepIndependentCorrelationAndOneLocalUser()
    {
        app.Reset(); using var browser = app.Browser(); var first = await Begin(browser); var second = await Begin(browser);
        Assert.NotEqual(first.State, second.State);
        Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(Callback(first.State))).StatusCode);
        Assert.Equal(HttpStatusCode.SeeOther, (await browser.GetAsync(Callback(second.State))).StatusCode);
        Assert.Equal(2, app.Central.Calls);
        Assert.Equal(1, await app.Database(db => db.Users.CountAsync(u => u.ExternalSubject == app.Central.User.Id.ToString())));
    }
    [Fact]
    public async Task ExpiredAttemptIsRejectedBeforeExchange()
    {
        app.Reset(); using var browser = app.Browser(); var start = await Begin(browser);
        app.Clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Contains("invalid_attempt", (await browser.GetAsync(Callback(start.State))).Headers.Location!.ToString());
        Assert.Equal(0, app.Central.Calls);
    }
    [Theory]
    [InlineData(400,"invalid_attempt")]
    [InlineData(401,"integration_error")]
    [InlineData(403,"access_denied")]
    [InlineData(409,"invalid_attempt")]
    [InlineData(429,"provider_unavailable")]
    [InlineData(500,"provider_unavailable")]
    [InlineData(302,"integration_error")]
    public async Task ExchangeErrorsDoNotCreateSessions(int status,string reason)
    {
        app.Reset(); app.Central.Status = (HttpStatusCode)status; using var browser = app.Browser();
        Assert.Equal("/auth/error?reason="+reason, (await Login(browser)).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.Equal(1, app.Central.Calls);
    }
    [Theory]
    [InlineData("not json")]
    [InlineData("{\"user\":null}")]
    [InlineData("{\"user\":{\"id\":\"00000000-0000-0000-0000-000000000000\",\"firstNames\":\"A\",\"paternalLastName\":\"B\"}}")]
    public async Task InvalidResponseIsRejected(string raw)
    {
        app.Reset(); app.Central.Raw = raw; using var browser = app.Browser();
        Assert.Contains("integration_error", (await Login(browser)).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task OversizedResponseIsRejected()
    {
        app.Reset(); app.Central.Raw = new string('x',70000); using var browser = app.Browser();
        Assert.Contains("integration_error", (await Login(browser)).Headers.Location!.ToString());
    }
    [Fact]
    public async Task DeactivatedUserCannotBeReactivatedByLogin()
    {
        app.Reset(); using var first = app.Browser(); await Login(first); var id = await UserId();
        await app.Database(db => db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive,false)));
        using var second = app.Browser(); Assert.Contains("local_account_disabled", (await Login(second)).Headers.Location!.ToString());
        Assert.False(await app.Database(db => db.Users.Where(u => u.Id == id).Select(u => u.IsActive).SingleAsync()));
        Assert.Equal(HttpStatusCode.Unauthorized,(await first.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task ChangedEmailPreservesUserIdAndRoles()
    {
        app.Reset(); using var first = app.Browser(); await Login(first); var id = await UserId(); await Grant(id);
        app.Central.User = app.Central.User with { MicrosoftEmail = $"changed-{Guid.NewGuid():N}@monclova.tecnm.mx" };
        using var second = app.Browser();
        Assert.Equal("/auth/login?verificar=1", (await Login(second)).Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.OK, (await VerifyGeneralCode(second)).StatusCode);
        Assert.Equal(id, await UserId());
        Assert.Equal(HttpStatusCode.OK,(await second.GetAsync("/api/v1/calls")).StatusCode);
        await app.Database(db => db.UsersRoles.Where(r => r.UserId == id).ExecuteUpdateAsync(s => s.SetProperty(r => r.IsActive,false)));
        Assert.Equal(HttpStatusCode.Forbidden,(await second.GetAsync("/api/v1/calls")).StatusCode);
    }
    [Fact]
    public async Task SameEmailOfAnotherProviderDoesNotLinkAutomatically()
    {
        app.Reset();
        await app.Database(async db => { db.Users.Add(new Users { IdentityProvider = "other", ExternalSubject = Guid.NewGuid().ToString(),
            Email = app.Central.User.PrimaryEmail, GivenName = "Otra", FamilyName = "Cuenta", IsActive = true, IsVisible = true }); return await db.SaveChangesAsync(); });
        using var browser = app.Browser(); Assert.Contains("identity_conflict",(await Login(browser)).Headers.Location!.ToString());
    }
    [Fact]
    public async Task AnotherIdentityDoesNotReplaceExistingSession()
    {
        app.Reset(); using var browser = app.Browser(); await Login(browser); var old = await UserId();
        var id=Guid.NewGuid(); app.Central.User = app.Central.User with { Id=id, MicrosoftEmail=$"{id:N}@monclova.tecnm.mx" };
        Assert.Contains("account_switch_required", (await Login(browser)).Headers.Location!.ToString());
        Assert.Equal(old,(await Json(await browser.GetAsync("/api/v1/session/me"))).GetProperty("user").GetProperty("id").GetInt64());
    }
    [Fact]
    public async Task LogoutRevokesCookieAndIsIdempotent()
    {
        app.Reset(); using var browser = app.Browser(); var login = await Login(browser);
        var oldCookie = login.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith(AccessCookies.Session)).Split(';')[0];
        Assert.Equal(HttpStatusCode.NoContent,(await Post(browser,"/api/v1/session/logout",await Csrf(browser))).StatusCode);
        using var replay = app.Browser(); replay.DefaultRequestHeaders.Add("Cookie",oldCookie);
        Assert.Equal(HttpStatusCode.Unauthorized,(await replay.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await Post(browser,"/api/v1/session/logout",await Csrf(browser))).StatusCode);
    }
    [Fact]
    public async Task CsrfRejectsMissingTokenAndForeignOrigin()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser);
        Assert.Equal(HttpStatusCode.Forbidden,(await Post(browser,"/api/v1/session/logout")).StatusCode);
        var token=await Csrf(browser);
        Assert.Equal(HttpStatusCode.Forbidden,(await Post(browser,"/api/v1/session/logout",token,"https://attacker.test")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task LogoutAllClosesOnlyThisUsersResearchSessions()
    {
        app.Reset(); using var first=app.Browser(); using var second=app.Browser(); await Login(first); await Login(second);
        Assert.Equal(HttpStatusCode.NoContent,(await Post(first,"/api/v1/session/logout-all",await Csrf(first))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await second.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task IdleAndAbsoluteLimitsAreEnforcedByServer()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser);
        app.Clock.Advance(TimeSpan.FromMinutes(31));
        Assert.Equal(HttpStatusCode.Unauthorized,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
        app.Reset(); using var active=app.Browser(); await Login(active);
        for(var i=0;i<3;i++) { app.Clock.Advance(TimeSpan.FromMinutes(19)); Assert.Equal(HttpStatusCode.OK,(await active.GetAsync("/api/v1/session/me")).StatusCode); }
        app.Clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(HttpStatusCode.Unauthorized,(await active.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Theory]
    [InlineData("https://attacker.test")]
    [InlineData("//attacker.test")]
    [InlineData("/api/v1/session/logincontrol")]
    [InlineData("/%2f%2fattacker.test")]
    public async Task StartRejectsOpenRedirects(string destination)
    {
        app.Reset(); using var browser=app.Browser();
        Assert.Equal(HttpStatusCode.BadRequest,(await browser.GetAsync("/api/v1/session/start?returnUrl="+Uri.EscapeDataString(destination))).StatusCode);
    }
    [Fact]
    public async Task ReturnDestinationIsPreservedAfterPortalSelection()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser); var id=await UserId(); await Grant(id);
        using var returning=app.Browser();
        Assert.Equal("https://logincontrol.test/",(await returning.GetAsync("/api/v1/session/start?returnUrl=/document-templates")).Headers.Location!.ToString());
        Assert.Equal("/auth/login?verificar=1", (await Login(returning)).Headers.Location?.ToString());
        var verified = await VerifyGeneralCode(returning);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.Equal("/document-templates", (await Json(verified)).GetProperty("returnPath").GetString());
    }
    [Fact]
    public async Task NewSessionsAndAttemptsObeyDatabaseConstraints()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser); var id=await UserId();
        await app.Database(async db =>
        {
            var source=await db.Set<UserSession>().AsNoTracking().FirstAsync(s=>s.UserId==id);
            db.Add(new UserSession { UserId=id,SourceAttemptId=source.SourceAttemptId,CreatedAt=source.CreatedAt,
                LastSeenAt=source.LastSeenAt,IdleExpiresAt=source.IdleExpiresAt,AbsoluteExpiresAt=source.AbsoluteExpiresAt });
            await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync()); return 0;
        });
    }
    [Fact]
    public async Task ConcurrentProvisioningOfSameIdentityCreatesOnlyOneUser()
    {
        app.Reset(); using var first=app.Browser(); using var second=app.Browser();
        var a=await Begin(first); var b=await Begin(second);
        var results=await Task.WhenAll(first.GetAsync(Callback(a.State)),second.GetAsync(Callback(b.State)));
        Assert.All(results,r=>Assert.Equal("/auth/pending",r.Headers.Location!.ToString()));
        Assert.Equal(1,await app.Database(db=>db.Users.CountAsync(u=>u.ExternalSubject==app.Central.User.Id.ToString())));
    }
    [Fact]
    public async Task InvalidCallbackDoesNotRemoveExistingSession()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser);
        Assert.Equal(HttpStatusCode.BadRequest,(await browser.GetAsync(Callback(new string('f',64)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task LogoutCancelsAnExchangeStillInFlight()
    {
        app.Reset(); using var browser=app.Browser(); var a=await Begin(browser);
        var token=await Csrf(browser); app.Central.DelayMs=400;
        var completing=browser.GetAsync(Callback(a.State));
        for(var i=0;i<40 && app.Central.Calls==0;i++) await Task.Delay(10);
        Assert.Equal(1,app.Central.Calls);
        Assert.Equal(HttpStatusCode.NoContent,(await Post(browser,"/api/v1/session/logout",token)).StatusCode);
        Assert.Contains("invalid_attempt",(await completing).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task LogoutAfterCallbackCommitRevokesSessionFromCorrelation()
    {
        app.Reset(); using var browser=app.Browser(); var a=await Begin(browser);
        using var staleTab=app.Browser(); staleTab.DefaultRequestHeaders.Add("Cookie",a.Cookie);
        var token=await Csrf(staleTab);
        await browser.GetAsync(Callback(a.State));
        Assert.Equal(HttpStatusCode.NoContent,(await Post(staleTab,"/api/v1/session/logout",token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task TwoApplicationInstancesShareKeysAndRevocationState()
    {
        app.Reset(); using var browser=app.Browser(); var response=await Login(browser);
        var cookie=response.Headers.GetValues("Set-Cookie").Single(x=>x.StartsWith(AccessCookies.Session)).Split(';')[0];
        using var node=app.WithWebHostBuilder(_=>{});
        using var client=node.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions {BaseAddress=new Uri(AuthTestApp.Origin),AllowAutoRedirect=false});
        client.DefaultRequestHeaders.Add("Cookie",cookie);
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/v1/session/me")).StatusCode);
        await Post(browser,"/api/v1/session/logout",await Csrf(browser));
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task SessionStoreOutageFailsClosedWithoutDeletingCookie()
    {
        app.Reset(); using var browser=app.Browser(); var response=await Login(browser);
        var cookie=response.Headers.GetValues("Set-Cookie").Single(x=>x.StartsWith(AccessCookies.Session)).Split(';')[0];
        using var node=app.WithWebHostBuilder(builder=>builder.ConfigureServices(services=>
        {
            services.AddDbContext<AppDbContext>(o=>o.UseNpgsql("Host=127.0.0.1;Port=1;Database=research_auth_isolated;Username=agent;Timeout=1;Pooling=false"));
        }));
        using var client=node.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions {BaseAddress=new Uri(AuthTestApp.Origin),AllowAutoRedirect=false});
        client.DefaultRequestHeaders.Add("Cookie",cookie);
        var failed=await client.GetAsync("/api/v1/session/me");
        Assert.Equal(HttpStatusCode.ServiceUnavailable,failed.StatusCode);
        Assert.False(failed.Headers.TryGetValues("Set-Cookie",out var values) && values.Any(v=>v.StartsWith(AccessCookies.Session)));
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task OwnerCanReadDocumentButAnotherUserCannotEnumerateOrDownloadIt()
    {
        app.Reset(); using var owner=app.Browser(); await Login(owner); var ownerId=await UserId(); await Grant(ownerId,"researcher");
        var docId=await app.Database(async db=>
        {
            var type=await db.CDocumentTypes.FirstAsync();
            var doc=new Documents { DocumentTypeId=type.Id, OriginalFileName="private.pdf", StorageKey=Guid.NewGuid()+".pdf",
                MediaType="application/pdf", SizeBytes=10, Sha256=new string('0',64),UploadedBy=ownerId,
                UploadedAt=app.Clock.GetUtcNow().UtcDateTime,IsActive=true,IsVisible=true,
                CreatedAt=app.Clock.GetUtcNow().UtcDateTime,UpdatedAt=app.Clock.GetUtcNow().UtcDateTime };
            db.Documents.Add(doc); await db.SaveChangesAsync(); return doc.Id;
        });
        Assert.Equal(HttpStatusCode.OK,(await owner.GetAsync($"/api/v1/documents/{docId}")).StatusCode);
        var next=Guid.NewGuid(); app.Central.User=app.Central.User with {Id=next,MicrosoftEmail=$"{next:N}@monclova.tecnm.mx"};
        using var other=app.Browser(); await Login(other); await Grant(await UserId(),"researcher");
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync($"/api/v1/documents/{docId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync($"/api/v1/documents/{docId}/download")).StatusCode);
        var list=await Json(await other.GetAsync("/api/v1/documents"));
        Assert.DoesNotContain(list.GetProperty("items").EnumerateArray(),x=>x.GetProperty("id").GetInt64()==docId);
    }
    [Fact]
    public async Task MultipartMutationsStillRequireCsrf()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser); var id=await UserId(); await Grant(id);
        using var request=new HttpRequestMessage(HttpMethod.Post,"/api/v1/documents") {Content=new MultipartFormDataContent()};
        request.Headers.Add("Origin",AuthTestApp.Origin);
        Assert.Equal(HttpStatusCode.Forbidden,(await browser.SendAsync(request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await Post(browser,"/api/v1/session/logout",await Csrf(browser),null)).StatusCode);
    }
    [Fact]
    public async Task CleanupExpiresPendingAttemptsAndPreservesReferencedOnes()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser); var uid=await UserId();
        var now=app.Clock.GetUtcNow().UtcDateTime;
        var expired=Guid.NewGuid(); var old=Guid.NewGuid();
        await app.Database(async db=>
        {
            db.Add(new LoginAttempt {Id=expired,StateHash=AccessCookies.Hash(AccessCookies.NewState()),CreatedAt=now.AddMinutes(-5),ExpiresAt=now.AddMinutes(-3)});
            db.Add(new LoginAttempt {Id=old,StateHash=AccessCookies.Hash(AccessCookies.NewState()),Status="failed",CreatedAt=now.AddDays(-3),ExpiresAt=now.AddDays(-3).AddMinutes(2),CompletedAt=now.AddDays(-3).AddMinutes(1),FailureCode="expired"});
            return await db.SaveChangesAsync();
        });
        var cleanup=app.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<AuthenticationCleanup>().Single();
        await cleanup.CleanAsync(default);
        Assert.Equal("failed",await app.Database(db=>db.Set<LoginAttempt>().Where(a=>a.Id==expired).Select(a=>a.Status).SingleAsync()));
        Assert.False(await app.Database(db=>db.Set<LoginAttempt>().AnyAsync(a=>a.Id==old)));
        Assert.True(await app.Database(db=>db.Set<UserSession>().AnyAsync(s=>s.UserId==uid)));
    }
    [Fact]
    public async Task MeDoesNotAcceptTamperedAuthenticationCookie()
    {
        app.Reset(); using var browser=app.Browser(); var response=await Login(browser);
        var cookie=response.Headers.GetValues("Set-Cookie").Single(x=>x.StartsWith(AccessCookies.Session)).Split(';')[0];
        using var attacker=app.Browser(); attacker.DefaultRequestHeaders.Add("Cookie",cookie[..^8]+"AAAAAAAA");
        Assert.Equal(HttpStatusCode.Unauthorized,(await attacker.GetAsync("/api/v1/session/me")).StatusCode);
    }

    [Fact]
    public async Task RateLimitUsesSeparateStagesAndReturnsRetryAfter()
    {
        app.Reset(); app.DisableRateLimit=false;
        using var node=app.WithWebHostBuilder(_=>{});
        using var browser=node.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions {BaseAddress=new Uri(AuthTestApp.Origin),AllowAutoRedirect=false});
        app.DisableRateLimit=true;
        for(var i=0;i<10;i++) Assert.Equal(HttpStatusCode.Redirect,(await browser.GetAsync("/api/v1/session/start")).StatusCode);
        var limited=await browser.GetAsync("/api/v1/session/start");
        Assert.Equal(HttpStatusCode.TooManyRequests,limited.StatusCode); Assert.NotNull(limited.Headers.RetryAfter);
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/session/csrf")).StatusCode);
    }
    [Fact]
    public async Task MissingPortalKeepsBothEntryPointsAdvertisedAndHealthAvailable()
    {
        app.Reset(); using var node=app.WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?> {["LoginControl:PortalUrl"]=""})));
        using var browser=node.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions {BaseAddress=new Uri(AuthTestApp.Origin),AllowAutoRedirect=false});
        var start = await browser.GetAsync("/api/v1/session/start");
        Assert.Equal("/auth/error?reason=general_unconfigured", start.Headers.Location?.ToString());
        var methods = await Json(await browser.GetAsync("/api/v1/session/options"));
        Assert.True(methods.GetProperty("localLoginEnabled").GetBoolean());
        Assert.True(methods.GetProperty("loginControlEnabled").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(browser, "/api/v1/session/test-login", await Csrf(browser))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await browser.GetAsync("/api/v1/calls")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/health")).StatusCode);
    }
    [Fact]
    public async Task CentralOutageDoesNotInvalidateExistingLocalSession()
    {
        app.Reset(); using var browser=app.Browser(); await Login(browser); await Grant(await UserId());
        app.Central.Status=HttpStatusCode.ServiceUnavailable;
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/calls")).StatusCode);
        Assert.Equal(1,app.Central.Calls);
        using var next=app.Browser(); Assert.Contains("provider_unavailable",(await Login(next)).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }
    [Fact]
    public async Task ExchangeTimeoutNeverRetriesOrCreatesSession()
    {
        app.Reset(); app.Central.DelayMs=11000; using var browser=app.Browser();
        Assert.Contains("provider_unavailable",(await Login(browser)).Headers.Location!.ToString());
        Assert.Equal(1,app.Central.Calls);
        Assert.Equal(HttpStatusCode.Unauthorized,(await browser.GetAsync("/api/v1/session/me")).StatusCode);
    }

}
