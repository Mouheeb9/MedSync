using MediatR;
using MedSync.Contracts.Patients;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Patients.CreatePatient;

public class CreatePatientCommandHandler : IRequestHandler<CreatePatientCommand, PatientResponse>
{
    private readonly IRepository<Patient> _patientRepo;
    private readonly IUnitOfWork _uow;
    private readonly ITenantService _tenantService;

    public CreatePatientCommandHandler(
        IRepository<Patient> patientRepo,
        IUnitOfWork uow,
        ITenantService tenantService)
    {
        _patientRepo = patientRepo;
        _uow = uow;
        _tenantService = tenantService;
    }

    public async Task<PatientResponse> Handle(CreatePatientCommand cmd, CancellationToken ct)
    {
        var patient = new Patient
        {
            TenantId = _tenantService.TenantId,
            FirstName = cmd.FirstName,
            LastName = cmd.LastName,
            Email = cmd.Email,
            Phone = cmd.Phone,
            DateOfBirth = cmd.DateOfBirth
        };

        await _patientRepo.AddAsync(patient, ct);
        await _uow.SaveChangesAsync(ct);

        return ToResponse(patient);
    }

    internal static PatientResponse ToResponse(Patient p) =>
        new(p.Id, p.FirstName, p.LastName, p.Email, p.Phone, p.DateOfBirth);
}
