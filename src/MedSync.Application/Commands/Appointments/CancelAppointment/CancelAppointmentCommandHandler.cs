using System.Text.Json;
using MediatR;
using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Events;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Appointments.CancelAppointment;

public class CancelAppointmentCommandHandler : IRequestHandler<CancelAppointmentCommand>
{
    private readonly IRepository<Appointment> _appointmentRepo;
    private readonly IRepository<Slot> _slotRepo;
    private readonly IRepository<OutboxMessage> _outboxRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;
    private readonly ICacheService _cache;
    private readonly IQueueNotifier _queueNotifier;

    public CancelAppointmentCommandHandler(
        IRepository<Appointment> appointmentRepo,
        IRepository<Slot> slotRepo,
        IRepository<OutboxMessage> outboxRepo,
        IUnitOfWork uow,
        ITenantService tenantService,
        ICacheService cache,
        IQueueNotifier queueNotifier)
    {
        _appointmentRepo = appointmentRepo;
        _slotRepo = slotRepo;
        _outboxRepo = outboxRepo;
        _uow = uow;
        _tenantService = tenantService;
        _cache = cache;
        _queueNotifier = queueNotifier;
    }

    public async Task Handle(CancelAppointmentCommand cmd, CancellationToken ct)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(cmd.Id, ct)
            ?? throw new KeyNotFoundException($"Appointment {cmd.Id} not found.");

        if (appointment.Status == AppointmentStatus.Cancelled)
            throw new InvalidOperationException("Appointment is already cancelled.");

        var cancelledAt = DateTimeOffset.UtcNow;
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelledAt = cancelledAt;
        appointment.DeletedAt = cancelledAt;
        _appointmentRepo.Update(appointment);

        var slot = await _slotRepo.GetByIdAsync(appointment.SlotId, ct);
        if (slot is not null)
        {
            slot.IsAvailable = true;
            slot.HeldUntil = null;
            _slotRepo.Update(slot);
        }

        var slotReleasedEvent = new SlotReleasedEvent(
            appointment.SlotId, appointment.DoctorId, _tenantService.TenantId);

        await _outboxRepo.AddAsync(new OutboxMessage
        {
            TenantId = _tenantService.TenantId,
            EventType = nameof(SlotReleasedEvent),
            Payload = JsonSerializer.Serialize(slotReleasedEvent),
            Status = OutboxMessageStatus.Pending
        }, ct);

        await _uow.SaveChangesAsync(ct);

        await _cache.RemoveAsync(CacheKeys.AvailableSlots(_tenantService.TenantId), ct);
        await _queueNotifier.NotifyQueueUpdatedAsync(_tenantService.TenantId, ct);
    }
}
