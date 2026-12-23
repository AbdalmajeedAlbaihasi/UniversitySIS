using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Validators;

namespace UniversitySIS.Application.Organization.Services;

public sealed class UniversityService : IUniversityService
{
    private readonly IUniversityQueries _universityQueries;
    private readonly IUniversityRepository _universityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UniversityService(IUniversityQueries universityQueries,
        IUniversityRepository universityRepository, IUnitOfWork unitOfWork)
    {
        _universityQueries = universityQueries;
        _universityRepository = universityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UniversityDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var university = await _universityQueries.GetAsync(cancellationToken);

        if (university is null)
            return Result<UniversityDto>.Failure(UniversityErrors.NotFound);

        return Result<UniversityDto>.Success(university);
    }

    public async Task<Result> UpdateAsync(UpdateUniversityDto request, CancellationToken cancellationToken = default)
    {
        var validation = UpdateUniversityValidator.Validate(request);

        if (validation.IsFailure)
            return Result.Failure(validation.Error);

        var university = await _universityRepository.GetAsync(cancellationToken);

        if (university is null)
            return Result.Failure(UniversityErrors.NotFound);

        var originalVersion = validation.Value;

        if (!university.RowVersion.SequenceEqual(originalVersion))
            return Result.Failure(UniversityErrors.ConcurrencyConflict);

        _universityRepository.SetOriginalRowVersion(university, originalVersion);

        university.UpdateBasicInfo(request.NameAr.Trim(), request.NameEn.Trim());

        university.UpdateContactInfo(Normalize(request.Email), Normalize(request.PhoneNumber),
            Normalize(request.Website), Normalize(request.Address));

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (ConcurrencyException)
        {
            return Result.Failure(UniversityErrors.ConcurrencyConflict);
        }
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
