using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Validators;

namespace UniversitySIS.Application.Organization.Services;

public sealed class UniversitySettingsService : IUniversitySettingsService
{
    private readonly IUniversitySettingsQueries _queries;
    private readonly IUniversitySettingsRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UniversitySettingsService(IUniversitySettingsQueries queries,
        IUniversitySettingsRepository repository, IUnitOfWork unitOfWork)
    {
        _queries = queries;
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UniversitySettingsDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _queries.GetAsync(cancellationToken);

        if (settings is null)
            return Result<UniversitySettingsDto>.Failure(UniversitySettingsErrors.NotFound);

        return Result<UniversitySettingsDto>.Success(settings);
    }

    public async Task<Result> UpdateAsync(UpdateUniversitySettingsDto request, CancellationToken cancellationToken = default)
    {
        var validation = UpdateUniversitySettingsValidator.Validate(request);

        if (validation.IsFailure)
            return Result.Failure(validation.Error);

        var settings = await _repository.GetAsync(cancellationToken);

        if (settings is null)
            return Result.Failure(UniversitySettingsErrors.NotFound);

        var originalVersion = validation.Value;

        if (!settings.RowVersion.SequenceEqual(originalVersion))
            return Result.Failure(UniversitySettingsErrors.ConcurrencyConflict);

        _repository.SetOriginalRowVersion(settings, originalVersion);

        settings.ChangeDefaultLanguage(request.DefaultLanguage);
        settings.ChangeTimeZone(request.TimeZoneId);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (ConcurrencyException)
        {
            return Result.Failure(UniversitySettingsErrors.ConcurrencyConflict);
        }
    }
}
