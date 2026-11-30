using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TecNM.Research.Features.Authentication;
using Xunit;

namespace TecNM.Research.Tests;

public sealed class DevelopmentLoginTests
{
    [Fact]
    public async Task TestAdministratorUsesNormalSessionWithCentralLoginDisabled()
    {
        var credentials = new { Username = "integration-test", Password = Guid.NewGuid().ToString("N") };
        var configuration = new Dictionary<string, string>
        {
            ["ResearchTestLogin__Enabled"] = "true",
            ["ResearchTestLogin__Username"] = credentials.Username,
            ["ResearchTestLogin__Password"] = credentials.Password
        };
        var previous = configuration.Keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
        try
        {
            foreach (var entry in configuration) Environment.SetEnvironmentVariable(entry.Key, entry.Value);
            using var app = new AuthTestApp { EnableLoginControl = false };
            using var browser = app.Browser();
            using var options = await browser.GetFromJsonAsync<JsonDocument>("/api/v1/session/options");
            Assert.True(options!.RootElement.GetProperty("testLoginEnabled").GetBoolean());
            Assert.False(options.RootElement.GetProperty("loginControlEnabled").GetBoolean());

            using var missingCsrf = await browser.PostAsJsonAsync("/api/v1/session/test-login", credentials);
            Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);
            using var rejected = await Post(browser, "/api/v1/session/test-login", new { credentials.Username, Password = "incorrect-password" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

            using var accepted = await Post(browser, "/api/v1/session/test-login", credentials);
            Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
            var cookie = Assert.Single(accepted.Headers.GetValues("Set-Cookie"), value => value.StartsWith(AccessCookies.Session));
            Assert.Contains("httponly", cookie.ToLowerInvariant());
            Assert.Contains("secure", cookie.ToLowerInvariant());
            using var me = await browser.GetFromJsonAsync<JsonDocument>("/api/v1/session/me");
            var user = me!.RootElement.GetProperty("user");
            var id = user.GetProperty("id").GetInt64();
            Assert.Contains("administrator", user.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
            var activePermissions = await app.Database(db => db.CPermissions.Where(p => p.IsActive && p.DeletedAt == null)
                .Select(p => p.Code).OrderBy(p => p).ToArrayAsync());
            Assert.Equal(activePermissions, user.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()).ToArray());
            Assert.True(await app.Database(db => db.Set<UserSession>().AnyAsync(s => s.UserId == id && s.SourceAttemptId == null)));
            Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/document-templates")).StatusCode);

            using var logout = await Post(browser, "/api/v1/session/logout");
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            using var replay = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/me");
            replay.Headers.Add("Cookie", cookie.Split(';')[0]);
            Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SendAsync(replay)).StatusCode);

            Environment.SetEnvironmentVariable("ResearchTestLogin__Enabled", "false");
            using var disabledApp = new AuthTestApp { EnableLoginControl = false };
            using var disabledBrowser = disabledApp.Browser();
            using var unavailable = await Post(disabledBrowser, "/api/v1/session/test-login", credentials);
            Assert.Equal(HttpStatusCode.NotFound, unavailable.StatusCode);
        }
        finally
        {
            foreach (var entry in previous) Environment.SetEnvironmentVariable(entry.Key, entry.Value);
        }
    }

    private static async Task<HttpResponseMessage> Post(HttpClient browser, string path, object? body = null)
    {
        using var token = await browser.GetFromJsonAsync<JsonDocument>("/api/v1/session/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.Add("Origin", AuthTestApp.Origin);
        request.Headers.Add("X-CSRF-TOKEN", token!.RootElement.GetProperty("requestToken").GetString());
        return await browser.SendAsync(request);
    }
}
