using MediatR;
using MedSync.Contracts.Appointments;

namespace MedSync.Application.Queries.Appointments.GetAppointmentById;

public record GetAppointmentByIdQuery(Guid Id) : IRequest<AppointmentResponse>;
