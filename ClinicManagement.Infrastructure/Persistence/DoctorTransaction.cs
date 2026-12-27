using ClinicManagement.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Persistence;

// The one place that knows how to run a queue/clinical change safely.
//
//  1. Start a transaction.
//  2. Lock the DOCTOR's row. Everything that changes one doctor's queue (check-in, call, absent, rejoin,
//     cancel, start, complete) takes this same lock first, so those actions line up one after another
//     instead of running at the same time. That is what stops two patients getting the same token.
//  3. Run the real work (checks + writes).
//  4. Commit if it succeeded; roll everything back if it did not.
//
// The lock is released when the transaction ends, so keep the work short (never wait for a person inside it).
internal static class DoctorTransaction
{
    private const int MaxAttempts = 3;

    public static async Task<OpResult<T>> RunAsync<T>(
        ClinicDbContext db, int? lockDoctorId, Func<Task<OpResult<T>>> work)
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                if (lockDoctorId is int doctorId)
                {
                    // A harmless update takes an exclusive row lock until the transaction ends.
                    var locked = await db.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE Doctors SET IsActive = IsActive WHERE Id = {doctorId}");
                    if (locked == 0)
                    {
                        await tx.RollbackAsync();
                        return OpResult<T>.Fail(Outcome.NotFound, "Doctor profile not found.");
                    }
                }

                var result = await work();
                if (result.IsSuccess) await tx.CommitAsync();
                else await tx.RollbackAsync();
                return result;
            }
            catch (DbUpdateConcurrencyException)
            {
                await SafeRollbackAsync(tx);
                db.ChangeTracker.Clear();
                return OpResult<T>.Fail(Outcome.Conflict,
                    "This record was changed by someone else. Refresh the page and try again.");
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                await SafeRollbackAsync(tx);
                db.ChangeTracker.Clear();
                return OpResult<T>.Fail(Outcome.Conflict,
                    "A conflicting record already exists. Refresh and try again.");
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                // SQL Server chose this transaction as a deadlock victim. Try again a limited number of times.
                await SafeRollbackAsync(tx);
                db.ChangeTracker.Clear();
                if (attempt >= MaxAttempts)
                    return OpResult<T>.Fail(Outcome.Conflict, "The clinic is busy. Refresh and retry.");
            }
            catch
            {
                await SafeRollbackAsync(tx);
                throw;
            }
        }
    }

    private static async Task SafeRollbackAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx)
    {
        try { await tx.RollbackAsync(); } catch { /* the connection may already have rolled it back */ }
    }

    internal static bool IsUniqueViolation(Exception ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };

    private static bool IsDeadlock(Exception ex) =>
        ex is SqlException { Number: 1205 } || ex.InnerException is SqlException { Number: 1205 };
}
