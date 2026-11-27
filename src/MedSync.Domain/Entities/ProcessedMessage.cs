namespace MedSync.Domain.Entities;

/// <summary>
/// Inbox record: "consumer X has already handled message Y".
/// The outbox delivers at least once, so the same event can arrive twice
/// (e.g. the relay crashes after publishing but before marking the row Published).
/// Consumers check this table to skip duplicates.
/// </summary>
public class ProcessedMessage
{
    public string MessageId { get; set; } = string.Empty;
    public string Consumer { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}
