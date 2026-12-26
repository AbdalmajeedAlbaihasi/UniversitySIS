using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Exceptions;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Validators;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Services;

public sealed class BranchService : IBranchService
{
    private readonly IBranchQueries _queries;
    private readonly IBranchRepository _repository;
    private readonly IBranchReadScope _readScope;
    private readonly IBranchWriteScope _writeScope;
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationLimits _limits;

    public BranchService(IBranchQueries queries, IBranchRepository repository,
        IBranchReadScope readScope, IBranchWriteScope writeScope,
        IUnitOfWork unitOfWork, PaginationLimits limits)
    {
        _queries = queries;
        _repository = repository;
        _readScope = readScope;
        _writeScope = writeScope;
        _unitOfWork = unitOfWork;
        _limits = limits;
    }

    public async Task<Result<PagedResult<BranchListItemDto>>> GetPagedAsync(
        BranchQueryRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!HasReadAccess())
            return Result<PagedResult<BranchListItemDto>>.Failure(BranchErrors.AccessDenied);

        var errors = new List<FieldError>();

        if (request.Search?.Trim().Length > Branch.NameMaxLength)
            errors.Add(new FieldError("search", "Validation.MaxLength", "Search cannot exceed 200 characters."));

        if (request.City?.Trim().Length > Branch.CityMaxLength)
            errors.Add(new FieldError("city", "Validation.MaxLength", "City cannot exceed 100 characters."));

        if (errors.Count > 0)
        {
            return Result<PagedResult<BranchListItemDto>>.Failure(
                new Error("Validation.Failed", "Invalid search parameters.", ErrorType.Validation, errors));
        }

        var offset = request.GetOffset(_limits.Maximum);

        if (offset.IsFailure)
            return Result<PagedResult<BranchListItemDto>>.Failure(offset.Error);

        var branches = await _queries.GetPagedAsync(request, offset.Value, cancellationToken);

        return Result<PagedResult<BranchListItemDto>>.Success(branches);
    }

    public async Task<Result<BranchDetailsDto>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        if (!HasReadAccess())
            return Result<BranchDetailsDto>.Failure(BranchErrors.AccessDenied);

        if (id <= 0)
            return Result<BranchDetailsDto>.Failure(BranchErrors.InvalidId);

        var branch = await _queries.GetByIdAsync(id, cancellationToken);

        if (branch is null)
            return Result<BranchDetailsDto>.Failure(BranchErrors.NotFound);

        return Result<BranchDetailsDto>.Success(branch);
    }

    public async Task<Result<BranchCreatedDto>> CreateAsync(
        CreateBranchDto request, CancellationToken cancellationToken = default)
    {
        if (!_writeScope.CanCreate)
            return Result<BranchCreatedDto>.Failure(BranchErrors.AccessDenied);

        var validation = CreateBranchValidator.Validate(request);

        if (validation.IsFailure)
            return Result<BranchCreatedDto>.Failure(validation.Error);

        var code = request.Code.Trim().ToUpperInvariant();

        if (await _repository.CodeExistsAsync(code, cancellationToken))
            return Result<BranchCreatedDto>.Failure(BranchErrors.DuplicateCode);

        var branch = Branch.Create(code, request.NameAr, request.NameEn, request.City, request.EffectiveFrom);

        branch.UpdateContactInfo(request.Address, request.PhoneNumber, request.Email);

        _repository.Add(branch);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var result = new BranchCreatedDto
            {
                Id = branch.Id,
                Code = branch.Code,
                IsMain = branch.IsMain,
                EffectiveFrom = branch.EffectiveFrom,
                EffectiveTo = branch.EffectiveTo,
                RowVersion = Convert.ToBase64String(branch.RowVersion)
            };

            return Result<BranchCreatedDto>.Success(result);
        }
        catch (DuplicateBranchCodeException)
        {
            return Result<BranchCreatedDto>.Failure(BranchErrors.DuplicateCode);
        }
    }

    public async Task<Result> UpdateAsync(long id, UpdateBranchDto request, CancellationToken cancellationToken = default)
    {
        if (!_writeScope.CanUpdateAll && _writeScope.AllowedUpdateBranchIds.Count == 0)
            return Result.Failure(BranchErrors.AccessDenied);

        if (id <= 0)
            return Result.Failure(BranchErrors.InvalidId);

        if (!_writeScope.CanUpdateAll && !_writeScope.AllowedUpdateBranchIds.Contains(id))
            return Result.Failure(BranchErrors.NotFound);

        var validation = UpdateBranchValidator.Validate(request);

        if (validation.IsFailure)
            return Result.Failure(validation.Error);

        var branch = await _repository.GetByIdAsync(id, cancellationToken);

        if (branch is null)
            return Result.Failure(BranchErrors.NotFound);

        var originalVersion = validation.Value;

        if (!branch.RowVersion.SequenceEqual(originalVersion))
            return Result.Failure(BranchErrors.ConcurrencyConflict);

        _repository.SetOriginalRowVersion(branch, originalVersion);

        branch.UpdateBasicInfo(request.NameAr, request.NameEn, request.City);
        branch.UpdateContactInfo(request.Address, request.PhoneNumber, request.Email);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (ConcurrencyException)
        {
            return Result.Failure(BranchErrors.ConcurrencyConflict);
        }
    }

    private bool HasReadAccess()
    {
        return _readScope.CanReadAll || _readScope.AllowedBranchIds.Count > 0;
    }
}
