using FluentAssertions;
using MedSync.Application.Commands.Appointments.BookAppointment;
using MedSync.Application.Commands.Appointments.CancelAppointment;
using MedSync.Domain.Entities;
using MedSync.Domain.Enums;
using MedSync.Domain.Exceptions;
using MedSync.Domain.Interfaces;
using MedSync.Infrastructure.Persistence;
using MedSync.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace MedSync.IntegrationTests;

/// <summary>
/// Runs the real booking/cancel handlers against a real PostgreSQL (Testcontainers),
/// so the concurrency token and the filtered unique index are actually exercised.
/// </summary>
public class SlotBookingConcurrencyTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("postgres:16").Build();
    private readonly Guid _tenantId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        await using var db = NewContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _pg.DisposeAsync().AsTask();

    [Fact]
    public async Task Parallel_bookings_of_one_slot_produce_exactly_one_appointment()
    {
        var (doctorId, patientId, slotId) = await SeedAsync();
        const int attempts = 25;

        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, attempts).Select(_ => Task.Run(async () =>
        {
            start.Wait();
            await using var db = NewContext();
            try
            {
                await NewBookHandler(db).Handle(new BookAppointmentCommand(patientId, doctorId, slotId), default);
                return "ok";
            }
            catch (InvalidOperationException) // "Slot is not available." or ConcurrencyConflictException
            {
                return "conflict";
            }
        })).ToList();

        start.Set();
        var results = await Task.WhenAll(tasks);

        results.Count(r => r == "ok").Should().Be(1);
        results.Count(r => r == "conflict").Should().Be(attempts - 1);

        await using var check = NewContext();
        (await check.Appointments.CountAsync(a => a.SlotId == slotId)).Should().Be(1);
        (await check.Slots.SingleAsync(s => s.Id == slotId)).IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task Stale_slot_update_is_rejected_by_the_concurrency_token()
    {
        var (_, _, slotId) = await SeedAsync();

        // Two requests load the same slot while it is still free...
        await using var first = NewContext();
        await using var second = NewContext();
        var a = await first.Slots.SingleAsync(s => s.Id == slotId);
        var b = await second.Slots.SingleAsync(s => s.Id == slotId);

        // ...the first one claims it...
        a.IsAvailable = false;
        await new UnitOfWork(first).SaveChangesAsync();

        // ...and the second one, working from stale data, must not overwrite it.
        b.IsAvailable = false;
        var act = () => new UnitOfWork(second).SaveChangesAsync();
        await act.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task Database_refuses_a_second_active_appointment_for_the_same_slot()
    {
        var (doctorId, patientId, slotId) = await SeedAsync();

        await using var db = NewContext();
        await NewBookHandler(db).Handle(new BookAppointmentCommand(patientId, doctorId, slotId), default);

        // Bypass the handler's checks entirely: the index is the last line of defence.
        await using var raw = NewContext();
        raw.Appointments.Add(new Appointment
        {
            TenantId = _tenantId, PatientId = patientId, DoctorId = doctorId, SlotId = slotId,
            Status = AppointmentStatus.Confirmed
        });
        var act = () => new UnitOfWork(raw).SaveChangesAsync();
        await act.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task Cancelled_slot_can_be_booked_again()
    {
        var (doctorId, patientId, slotId) = await SeedAsync();

        Guid firstId;
        await using (var db = NewContext())
            firstId = (await NewBookHandler(db).Handle(new BookAppointmentCommand(patientId, doctorId, slotId), default)).Id;

        await using (var db = NewContext())
            await NewCancelHandler(db).Handle(new CancelAppointmentCommand(firstId), default);

        await using (var db = NewContext())
        {
            var rebooked = await NewBookHandler(db).Handle(new BookAppointmentCommand(patientId, doctorId, slotId), default);
            rebooked.Status.Should().Be(nameof(AppointmentStatus.Confirmed));
        }

        // History is kept: one cancelled (soft-deleted) row plus one active row.
        await using var check = NewContext();
        var all = await check.Appointments.IgnoreQueryFilters().Where(a => a.SlotId == slotId).ToListAsync();
        all.Should().HaveCount(2);
        all.Count(a => a.DeletedAt == null).Should().Be(1);
    }

    // ---------- helpers ----------

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_pg.GetConnectionString()).Options,
            new FixedTenant(_tenantId));

    private async Task<(Guid doctorId, Guid patientId, Guid slotId)> SeedAsync()
    {
        await using var db = NewContext();
        if (!await db.Clinics.AnyAsync(c => c.Id == _tenantId))
            db.Clinics.Add(new Clinic { Id = _tenantId, Name = "Test Clinic", Email = "c@test", Phone = "1" });

        var doctor = new Doctor { TenantId = _tenantId, FirstName = "D", LastName = "D", Specialization = "GP" };
        var patient = new Patient { TenantId = _tenantId, FirstName = "P", LastName = "P" };
        var start = DateTimeOffset.UtcNow.AddDays(2);
        var slot = new Slot { TenantId = _tenantId, DoctorId = doctor.Id, StartTime = start, EndTime = start.AddMinutes(30) };

        db.AddRange(doctor, patient, slot);
        await db.SaveChangesAsync();
        return (doctor.Id, patient.Id, slot.Id);
    }

    private BookAppointmentCommandHandler NewBookHandler(AppDbContext db) => new(
        new Repository<Slot>(db), new Repository<Appointment>(db), new Repository<OutboxMessage>(db),
        new UnitOfWork(db), new FixedTenant(_tenantId), new NoopCache(), new NoopNotifier());

    private CancelAppointmentCommandHandler NewCancelHandler(AppDbContext db) => new(
        new Repository<Appointment>(db), new Repository<Slot>(db), new Repository<OutboxMessage>(db),
        new UnitOfWork(db), new FixedTenant(_tenantId), new NoopCache(), new NoopNotifier());

    private sealed class FixedTenant(Guid tenantId) : ITenantService
    {
        public Guid TenantId => tenantId;
        public Guid UserId => Guid.Empty;
        public string UserRole => "Admin";
    }

    private sealed class NoopCache : ICacheService
    {
        public Task<T?> GetAsync<T>(string key, CancellationToken ct = default) => Task.FromResult(default(T));
        public Task SetAsync<T>(string key, T value, TimeSpan expiry, CancellationToken ct = default) => Task.CompletedTask;
        public Task RemoveAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class NoopNotifier : IQueueNotifier
    {
        public Task NotifyQueueUpdatedAsync(Guid tenantId, CancellationToken ct = default) => Task.CompletedTask;
    }
}
