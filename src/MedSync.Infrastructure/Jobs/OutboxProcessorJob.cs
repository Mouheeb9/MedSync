using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Events;
using MedSync.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MedSync.Infrastructure.Jobs;

public class OutboxProcessorJob
{
    private readonly IRepository<OutboxMessage> _outboxRepo;
    private readonly IUnitOfWork _uow;
    private readonly IRabbitMqPublisher _publisher;
    private readonly ILogger<OutboxProcessorJob> _logger;

    public OutboxProcessorJob(
        IRepository<OutboxMessage> outboxRepo,
        IUnitOfWork uow,
        IRabbitMqPublisher publisher,
        ILogger<OutboxProcessorJob> logger)
    {
        _outboxRepo = outboxRepo;
        _uow = uow;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        // Failed rows must be picked up again, otherwise one broker hiccup leaves an event
        // stuck forever and the retry limit below never comes into play.
        var pending = await _outboxRepo.FindAsync(
            m => (m.Status == OutboxMessageStatus.Pending || m.Status == OutboxMessageStatus.Failed)
              && m.RetryCount < 5);

        if (!pending.Any()) return;

        foreach (var message in pending)
        {
            try
            {
                var routingKey = ToRoutingKey(message.EventType);
                await _publisher.PublishAsync(routingKey, message.Id.ToString(), message.Payload);

                message.Status = OutboxMessageStatus.Published;
                message.ProcessedAt = DateTimeOffset.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish outbox message {Id} ({EventType})", message.Id, message.EventType);
                message.RetryCount++;
                message.Error = ex.Message;
                message.Status = message.RetryCount >= 5
                    ? OutboxMessageStatus.Abandoned
                    : OutboxMessageStatus.Failed;
            }

            _outboxRepo.Update(message);
        }

        await _uow.SaveChangesAsync();
    }

    private static string ToRoutingKey(string eventType) => eventType switch
    {
        nameof(AppointmentBookedEvent) => "appointment.booked",
        nameof(AppointmentCancelledEvent) => "appointment.cancelled",
        nameof(SlotReleasedEvent) => "slot.released",
        _ => eventType.ToLowerInvariant()
    };
}
