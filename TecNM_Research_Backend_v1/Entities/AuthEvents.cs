namespace TecNM.Research.Entities;

// Contrato DB-first de AUTH-07; el scaffold puede regenerar este archivo.
public partial class AuthEvents
{
    public long Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string EventType { get; set; } = "";
    public string Result { get; set; } = "";
    public long? UserId { get; set; }
    public Guid? SessionId { get; set; }
    public Guid CorrelationId { get; set; }
    public string? ErrorCode { get; set; }
}
