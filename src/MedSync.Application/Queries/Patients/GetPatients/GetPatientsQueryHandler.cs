using MediatR;
using MedSync.Application.Commands.Patients.CreatePatient;
using MedSync.Contracts.Patients;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Patients.GetPatients;

public class GetPatientsQueryHandler : IRequestHandler<GetPatientsQuery, IReadOnlyList<PatientResponse>>
{
    private readonly IRepository<Patient> _patientRepo;

    public GetPatientsQueryHandler(IRepository<Patient> patientRepo)
    {
        _patientRepo = patientRepo;
    }

    public async Task<IReadOnlyList<PatientResponse>> Handle(GetPatientsQuery query, CancellationToken ct)
    {
        var patients = await _patientRepo.GetAllAsync(ct);
        return patients.Select(CreatePatientCommandHandler.ToResponse).ToList();
    }
}
