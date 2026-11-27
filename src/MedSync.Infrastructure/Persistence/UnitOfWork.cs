using MedSync.Domain.Exceptions;
using MedSync.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MedSync.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // A tracked row (e.g. a slot) was changed by someone else since we loaded it.
            throw new ConcurrencyConflictException(
                "This record was changed by another request. Please reload and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Database-level backstop, e.g. a second active appointment for the same slot.
            throw new ConcurrencyConflictException(
                "This record conflicts with an existing one (it may have just been taken).", ex);
        }
    }

    public void Dispose()
        => _context.Dispose();
}
