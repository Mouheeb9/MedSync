using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MedSync.Infrastructure.Jobs;

public class NoShowDetectionJob
{
    private readonly IRepository<Appointment> _appointmentRepo;
    private readonly IUnitOfWork _uow;
    private readonly IQueueNotifier _queueNotifier;
    private readonly ILogger<NoShowDetectionJob> _logger;

    public NoShowDetectionJob(
        IRepository<Appointment> appointmentRepo,
        IUnitOfWork uow,
        IQueueNotifier queueNotifier,
        ILogger<NoShowDetectionJob> logger)
    {
        _appointmentRepo = appointmentRepo;
        _uow = uow;
        _queueNotifier = queueNotifier;
        _logger = logger;
    }

    public async Task RunAsync(Guid appointmentId)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId);
        if (appointment is null) return;

        if (appointment.Status is not (AppointmentStatus.Confirmed
            or AppointmentStatus.Reminded
            or AppointmentStatus.InProgress))
            return;

        appointment.Status = AppointmentStatus.NoShow;
        _appointmentRepo.Update(appointment);
        await _uow.SaveChangesAsync();

        await _queueNotifier.NotifyQueueUpdatedAsync(appointment.TenantId);

        _logger.LogInformation("NoShowDetectionJob: appointment {Id} marked as NoShow.", appointmentId);
    }
}
