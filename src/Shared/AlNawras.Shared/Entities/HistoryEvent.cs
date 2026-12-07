namespace AlNawras.Shared.Entities;

public class HistoryEvent
{
    public ulong EventId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public ulong EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public ulong? ActorId { get; set; } // يقبل NULL للانتقالات التلقائية (G-12)
    public DateTime EventAt { get; set; } = DateTime.UtcNow;
    public string? BeforeValues { get; set; } // JSON
    public string? AfterValues { get; set; }  // JSON
    public string? IpAddress { get; set; }
    public string? Note { get; set; }
}