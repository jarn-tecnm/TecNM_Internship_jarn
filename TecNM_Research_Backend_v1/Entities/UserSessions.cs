namespace TecNM.Research.Entities;

// Contrato DB-first de AUTH-07; el scaffold puede regenerar este archivo.
public partial class UserSessions
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime AbsoluteExpiresAt { get; set; }
    public DateTime IdleExpiresAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
    public bool PasswordAuthenticated { get; set; }
    public bool SecondFactorVerified { get; set; }
    public Guid? SourceAttemptId { get; set; }
}
