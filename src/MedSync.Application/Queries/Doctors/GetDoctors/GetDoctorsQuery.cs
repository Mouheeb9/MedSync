using MediatR;
using MedSync.Contracts.Doctors;

namespace MedSync.Application.Queries.Doctors.GetDoctors;

public record GetDoctorsQuery : IRequest<IReadOnlyList<DoctorResponse>>;
