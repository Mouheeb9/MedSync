using System.Text.Json;
using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Events;
using MedSync.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace MedSync.Infrastructure.Messaging.Consumers;

public class WaitlistConsumer : RabbitMqConsumerBase<SlotReleasedEvent>
{
    protected override string QueueName => "slot.released";
    protected override string RoutingKey => "slot.released";

    public WaitlistConsumer(
        ConnectionFactory factory,
        IServiceScopeFactory scopeFactory,
        ILogger<WaitlistConsumer> logger)
        : base(factory, scopeFactory, logger) { }

    protected override async Task HandleAsync(
        SlotReleasedEvent message,
        IServiceScope scope,
        CancellationToken ct)
    {
        var waitlistRepo = scope.ServiceProvider.GetRequiredService<IRepository<WaitlistEntry>>();
        var appointmentRepo = scope.ServiceProvider.GetRequiredService<IRepository<Appointment>>();
        var slotRepo = scope.ServiceProvider.GetRequiredService<IRepository<Slot>>();
        var outboxRepo = scope.ServiceProvider.GetRequiredService<IRepository<OutboxMessage>>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var entries = await waitlistRepo.FindAsync(
            w => w.TenantId == message.TenantId
              && w.DoctorId == message.DoctorId
              && !w.IsPromoted, ct);

        var next = entries.OrderBy(w => w.Position).FirstOrDefault();
        if (next is null) return;

        var slot = await slotRepo.GetByIdAsync(message.SlotId, ct);
        if (slot is null || !slot.IsAvailable) return;

        slot.IsAvailable = false;
        slotRepo.Update(slot);

        var appointment = new Appointment
        {
            TenantId = message.TenantId,
            PatientId = next.PatientId,
            DoctorId = message.DoctorId,
            SlotId = message.SlotId,
            Status = AppointmentStatus.Confirmed,
            BookedAt = DateTimeOffset.UtcNow
        };
        await appointmentRepo.AddAsync(appointment, ct);

        next.IsPromoted = true;
        next.PromotedAt = DateTimeOffset.UtcNow;
        next.AppointmentId = appointment.Id;
        waitlistRepo.Update(next);

        var bookedEvent = new AppointmentBookedEvent(
            appointment.Id, next.PatientId, message.DoctorId,
            message.SlotId, message.TenantId, appointment.BookedAt,
            slot.StartTime);

        await outboxRepo.AddAsync(new OutboxMessage
        {
            TenantId = message.TenantId,
            EventType = nameof(AppointmentBookedEvent),
            Payload = JsonSerializer.Serialize(bookedEvent),
            Status = OutboxMessageStatus.Pending
        }, ct);

        await uow.SaveChangesAsync(ct);
    }
}
