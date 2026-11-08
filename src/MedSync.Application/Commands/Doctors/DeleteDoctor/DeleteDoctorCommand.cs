using MediatR;

namespace MedSync.Application.Commands.Doctors.DeleteDoctor;

public record DeleteDoctorCommand(Guid Id) : IRequest;
