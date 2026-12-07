using System.Net;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TecNM.Research.Entities;
using TecNM.Research.Features.Authentication;
using Xunit;

namespace TecNM.Research.Tests;

public sealed class LocalAccessTests
{
    private const string Password = "Una clave larga para Investigación";
    private const string DevelopmentHash = "$argon2id$v=19$m=65536,t=3,p=1$f3zUOmVXldy+rgkxXC160w$WoKRwT9F19QCsSApH37iRdmImM+cwmkqp0oXhYxaJL0";

    [Fact]
    public async Task Admin_requires_email_code_before_session_and_code_cannot_be_reused()
    {
        var mail = new CapturedMail();
        using var app = new AuthTestApp { ProvideLoginControlSettings = false, Mail = mail, TestEnvironment = "Production" };
        app.Reset();
        var admin = await CreateUser(app, "administrator");
        using var browser = app.Browser();
        using var otherBrowser = app.Browser();
        var token = await Csrf(browser);
        var response = await Post(browser, token, "local-login", new { username = admin.Email, Password });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("__Host-Research.Challenge=") &&
            cookie.Contains("secure", StringComparison.OrdinalIgnoreCase) && cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.Equal(admin.Email, mail.Recipient);
        var code = Regex.Match(mail.Body, @"\b[0-9]{8}\b").Value;
        Assert.Equal(8, code.Length);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(otherBrowser, await Csrf(otherBrowser), "local-login/verify", new { code })).StatusCode);
        var wrongCode = code == "00000000" ? "00000001" : "00000000";
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(browser, token, "local-login/verify", new { code = wrongCode })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(browser, token, "local-login/verify", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(browser, await Csrf(browser), "local-login/verify", new { code })).StatusCode);

        var member = await CreateUser(app, "researcher", DevelopmentHash);
        using var sendLink = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/users/{member.Id}/reset-password");
        sendLink.Headers.Add("Origin", AuthTestApp.Origin);
        sendLink.Headers.Add("X-CSRF-TOKEN", await Csrf(browser));
        Assert.Equal(HttpStatusCode.NoContent, (await browser.SendAsync(sendLink)).StatusCode);
        Assert.Equal(member.Email, mail.Recipient);
        Assert.Contains("https://research.test/auth/login#restablecer=", mail.Body);
        var temporary = await Post(otherBrowser, await Csrf(otherBrowser), "local-login",
            new { username = member.Email, password = "Temporal-2026." });
        Assert.Equal(HttpStatusCode.Unauthorized, temporary.StatusCode);
        Assert.True(await new LocalPassword().VerifyAsync("Temporal-2026.", DevelopmentHash, CancellationToken.None));
    }

    [Fact]
    public async Task Local_user_can_sign_in_and_reset_link_replaces_password_and_revokes_session()
    {
        var mail = new CapturedMail();
        using var app = new AuthTestApp { ProvideLoginControlSettings = false, Mail = mail };
        app.Reset();
        var user = await CreateUser(app, "researcher");
        using var browser = app.Browser();
        Assert.Equal(HttpStatusCode.NoContent, (await Post(browser, await Csrf(browser), "local-login", new { username = user.Email, Password })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        await app.Database(async db =>
        {
            db.Set<LocalAccessChallenge>().Add(new() { Id = Guid.NewGuid(), UserId = user.Id, Purpose = "password",
                Email = user.Email, ProofHash = AccessCookies.Hash(new string('a', 64)), ExpiresAt = app.Clock.GetUtcNow().UtcDateTime.AddMinutes(30) });
            await db.SaveChangesAsync();
            return 0;
        });
        var id = await app.Database(db => db.Set<LocalAccessChallenge>().Where(c => c.UserId == user.Id).Select(c => c.Id).SingleAsync());
        var request = new { token = LocalAccounts.Pack(id, new string('a', 64)), password = "Una contraseña nueva y larga" };
        using var resetBrowser = app.Browser();
        var csrf = await Csrf(resetBrowser);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(resetBrowser, csrf, "local-password", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(resetBrowser, csrf, "local-password", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(resetBrowser, csrf, "local-login", new { username = user.Email, Password })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(resetBrowser, csrf, "local-login", new { username = user.Email, request.password })).StatusCode);

        await app.Database(async db =>
        {
            var committee = await db.CRoles.SingleAsync(r => r.Code == "committee_member");
            db.UsersRoles.Add(new() { UserId = user.Id, RoleId = committee.Id, IsActive = true });
            return await db.SaveChangesAsync();
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await resetBrowser.GetAsync("/api/v1/session/me")).StatusCode);
    }

    [Fact]
    public async Task Privileged_general_access_uses_email_verification_before_creating_session()
    {
        var mail = new CapturedMail();
        using var app = new AuthTestApp { Mail = mail };
        app.Reset();
        using var browser = app.Browser();
        await app.Database(async db =>
        {
            var user = new Users { IdentityProvider = "tecnm-logincontrol", ExternalSubject = app.Central.User.Id.ToString("D"),
                Email = app.Central.User.PrimaryEmail, GivenName = "Prueba", FamilyName = "Institucional", IsActive = true };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            var role = await db.CRoles.SingleAsync(r => r.Code == "administrator");
            db.UsersRoles.Add(new() { UserId = user.Id, RoleId = role.Id, IsActive = true });
            return await db.SaveChangesAsync();
        });

        var start = await browser.GetAsync("/api/v1/session/logincontrol?ticket=" + new string('1', 64));
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        var callback = await browser.GetAsync("/api/v1/session/logincontrol?code=" + new string('2', 64) + "&state=" + state);
        Assert.Equal("/auth/login?verificar=1", callback.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/session/me")).StatusCode);

        var code = Regex.Match(mail.Body, @"\b[0-9]{8}\b").Value;
        Assert.Equal(8, code.Length);
        using var other = app.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(other, await Csrf(other), "local-login/verify", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(browser, await Csrf(browser), "local-login/verify", new { code })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/session/me")).StatusCode);
        Assert.True(await app.Database(db => db.Set<UserSession>().AnyAsync(s => s.SourceAttemptId != null && !s.PasswordAuthenticated
            && s.SecondFactorVerified && db.Users.Any(u => u.Id == s.UserId && u.ExternalSubject == app.Central.User.Id.ToString("D")))));
    }

    private static async Task<Users> CreateUser(AuthTestApp app, string roleCode, string? hash = null)
    {
        var user = new Users { IdentityProvider = LocalAccounts.Provider, ExternalSubject = Guid.NewGuid().ToString("D"),
            Email = Guid.NewGuid().ToString("N") + "@example.test", GivenName = "Prueba", FamilyName = "Local", IsActive = true };
        hash ??= await new LocalPassword().HashAsync(Password, CancellationToken.None);
        return await app.Database(async db =>
        {
            var role = await db.CRoles.SingleAsync(r => r.Code == roleCode);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.UsersRoles.Add(new() { UserId = user.Id, RoleId = role.Id, IsActive = true });
            db.Set<LocalCredential>().Add(new() { Id = user.Id, PasswordHash = hash });
            await db.SaveChangesAsync();
            return user;
        });
    }

    private static async Task<string> Csrf(HttpClient browser) =>
        (await browser.GetFromJsonAsync<JsonElement>("/api/v1/session/csrf")).GetProperty("requestToken").GetString()!;

    private static async Task<HttpResponseMessage> Post(HttpClient browser, string csrf, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/session/" + path) { Content = JsonContent.Create(body) };
        request.Headers.Add("Origin", AuthTestApp.Origin);
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        return await browser.SendAsync(request);
    }

}
