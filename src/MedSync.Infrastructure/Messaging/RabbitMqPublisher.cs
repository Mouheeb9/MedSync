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

    public async Task PublishAsync(string routingKey, string jsonPayload, CancellationToken ct = default)
    {
        await using var connection = await _factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: ct);

        var body = Encoding.UTF8.GetBytes(jsonPayload);
        await channel.BasicPublishAsync(Exchange, routingKey, body, ct);
    }
}
