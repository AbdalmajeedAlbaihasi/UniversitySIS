using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Validators;

namespace UniversitySIS.Application.Organization.Services;

public interface IMainBranchTransferAccess
{
    bool IsAllowed { get; }
}

public sealed class MainBranchTransferService(IMainBranchTransferAccess access, IMainBranchTransferStore store)
{
    public Task<Result> TransferAsync(TransferMainBranchDto request, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!access.IsAllowed)
            return Task.FromResult(Result.Failure(new Error("Branch.Forbidden", "Access denied.", ErrorType.Forbidden)));

        var validation = TransferMainBranchValidator.Validate(request);
        return validation.IsFailure ? Task.FromResult(validation) : store.TransferAsync(request, token);
    }
}
