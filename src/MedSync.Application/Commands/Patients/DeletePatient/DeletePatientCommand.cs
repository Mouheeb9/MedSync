using MediatR;

namespace MedSync.Application.Commands.Patients.DeletePatient;

public record DeletePatientCommand(Guid Id) : IRequest;
