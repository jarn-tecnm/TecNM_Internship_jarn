namespace TecNM.Research.Entities;

public sealed class LocalCredential
{
    public long Id { get; set; }
    public string PasswordHash { get; set; } = "";
    public int FailedAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime? LastCodeAt { get; set; }
}

public sealed class LocalAccessChallenge
{
    public Guid Id { get; set; }
    public long UserId { get; set; }
    public string Purpose { get; set; } = "";
    public string Email { get; set; } = "";
    public byte[] ProofHash { get; set; } = [];
    public byte[]? CodeHash { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime ExpiresAt { get; set; }
}
