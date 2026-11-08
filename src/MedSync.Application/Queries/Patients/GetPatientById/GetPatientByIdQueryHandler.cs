using MediatR;
using MedSync.Application.Commands.Patients.CreatePatient;
using MedSync.Contracts.Patients;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Queries.Patients.GetPatientById;

public class GetPatientByIdQueryHandler : IRequestHandler<GetPatientByIdQuery, PatientResponse>
{
    private readonly IRepository<Patient> _patientRepo;

    public GetPatientByIdQueryHandler(IRepository<Patient> patientRepo)
    {
        _patientRepo = patientRepo;
    }

    public async Task<PatientResponse> Handle(GetPatientByIdQuery query, CancellationToken ct)
    {
        var patient = await _patientRepo.GetByIdAsync(query.Id, ct)
            ?? throw new KeyNotFoundException($"Patient {query.Id} not found.");

        return CreatePatientCommandHandler.ToResponse(patient);
    }
}
