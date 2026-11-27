using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MedSync.Domain.Entities;
using MedSync.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MedSync.Infrastructure.Messaging.Consumers;

/// <summary>
/// Base for all event consumers. Each message is:
///   1. skipped if this consumer already processed it (idempotency via the ProcessedMessages inbox),
///   2. retried a few times in-process for transient failures,
///   3. dead-lettered to "{queue}.dlq" if it still fails, so it is kept for inspection/replay
///      instead of being dropped.
/// </summary>
public abstract class RabbitMqConsumerBase<T> : BackgroundService
{
    public const string Exchange = "medsync.events";
    public const string DeadLetterExchange = "medsync.events.dlx";
    protected const int MaxAttempts = 3;

    protected abstract string QueueName { get; }
    protected abstract string RoutingKey { get; }
    public string DeadLetterQueueName => QueueName + ".dlq";

    private readonly ConnectionFactory _factory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger _logger;

    protected RabbitMqConsumerBase(
        ConnectionFactory factory,
        IServiceScopeFactory scopeFactory,
        ILogger logger)
    {
        _factory = factory;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await _factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Dead-letter topology: rejected messages go to the DLX and land in "{queue}.dlq".
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueBindAsync(DeadLetterQueueName, DeadLetterExchange, QueueName, cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = DeadLetterExchange,
                ["x-dead-letter-routing-key"] = QueueName
            },
            cancellationToken: stoppingToken);
        await channel.QueueBindAsync(QueueName, Exchange, RoutingKey, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var messageId = ea.BasicProperties?.MessageId ?? FallbackMessageId(body);

            var ok = await ProcessAsync(body, messageId, stoppingToken);

            if (ok)
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
            else
                // requeue: false + the queue's dead-letter arguments => message moves to the DLQ.
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    /// <summary>
    /// Handles one delivery. Returns true to acknowledge (processed or duplicate),
    /// false to dead-letter it.
    /// </summary>
    protected async Task<bool> ProcessAsync(byte[] body, string messageId, CancellationToken ct)
    {
        T message;
        try
        {
            message = JsonSerializer.Deserialize<T>(body)
                ?? throw new JsonException("Message body deserialized to null.");
        }
        catch (JsonException ex)
        {
            // Malformed message: retrying cannot help.
            _logger.LogError(ex, "Unreadable message {MessageId} on {Queue}, dead-lettering.", messageId, QueueName);
            return false;
        }

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            // Fresh scope (and DbContext) per attempt, so a failed attempt leaves nothing tracked.
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            try
            {
                if (await db.ProcessedMessages.AnyAsync(p => p.MessageId == messageId && p.Consumer == QueueName, ct))
                {
                    _logger.LogInformation("Duplicate message {MessageId} on {Queue} skipped.", messageId, QueueName);
                    return true;
                }

                // Tracked BEFORE the handler runs: if the handler saves its own changes, the
                // inbox row is committed in the same transaction (exactly-once for DB effects).
                db.ProcessedMessages.Add(new ProcessedMessage { MessageId = messageId, Consumer = QueueName });

                await HandleAsync(message, scope, ct);

                // Persists the inbox row if the handler did not save anything itself.
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (Exception ex) when (attempt < MaxAttempts && !ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Attempt {Attempt}/{Max} failed for message {MessageId} on {Queue}, retrying.",
                    attempt, MaxAttempts, messageId, QueueName);
                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Message {MessageId} on {Queue} failed after {Max} attempts, dead-lettering.",
                    messageId, QueueName, MaxAttempts);
                return false;
            }
        }

        return false;
    }

    // Messages published before MessageId existed: derive a stable id from the content.
    private static string FallbackMessageId(byte[] body) =>
        "sha256:" + Convert.ToHexString(SHA256.HashData(body));

    protected abstract Task HandleAsync(T message, IServiceScope scope, CancellationToken ct);
}
