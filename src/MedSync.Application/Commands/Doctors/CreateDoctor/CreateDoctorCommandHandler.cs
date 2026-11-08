using MediatR;
using MedSync.Contracts.Doctors;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Doctors.CreateDoctor;

public class CreateDoctorCommandHandler : IRequestHandler<CreateDoctorCommand, DoctorResponse>
{
    private readonly IRepository<Doctor> _doctorRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;

    public CreateDoctorCommandHandler(
        IRepository<Doctor> doctorRepo,
        IUnitOfWork uow,
        ITenantService tenantService)
    {
        _doctorRepo = doctorRepo;
        _uow = uow;
        _tenantService = tenantService;
    }

    public async Task<DoctorResponse> Handle(CreateDoctorCommand cmd, CancellationToken ct)
    {
        var doctor = new Doctor
        {
            TenantId = _tenantService.TenantId,
            FirstName = cmd.FirstName,
            LastName = cmd.LastName,
            Specialization = cmd.Specialization,
            Email = cmd.Email,
            Phone = cmd.Phone
        };

        await _doctorRepo.AddAsync(doctor, ct);
        await _uow.SaveChangesAsync(ct);

        return ToResponse(doctor);
    }

    internal static DoctorResponse ToResponse(Doctor d) =>
        new(d.Id, d.FirstName, d.LastName, d.Specialization, d.Email, d.Phone);
}
