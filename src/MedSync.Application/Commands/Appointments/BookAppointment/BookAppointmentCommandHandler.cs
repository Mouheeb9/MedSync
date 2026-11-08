using System.Text.Json;
using MediatR;
using MedSync.Contracts.Appointments;
using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Events;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Appointments.BookAppointment;

public class BookAppointmentCommandHandler : IRequestHandler<BookAppointmentCommand, AppointmentResponse>
{
    private readonly IRepository<Slot> _slotRepo;
    private readonly IRepository<Appointment> _appointmentRepo;
    private readonly IRepository<OutboxMessage> _outboxRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;
    private readonly ICacheService _cache;
    private readonly IQueueNotifier _queueNotifier;

    public BookAppointmentCommandHandler(
        IRepository<Slot> slotRepo,
        IRepository<Appointment> appointmentRepo,
        IRepository<OutboxMessage> outboxRepo,
        IUnitOfWork uow,
        ITenantService tenantService,
        ICacheService cache,
        IQueueNotifier queueNotifier)
    {
        _slotRepo = slotRepo;
        _appointmentRepo = appointmentRepo;
        _outboxRepo = outboxRepo;
        _uow = uow;
        _tenantService = tenantService;
        _cache = cache;
        _queueNotifier = queueNotifier;
    }

    public async Task<AppointmentResponse> Handle(BookAppointmentCommand cmd, CancellationToken ct)
    {
        var slot = await _slotRepo.GetByIdAsync(cmd.SlotId, ct)
            ?? throw new KeyNotFoundException($"Slot {cmd.SlotId} not found.");

        if (!slot.IsAvailable)
            throw new InvalidOperationException("Slot is not available.");

        slot.IsAvailable = false;
        _slotRepo.Update(slot);

        var appointment = new Appointment
        {
            TenantId = _tenantService.TenantId,
            PatientId = cmd.PatientId,
            DoctorId = cmd.DoctorId,
            SlotId = cmd.SlotId,
            Status = AppointmentStatus.Confirmed,
            BookedAt = DateTimeOffset.UtcNow
        };
        await _appointmentRepo.AddAsync(appointment, ct);

        var domainEvent = new AppointmentBookedEvent(
            appointment.Id, cmd.PatientId, cmd.DoctorId,
            cmd.SlotId, _tenantService.TenantId, appointment.BookedAt,
            slot.StartTime);

        await _outboxRepo.AddAsync(new OutboxMessage
        {
            TenantId = _tenantService.TenantId,
            EventType = nameof(AppointmentBookedEvent),
            Payload = JsonSerializer.Serialize(domainEvent),
            Status = OutboxMessageStatus.Pending
        }, ct);

        await _uow.SaveChangesAsync(ct);

        await _cache.RemoveAsync(CacheKeys.AvailableSlots(_tenantService.TenantId), ct);
        await _queueNotifier.NotifyQueueUpdatedAsync(_tenantService.TenantId, ct);

        return ToResponse(appointment);
    }

    internal static AppointmentResponse ToResponse(Appointment a) =>
        new(a.Id, a.PatientId, a.DoctorId, a.SlotId, a.Status.ToString(), a.BookedAt, a.CancelledAt);
}
