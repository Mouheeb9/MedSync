using MediatR;
using MedSync.Contracts.Appointments;

namespace MedSync.Application.Commands.Appointments.BookAppointment;

public record BookAppointmentCommand(
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId) : IRequest<AppointmentResponse>;
