using MediatR;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;

namespace MedSync.Application.Commands.Doctors.DeleteDoctor;

public class DeleteDoctorCommandHandler : IRequestHandler<DeleteDoctorCommand>
{
    private readonly IRepository<Doctor> _doctorRepo;
    private readonly IUnitOfWork _uow;

    public DeleteDoctorCommandHandler(IRepository<Doctor> doctorRepo, IUnitOfWork uow)
    {
        _doctorRepo = doctorRepo;
        _uow = uow;
    }

    public async Task Handle(DeleteDoctorCommand cmd, CancellationToken ct)
    {
        var doctor = await _doctorRepo.GetByIdAsync(cmd.Id, ct)
            ?? throw new KeyNotFoundException($"Doctor {cmd.Id} not found.");

        doctor.DeletedAt = DateTimeOffset.UtcNow;
        _doctorRepo.Update(doctor);
        await _uow.SaveChangesAsync(ct);
    }
}
