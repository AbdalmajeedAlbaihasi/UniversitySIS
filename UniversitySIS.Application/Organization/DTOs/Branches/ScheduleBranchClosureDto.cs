namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed record ScheduleBranchClosureDto
{
    public DateOnly EffectiveTo { get; init; }
    public required string RowVersion { get; init; }
}
