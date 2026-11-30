namespace TecNM.Research.Entities;

// Contrato DB-first de AUTH-07; el scaffold puede regenerar este archivo.
public partial class LoginAttempts
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public byte[] StateHash { get; set; } = [];
    public string Status { get; set; } = "pending";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ReturnPath { get; set; }
    public long? InitiatingUserId { get; set; }
    public long? ResolvedUserId { get; set; }
    public string? FailureCode { get; set; }
    public Guid CorrelationId { get; set; } = Guid.NewGuid();
}
