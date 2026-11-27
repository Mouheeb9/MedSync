using Hangfire;
using MedSync.Domain.Events;
using MedSync.Domain.Interfaces;
using MedSync.Infrastructure.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace MedSync.Infrastructure.Messaging.Consumers;

public class NotificationConsumer : RabbitMqConsumerBase<AppointmentBookedEvent>
{
    protected override string QueueName => "appointment.booked";
    protected override string RoutingKey => "appointment.booked";

    public NotificationConsumer(
        ConnectionFactory factory,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationConsumer> logger)
        : base(factory, scopeFactory, logger) { }

    protected override async Task HandleAsync(
        AppointmentBookedEvent message,
        IServiceScope scope,
        CancellationToken ct)
    {
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var jobClient = scope.ServiceProvider.GetRequiredService<IBackgroundJobClient>();

        await notificationService.SendAsync(
            to: $"patient-{message.PatientId}@medsync.local",
            subject: "Appointment Confirmed",
            body: $"Your appointment (ID: {message.AppointmentId}) has been confirmed for {message.SlotStartTime:f}.",
            ct: ct);

        var reminderAt = message.SlotStartTime.AddHours(-24);
        if (reminderAt > DateTimeOffset.UtcNow)
            jobClient.Schedule<ReminderJob>(
                job => job.RunAsync(message.AppointmentId, message.TenantId),
                reminderAt);

        var noShowAt = message.SlotStartTime.AddMinutes(30);
        if (noShowAt > DateTimeOffset.UtcNow)
            jobClient.Schedule<NoShowDetectionJob>(
                job => job.RunAsync(message.AppointmentId),
                noShowAt);
    }
}
