using MediatR;
using MedSync.Contracts.Patients;

namespace MedSync.Application.Queries.Patients.GetPatientById;

public record GetPatientByIdQuery(Guid Id) : IRequest<PatientResponse>;
