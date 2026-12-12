using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace HospitalManagement.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly HospitalManagementDbContext _dbContext;

    private IDbContextTransaction? _transaction;

    public UnitOfWork(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        _dbContext.EnsureSchedulingScopeCanWrite();
        if (_transaction is not null)
        {
            throw new InvalidOperationException(
                "A transaction is already active.");
        }

        _transaction = await _dbContext.Database.BeginTransactionAsync(
            cancellationToken);
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception) when (exception.Entries.Any(entry =>
            entry.Metadata.GetTableName() == "AppointmentRequests"))
        {
            throw new TriageWriteConflictException(exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_UserAccounts_Email_Value"
        })
        {
            throw new AccountEmailConflictException(exception);
        }
    }

    public async Task CommitTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException(
                "No active transaction exists.");
        }

        if (_dbContext.HasGuardedSchedulingWrite)
        {
            try
            {
                _dbContext.ValidateSchedulingCommit();
                await _transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                // A transport failure can leave the commit outcome unknown. Preserve the original exception.
                try
                {
                    await RollbackTransactionAsync(CancellationToken.None);
                }
                catch
                {
                    // Rollback is best effort after a failed commit.
                }

                throw;
            }

            var committed = _transaction;
            _transaction = null;
            _dbContext.CompleteGuardedSchedulingWrite();
            await committed.DisposeAsync();
            return;
        }

        await _transaction.CommitAsync(cancellationToken);

        await _transaction.DisposeAsync();

        _transaction = null;
    }

    public async Task RollbackTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
        {
            return;
        }

        if (_dbContext.HasGuardedSchedulingWrite)
        {
            var failed = _transaction;
            _transaction = null;
            _dbContext.RetireSchedulingScope();
            try
            {
                await failed.RollbackAsync(cancellationToken);
            }
            finally
            {
                await failed.DisposeAsync();
            }

            return;
        }

        await _transaction.RollbackAsync(cancellationToken);

        await _transaction.DisposeAsync();

        _transaction = null;
    }
}
