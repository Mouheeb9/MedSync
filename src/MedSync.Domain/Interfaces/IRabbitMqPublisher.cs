namespace MedSync.Domain.Interfaces;

public interface IRabbitMqPublisher
{
    Task PublishAsync(string routingKey, string jsonPayload, CancellationToken ct = default);
}
