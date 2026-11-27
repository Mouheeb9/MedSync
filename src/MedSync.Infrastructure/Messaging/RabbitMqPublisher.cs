using System.Text;
using MedSync.Domain.Interfaces;
using RabbitMQ.Client;

namespace MedSync.Infrastructure.Messaging;

public class RabbitMqPublisher : IRabbitMqPublisher
{
    private const string Exchange = "medsync.events";
    private readonly ConnectionFactory _factory;

    public RabbitMqPublisher(ConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task PublishAsync(string routingKey, string messageId, string jsonPayload, CancellationToken ct = default)
    {
        await using var connection = await _factory.CreateConnectionAsync(ct);

        // Publisher confirms: BasicPublishAsync only completes once the broker has accepted
        // the message, and throws if it refuses it. Without this the outbox could mark an
        // event Published that the broker never stored.
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            ct);

        await channel.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: ct);

        var props = new BasicProperties
        {
            MessageId = messageId,                       // lets consumers deduplicate
            Persistent = true,                           // survive a broker restart (durable queue alone is not enough)
            ContentType = "application/json"
        };

        var body = Encoding.UTF8.GetBytes(jsonPayload);
        await channel.BasicPublishAsync(Exchange, routingKey, mandatory: false, basicProperties: props, body: body, cancellationToken: ct);
    }
}
