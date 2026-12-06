using Konscious.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;

namespace TecNM.Research.Features.Authentication;

public sealed class LocalPassword
{
    private const string Format = "$argon2id$v=19$m=65536,t=3,p=1$";
    private static readonly byte[] DummySalt = new byte[16];
    private readonly SemaphoreSlim hashSlots = new(2);

    public static bool IsAllowed(string password, bool development) =>
        (development && password == "Temporal-2026.") ||
        (password.Length is >= 15 and <= 256 && password.Any(c => !char.IsWhiteSpace(c)) &&
            !password.StartsWith("Temporal-2026", StringComparison.OrdinalIgnoreCase));

    public async Task<string> HashAsync(string password, CancellationToken ct)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = await DeriveAsync(password, salt, ct);
        return Format + Base64(salt) + "$" + Base64(hash);
    }

    public async Task<bool> VerifyAsync(string password, string? encoded, CancellationToken ct)
    {
        var salt = DummySalt;
        byte[]? expected = null;
        if (encoded?.StartsWith(Format, StringComparison.Ordinal) == true)
        {
            var parts = encoded[Format.Length..].Split('$');
            if (parts is [var storedSalt, var storedHash] && storedSalt.Length == 22 && storedHash.Length == 43)
            {
                try
                {
                    salt = Convert.FromBase64String(storedSalt + "==");
                    expected = Convert.FromBase64String(storedHash + "=");
                }
                catch (FormatException) { expected = null; }
            }
        }

        var actual = await DeriveAsync(password, salt, ct);
        return expected is not null && CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private async Task<byte[]> DeriveAsync(string password, byte[] salt, CancellationToken ct)
    {
        await hashSlots.WaitAsync(ct);
        var bytes = Encoding.UTF8.GetBytes(password);
        try
        {
            using var argon = new Argon2id(bytes) { Salt = salt, MemorySize = 65536, Iterations = 3, DegreeOfParallelism = 1 };
            return await argon.GetBytesAsync(32);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
            hashSlots.Release();
        }
    }

    private static string Base64(byte[] value) => Convert.ToBase64String(value).TrimEnd('=');
}
