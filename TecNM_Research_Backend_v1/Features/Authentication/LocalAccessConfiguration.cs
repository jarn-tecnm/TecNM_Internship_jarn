using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net;
using System.ComponentModel.DataAnnotations;

namespace TecNM.Research.Features.Authentication;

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

public sealed class ResearchAuthMail(IOptions<ResearchMailOptions> settings, IWebHostEnvironment environment,
    TimeProvider clock, ILogger<ResearchAuthMail> logger) : IResearchAuthMail
{
    public async Task SendAsync(string recipient, string subject, string message, CancellationToken ct)
    {
        try { await SendSmtpAsync(recipient, subject, message, ct); }
        catch (Exception ex) when (environment.IsDevelopment() && !ct.IsCancellationRequested)
        {
            ct.ThrowIfCancellationRequested();
            var path = await SaveDevelopmentCopyAsync(recipient, subject, message, ct);
            logger.LogWarning("Correo de Investigación guardado en {Path} por fallo SMTP ({ErrorType}).", path, ex.GetType().Name);
        }
    }

    private async Task SendSmtpAsync(string recipient, string subject, string message, CancellationToken ct)
    {
        var options = settings.Value;
        if (!options.IsConfigured()) throw new InvalidOperationException("Configura ResearchMail para enviar correo SMTP.");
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
        // Al recibir aceptación SMTP, un fallo al cerrar la conexión no cambia el envío.
        try { await client.DisconnectAsync(true, timeout.Token); }
        catch (Exception ex) when (ex is IOException or MailKit.ProtocolException or OperationCanceledException) { }
    }

    private async Task<string> SaveDevelopmentCopyAsync(string recipient, string subject, string message, CancellationToken ct)
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
            throw new IOException("No está disponible el directorio privado de datos del usuario.");
        var directory = Path.Combine(localData, "TecNM", "Research", "correos-desarrollo");
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
        else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var now = clock.GetUtcNow();
        var path = Path.Combine(directory, $"{now:yyyyMMddTHHmmssfff}-{Guid.NewGuid():N}.txt");
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await using var output = new StreamWriter(new FileStream(path, options));
        await output.WriteAsync($"Fecha (UTC): {now:O}\nPara: {recipient}\nAsunto: {subject}\n\n{message}\n".AsMemory(), ct);
        return path;
    }
}
