using MedSync.Domain.Common;
using MedSync.Domain.Entities;
using MedSync.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MedSync.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ITenantService? _tenantService;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantService? tenantService = null)
        : base(options)
    {
        _tenantService = tenantService;
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Slot> Slots => Set<Slot>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Global tenant filter for all TenantScopedEntity types
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(SoftDeletableEntity).IsAssignableFrom(entityType.ClrType))
            {
                // Combined filter: soft-delete AND tenant. Must be one HasQueryFilter call —
                // a second call would overwrite the first.
                var method = typeof(AppDbContext)
                    .GetMethod(nameof(ApplySoftDeleteFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
            else if (typeof(TenantScopedEntity).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(AppDbContext)
                    .GetMethod(nameof(ApplyTenantFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
        }

        ConfigureRelationships(modelBuilder);
    }

    private void ApplyTenantFilter<T>(ModelBuilder modelBuilder)
        where T : TenantScopedEntity
    {
        modelBuilder.Entity<T>().HasQueryFilter(
            e => _tenantService == null
              || _tenantService.TenantId == Guid.Empty
              || e.TenantId == _tenantService.TenantId);
    }

    private void ApplySoftDeleteFilter<T>(ModelBuilder modelBuilder)
        where T : SoftDeletableEntity
    {
        modelBuilder.Entity<T>().HasQueryFilter(
            e => e.DeletedAt == null
              && (_tenantService == null
                  || _tenantService.TenantId == Guid.Empty
                  || e.TenantId == _tenantService.TenantId));
    }

    private static void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasOne(u => u.Clinic)
            .WithMany(c => c.Users)
            .HasForeignKey(u => u.TenantId)
            .HasPrincipalKey(c => c.Id);

        modelBuilder.Entity<RefreshToken>()
            .HasOne(r => r.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(r => r.UserId)
            .IsRequired(false);

        modelBuilder.Entity<Doctor>()
            .HasOne(d => d.Clinic)
            .WithMany(c => c.Doctors)
            .HasForeignKey(d => d.TenantId)
            .HasPrincipalKey(c => c.Id);

        modelBuilder.Entity<Patient>()
            .HasOne(p => p.Clinic)
            .WithMany(c => c.Patients)
            .HasForeignKey(p => p.TenantId)
            .HasPrincipalKey(c => c.Id);

        modelBuilder.Entity<Slot>()
            .HasOne(s => s.Doctor)
            .WithMany(d => d.Slots)
            .HasForeignKey(s => s.DoctorId);

        modelBuilder.Entity<Slot>()
            .HasOne(s => s.Clinic)
            .WithMany(c => c.Slots)
            .HasForeignKey(s => s.TenantId)
            .HasPrincipalKey(c => c.Id);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Slot)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.SlotId);

        // One ACTIVE appointment per slot. Cancelled appointments are soft-deleted and must
        // not block the slot from being booked again (rebooking, waitlist promotion).
        modelBuilder.Entity<Appointment>()
            .HasIndex(a => a.SlotId)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        // Inbox for idempotent consumers: one row per (message, consumer).
        modelBuilder.Entity<ProcessedMessage>(b =>
        {
            b.HasKey(p => new { p.MessageId, p.Consumer });
            b.Property(p => p.MessageId).HasMaxLength(100);
            b.Property(p => p.Consumer).HasMaxLength(100);
        });

        // Optimistic concurrency on slots via Postgres' system column xmin.
        modelBuilder.Entity<Slot>()
            .Property(s => s.Version)
            .IsRowVersion();

        modelBuilder.Entity<WaitlistEntry>()
            .HasOne(w => w.Patient)
            .WithMany()
            .HasForeignKey(w => w.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WaitlistEntry>()
            .HasOne(w => w.Doctor)
            .WithMany()
            .HasForeignKey(w => w.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WaitlistEntry>()
            .HasOne(w => w.Appointment)
            .WithOne(a => a.WaitlistEntry)
            .HasForeignKey<WaitlistEntry>(w => w.AppointmentId)
            .IsRequired(false);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
