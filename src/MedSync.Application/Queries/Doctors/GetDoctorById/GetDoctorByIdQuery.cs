using MediatR;
using MedSync.Contracts.Doctors;

namespace MedSync.Application.Queries.Doctors.GetDoctorById;

public record GetDoctorByIdQuery(Guid Id) : IRequest<DoctorResponse>;
