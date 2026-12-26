using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Interfaces.Repositories;

public interface IMainBranchTransferStore
{
    Task<Result> TransferAsync(TransferMainBranchDto request, CancellationToken token);
}
