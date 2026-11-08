using MediatR;
using MedSync.Application.Commands.Appointments.BookAppointment;
using MedSync.Contracts.Appointments;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Appointments.GetAppointmentById;

public class GetAppointmentByIdQueryHandler : IRequestHandler<GetAppointmentByIdQuery, AppointmentResponse>
{
    private readonly IRepository<Appointment> _appointmentRepo;

    public GetAppointmentByIdQueryHandler(IRepository<Appointment> appointmentRepo)
    {
        _appointmentRepo = appointmentRepo;
    }

    public async Task<AppointmentResponse> Handle(GetAppointmentByIdQuery query, CancellationToken ct)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(query.Id, ct)
            ?? throw new KeyNotFoundException($"Appointment {query.Id} not found.");

        return BookAppointmentCommandHandler.ToResponse(appointment);
    }
}
