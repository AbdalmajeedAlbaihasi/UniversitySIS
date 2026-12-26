using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Domain.Organization.Services;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

public sealed class MainBranchTransferStore(UniversityDbContext db, TimeProvider clock) : IMainBranchTransferStore
{
    public async Task<Result> TransferAsync(TransferMainBranchDto request, CancellationToken token)
    {
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction != null)
            throw new InvalidOperationException("The transfer requires its own clean unit of work.");

        if (db.ChangeTracker.Entries<Branch>().Any(e => e.Entity.Id == request.CurrentBranchId || e.Entity.Id == request.TargetBranchId))
            throw new InvalidOperationException("The transfer requires fresh branch data.");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var branches = await db.Set<Branch>().AsNoTracking()
            .Where(b => b.UniversityId == University.SingleUniversityId &&
                (b.Id == request.CurrentBranchId || b.Id == request.TargetBranchId)).ToListAsync(token);

        var current = branches.SingleOrDefault(b => b.Id == request.CurrentBranchId);
        var target = branches.SingleOrDefault(b => b.Id == request.TargetBranchId);
        if (current is null || target is null)
            return Result.Failure(new Error("Branch.NotFound", "Branch was not found.", ErrorType.NotFound));

        if (Convert.ToBase64String(current.RowVersion) != request.CurrentRowVersion ||
            Convert.ToBase64String(target.RowVersion) != request.TargetRowVersion)
            return Conflict();

        var zoneId = await db.Set<UniversitySettings>().AsNoTracking()
            .Where(s => s.Id == University.SingleUniversityId).Select(s => s.TimeZoneId).SingleAsync(token);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);

        try
        {
            MainBranchTransfer.Apply(current, target, today);
            await SaveStatusAsync(current, token);
            await SaveStatusAsync(target, token);
            await transaction.CommitAsync(token);
            return Result.Success();
        }
        catch (BusinessRuleViolationException ex)
        {
            return Result.Failure(new Error(ex.Code, "The requested transfer is not allowed.", ErrorType.BusinessRule));
        }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        catch (ConcurrencyException) { return Conflict(); }
        finally
        {
            db.Entry(current).State = EntityState.Detached;
            db.Entry(target).State = EntityState.Detached;
        }
    }

    private async Task SaveStatusAsync(Branch branch, CancellationToken token)
    {
        var entry = db.Entry(branch);
        entry.State = EntityState.Unchanged;
        var status = entry.Property(b => b.IsMain);
        status.OriginalValue = !branch.IsMain;
        status.IsModified = true;
        await db.SaveChangesAsync(token);
    }

    private static Result Conflict() => Result.Failure(new Error("Branch.ConcurrencyConflict",
        "A branch changed. Reload both branches and retry.", ErrorType.Conflict));
}
