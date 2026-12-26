namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed record TransferMainBranchDto(long CurrentBranchId, long TargetBranchId, string CurrentRowVersion, string TargetRowVersion);
