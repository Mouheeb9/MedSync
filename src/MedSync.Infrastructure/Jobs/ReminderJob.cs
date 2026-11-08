using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace MedSync.Infrastructure.Jobs;

public class ReminderJob
{
    private readonly IRepository<Appointment> _appointmentRepo;
    private readonly IRepository<Patient> _patientRepo;
    private readonly INotificationService _notificationService;
    private readonly ILogger<ReminderJob> _logger;

    public ReminderJob(
        IRepository<Appointment> appointmentRepo,
        IRepository<Patient> patientRepo,
        INotificationService notificationService,
        ILogger<ReminderJob> logger)
    {
        _appointmentRepo = appointmentRepo;
        _patientRepo = patientRepo;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task RunAsync(Guid appointmentId, Guid tenantId)
    {
        var appointment = await _appointmentRepo.GetByIdAsync(appointmentId);
        if (appointment is null)
        {
            _logger.LogWarning("ReminderJob: appointment {Id} not found or already cancelled.", appointmentId);
            return;
        }

        var patients = await _patientRepo.FindAsync(p => p.Id == appointment.PatientId && p.TenantId == tenantId);
        var patient = patients.FirstOrDefault();
        if (patient is null) return;

        await _notificationService.SendAsync(
            to: patient.Email,
            subject: "Appointment Reminder",
            body: $"Hi {patient.FirstName}, this is a reminder for your appointment tomorrow (ID: {appointmentId}).");

        await _notificationService.SendSmsAsync(
            to: patient.Phone,
            message: $"MedSync reminder: you have an appointment tomorrow. ID: {appointmentId}.");
    }
}
