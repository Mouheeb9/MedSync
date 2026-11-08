using MediatR;
using MedSync.Contracts.Patients;

namespace MedSync.Application.Queries.Patients.GetPatients;

public record GetPatientsQuery : IRequest<IReadOnlyList<PatientResponse>>;
