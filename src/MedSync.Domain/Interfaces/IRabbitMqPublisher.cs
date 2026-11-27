namespace MedSync.Domain.Interfaces;

public interface IRabbitMqPublisher
{
    /// <param name="messageId">Stable id for the event (the outbox row id), used by consumers to detect duplicates.</param>
    Task PublishAsync(string routingKey, string messageId, string jsonPayload, CancellationToken ct = default);
}
