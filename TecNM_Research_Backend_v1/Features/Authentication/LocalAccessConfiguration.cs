using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net;
using System.ComponentModel.DataAnnotations;

namespace TecNM.Research.Features.Authentication;

public sealed class LocalLoginOptions
{
    public bool Enabled { get; set; }
}

public sealed class ResearchMailOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool ImplicitTls { get; set; }
    public string From { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    public bool IsConfigured() => Uri.CheckHostName(Host) != UriHostNameType.Unknown && Port is > 0 and <= 65535 &&
        new EmailAddressAttribute().IsValid(From) && MailboxAddress.TryParse(From, out _) &&
        (string.IsNullOrWhiteSpace(Username) == string.IsNullOrWhiteSpace(Password));
}

public sealed class ResearchTransport(IWebHostEnvironment environment, IOptions<ResearchAccessOptions> access)
{
    public bool LocalHttp => environment.IsDevelopment() &&
        Uri.TryCreate(access.Value.PublicOrigin, UriKind.Absolute, out var origin) &&
        origin.Scheme == Uri.UriSchemeHttp && IsLoopbackHost(origin.Host);

    public bool Allows(HttpContext context) => LocalHttp && IsLoopbackHost(context.Request.Host.Host) &&
        context.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    public string SessionCookie => LocalHttp ? "Research.Dev.Session" : AccessCookies.Session;
    public string CsrfCookie => LocalHttp ? "Research.Dev.Antiforgery" : "__Host-Research.Antiforgery";
    public string ChallengeCookie => LocalHttp ? "Research.Dev.Challenge" : "__Host-Research.Challenge";
    public CookieSecurePolicy SecurePolicy => LocalHttp ? CookieSecurePolicy.None : CookieSecurePolicy.Always;

    public CookieOptions ChallengeOptions(int seconds) => new()
    {
        Secure = !LocalHttp, HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/",
        IsEssential = true, MaxAge = TimeSpan.FromSeconds(seconds)
    };

    public static bool IsLoopbackHost(string host) => host is "localhost" or "127.0.0.1" or "[::1]" or "::1";
}

public interface IResearchAuthMail
{
    Task SendAsync(string recipient, string subject, string message, CancellationToken ct);
}

public sealed class ResearchAuthMail(IOptions<ResearchMailOptions> settings) : IResearchAuthMail
{
    public async Task SendAsync(string recipient, string subject, string message, CancellationToken ct)
    {
        var options = settings.Value;
        using var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(options.From));
        mail.To.Add(MailboxAddress.Parse(recipient));
        mail.Subject = subject;
        mail.Body = new TextPart("plain") { Text = message };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var client = new SmtpClient();
        await client.ConnectAsync(options.Host, options.Port, options.ImplicitTls
            ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, timeout.Token);
        if (!string.IsNullOrWhiteSpace(options.Username))
            await client.AuthenticateAsync(options.Username, options.Password, timeout.Token);
        await client.SendAsync(mail, timeout.Token);
        await client.DisconnectAsync(true, timeout.Token);
    }
}
