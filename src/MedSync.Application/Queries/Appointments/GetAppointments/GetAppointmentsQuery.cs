using MediatR;
using MedSync.Contracts.Appointments;

namespace MedSync.Application.Queries.Appointments.GetAppointments;

public record GetAppointmentsQuery : IRequest<IReadOnlyList<AppointmentResponse>>;
