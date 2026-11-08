using MediatR;

namespace MedSync.Application.Commands.Appointments.CancelAppointment;

public record CancelAppointmentCommand(Guid Id) : IRequest;
