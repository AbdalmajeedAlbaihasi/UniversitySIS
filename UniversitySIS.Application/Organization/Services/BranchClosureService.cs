using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Validators;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.Application.Organization.Services;

public sealed class BranchClosureService(IBranchClosureRepository repository, IBranchClosureScope scope,
    IUniversitySettingsQueries settingsQueries, IUnitOfWork unitOfWork, TimeProvider clock) : IBranchClosureService
{
    public Task<Result> ScheduleClosureAsync(long id, ScheduleBranchClosureDto request, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ApplyAsync(id, request.RowVersion, request.EffectiveTo, token);
    }

    public Task<Result> CancelScheduledClosureAsync(long id, CancelBranchClosureDto request, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ApplyAsync(id, request.RowVersion, null, token);
    }

    private async Task<Result> ApplyAsync(long id, string version, DateOnly? effectiveTo, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (id <= 0)
            return Result.Failure(BranchClosureErrors.InvalidId);

        if (!(effectiveTo.HasValue ? scope.CanSchedule(id) : scope.CanCancel(id)))
            return Result.Failure(BranchClosureErrors.NotFound);

        var validation = BranchClosureValidator.Validate(version, effectiveTo);
        if (validation.IsFailure)
            return Result.Failure(validation.Error);

        var branch = await repository.LoadAsync(id, token);
        if (branch is null)
            return Result.Failure(BranchClosureErrors.NotFound);

        if (!branch.RowVersion.SequenceEqual(validation.Value))
            return Result.Failure(BranchClosureErrors.ConcurrencyConflict);

        var settings = await settingsQueries.GetAsync(token);
        if (settings is null || !TimeZoneInfo.TryFindSystemTimeZoneById(settings.TimeZoneId, out var zone))
            throw new InvalidOperationException("A valid university time zone is required.");

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);

        try
        {
            if (effectiveTo.HasValue)
                branch.ScheduleClosure(effectiveTo.Value, today);
            else
                branch.CancelScheduledClosure(today);
        }
        catch (BusinessRuleViolationException ex)
        {
            return Result.Failure(new Error(ex.Code, "The requested closure change is not allowed.", ErrorType.BusinessRule));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(token);
            return Result.Success();
        }
        catch (ConcurrencyException)
        {
            return Result.Failure(BranchClosureErrors.ConcurrencyConflict);
        }
    }
}
