using MediatR;
using MedSync.Application.Commands.Doctors.CreateDoctor;
using MedSync.Contracts.Doctors;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Doctors.GetDoctors;

public class GetDoctorsQueryHandler : IRequestHandler<GetDoctorsQuery, IReadOnlyList<DoctorResponse>>
{
    private readonly IRepository<Doctor> _doctorRepo;

    public GetDoctorsQueryHandler(IRepository<Doctor> doctorRepo)
    {
        _doctorRepo = doctorRepo;
    }

    public async Task<IReadOnlyList<DoctorResponse>> Handle(GetDoctorsQuery query, CancellationToken ct)
    {
        var doctors = await _doctorRepo.GetAllAsync(ct);
        return doctors.Select(CreateDoctorCommandHandler.ToResponse).ToList();
    }
}
