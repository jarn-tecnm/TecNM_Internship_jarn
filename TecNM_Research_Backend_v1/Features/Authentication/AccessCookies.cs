using System.Security.Cryptography;
using System.Text;

namespace TecNM.Research.Features.Authentication;

public static class AccessCookies
{
    public const string Scheme = "ResearchSession";
    public const string Session = "__Host-Research.Session";
    public const string Return = "__Host-Research.Return";
    public const string AttemptPrefix = "__Secure-Research.Login.";
    public const string AttemptPath = "/api/v1/session";
    public const string CallbackPath = "/api/v1/session/logincontrol";
    public static string Attempt(Guid id) => AttemptPrefix + id.ToString("N");
    public static string NewState() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    public static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
    public static bool IsHex(string? value, int length) => value?.Length == length && value.All(char.IsAsciiHexDigit);
    public static bool Matches(string a, string b) => CryptographicOperations.FixedTimeEquals(Hash(a), Hash(b));
    public static CookieOptions Options(string path = "/", int? seconds = null) => new()
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = path,
        IsEssential = true, MaxAge = seconds.HasValue ? TimeSpan.FromSeconds(seconds.Value) : null
    };
}

public static class NavigationPaths
{
    // Lista explícita de vistas implementadas. Nunca redirigir a un host recibido del cliente.
    private static readonly string[] Roots = ["/dashboard", "/document-templates"];
    public static bool IsAllowed(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > 1024 || !path.StartsWith('/')
            || path.StartsWith("//") || path.Any(c => char.IsControl(c) || c == '\\')
            || path.Contains('%') || path.Contains('#')) return false;
        var route = path.Split('?')[0];
        return Roots.Any(root => route == root || (root == "/dashboard" && route.Length > root.Length
            && route.StartsWith(root + "/", StringComparison.Ordinal)
            && route[(root.Length + 1)..].All(c => char.IsAsciiDigit(c))));
    }
}
