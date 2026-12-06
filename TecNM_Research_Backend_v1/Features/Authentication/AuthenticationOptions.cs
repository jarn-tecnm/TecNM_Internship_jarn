using Microsoft.Extensions.Options;

namespace TecNM.Research.Features.Authentication;

public sealed class LoginControlOptions
{
    public bool Enabled { get; set; }
    public string PortalUrl { get; set; } = "";
    public string AuthorizeUrl { get; set; } = "";
    public string ExchangeUrl { get; set; } = "";
    public Guid ModuleId { get; set; }
    public string ApiKey { get; set; } = "";
    public int ExchangeTimeoutSeconds { get; set; } = 10;
    public int MaxResponseBytes { get; set; } = 65536;
}
public sealed class ResearchAccessOptions
{
    public string PublicOrigin { get; set; } = "https://localhost:5085";
    public string CallbackPath { get; set; } = "/api/v1/session/logincontrol";
    public string DefaultReturnPath { get; set; } = "/dashboard";
    public int CorrelationLifetimeSeconds { get; set; } = 120;
    public int ReturnPathLifetimeMinutes { get; set; } = 10;
    public int LocalSessionAbsoluteMinutes { get; set; } = 60;
    public int LocalSessionIdleMinutes { get; set; } = 30;
    public int ActivityWriteIntervalSeconds { get; set; } = 60;
    public string IdentityProvider { get; set; } = "tecnm-logincontrol";
    public bool ProvisionUsers { get; set; } = true;
    public bool AssignRolesOnProvision { get; set; }
    public string DataProtectionKeysPath { get; set; } = "";
}
public sealed class AuthenticationRetentionOptions
{
    public int CleanupIntervalMinutes { get; set; } = 15;
    public int UnreferencedAttemptRetentionHours { get; set; } = 24;
    public int ClosedSessionRetentionDays { get; set; } = 30;
    public int SecurityEventRetentionDays { get; set; } = 90;
}

public sealed class AuthenticationOptionsValidator(IOptions<ResearchAccessOptions> local, ResearchTransport transport) : IValidateOptions<LoginControlOptions>
{
    public ValidateOptionsResult Validate(string? name, LoginControlOptions o)
    {
        var a = local.Value;
        bool Https(string value, out Uri uri) => Uri.TryCreate(value, UriKind.Absolute, out uri!) && uri.Scheme == "https"
            && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.Query);
        if (a.LocalSessionIdleMinutes <= 0 || a.LocalSessionIdleMinutes > a.LocalSessionAbsoluteMinutes
            || a.LocalSessionAbsoluteMinutes > 1440 || a.CorrelationLifetimeSeconds is < 30 or > 120
            || a.ActivityWriteIntervalSeconds is < 0 or > 60 || a.ReturnPathLifetimeMinutes is < 1 or > 30
            || a.IdentityProvider != "tecnm-logincontrol" || a.AssignRolesOnProvision
            || a.CallbackPath != AccessCookies.CallbackPath || !NavigationPaths.IsAllowed(a.DefaultReturnPath))
            return ValidateOptionsResult.Fail("Configuración local de autenticación inválida.");
        if ((!Https(a.PublicOrigin, out var origin) && (!transport.LocalHttp || o.Enabled))
            || origin.AbsolutePath != "/" || origin.UserInfo.Length > 0 || origin.Query.Length > 0 || origin.Fragment.Length > 0)
            return ValidateOptionsResult.Fail("ResearchAccess:PublicOrigin debe ser HTTPS, excepto en Development local sin LoginControl.");
        if (!o.Enabled) return ValidateOptionsResult.Success;
        if (!Https(o.PortalUrl, out var portal) || portal.AbsolutePath != "/"
            || !Https(o.AuthorizeUrl, out var authorize) || !Https(o.ExchangeUrl, out var exchange)
            || authorize.GetLeftPart(UriPartial.Authority) != portal.GetLeftPart(UriPartial.Authority)
            || exchange.GetLeftPart(UriPartial.Authority) != portal.GetLeftPart(UriPartial.Authority)
            || authorize.AbsolutePath != "/api/modules/authorize" || exchange.AbsolutePath != "/api/modules/exchange"
            || o.ModuleId == Guid.Empty || !AccessCookies.IsHex(o.ApiKey, 64)
            || o.ExchangeTimeoutSeconds is < 1 or > 30 || o.MaxResponseBytes is < 1024 or > 65536)
            return ValidateOptionsResult.Fail("Configuración de LoginControl incompleta o inválida. Revisa el secreto y las URLs del módulo.");
        return ValidateOptionsResult.Success;
    }
}
