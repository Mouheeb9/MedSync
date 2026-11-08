using MediatR;
using MedSync.Application.Commands.Appointments.BookAppointment;
using MedSync.Contracts.Appointments;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Appointments.GetAppointments;

public class GetAppointmentsQueryHandler : IRequestHandler<GetAppointmentsQuery, IReadOnlyList<AppointmentResponse>>
{
    private readonly IRepository<Appointment> _appointmentRepo;

    public GetAppointmentsQueryHandler(IRepository<Appointment> appointmentRepo)
    {
        _appointmentRepo = appointmentRepo;
    }

    public async Task<IReadOnlyList<AppointmentResponse>> Handle(GetAppointmentsQuery query, CancellationToken ct)
    {
        var appointments = await _appointmentRepo.GetAllAsync(ct);
        return appointments.Select(BookAppointmentCommandHandler.ToResponse).ToList();
    }
}
