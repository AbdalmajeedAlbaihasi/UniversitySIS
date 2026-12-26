using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IBranchClosureService
{
    Task<Result> ScheduleClosureAsync(long id, ScheduleBranchClosureDto request, CancellationToken token = default);
    Task<Result> CancelScheduledClosureAsync(long id, CancelBranchClosureDto request, CancellationToken token = default);
}
