using MediatR;
using MedSync.Application.Commands.Doctors.CreateDoctor;
using MedSync.Contracts.Doctors;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Doctors.GetDoctorById;

public class GetDoctorByIdQueryHandler : IRequestHandler<GetDoctorByIdQuery, DoctorResponse>
{
    private readonly IRepository<Doctor> _doctorRepo;

    public GetDoctorByIdQueryHandler(IRepository<Doctor> doctorRepo)
    {
        _doctorRepo = doctorRepo;
    }

    public async Task<DoctorResponse> Handle(GetDoctorByIdQuery query, CancellationToken ct)
    {
        var doctor = await _doctorRepo.GetByIdAsync(query.Id, ct)
            ?? throw new KeyNotFoundException($"Doctor {query.Id} not found.");

        return CreateDoctorCommandHandler.ToResponse(doctor);
    }
}
