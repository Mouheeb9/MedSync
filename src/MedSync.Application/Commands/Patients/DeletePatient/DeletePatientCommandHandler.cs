using MediatR;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Patients.DeletePatient;

public class DeletePatientCommandHandler : IRequestHandler<DeletePatientCommand>
{
    private readonly IRepository<Patient> _patientRepo;
    private readonly IUnitOfWork _uow;

    public DeletePatientCommandHandler(IRepository<Patient> patientRepo, IUnitOfWork uow)
    {
        _patientRepo = patientRepo;
        _uow = uow;
    }

    public async Task Handle(DeletePatientCommand cmd, CancellationToken ct)
    {
        var patient = await _patientRepo.GetByIdAsync(cmd.Id, ct)
            ?? throw new KeyNotFoundException($"Patient {cmd.Id} not found.");

        patient.DeletedAt = DateTimeOffset.UtcNow;
        _patientRepo.Update(patient);
        await _uow.SaveChangesAsync(ct);
    }
}
