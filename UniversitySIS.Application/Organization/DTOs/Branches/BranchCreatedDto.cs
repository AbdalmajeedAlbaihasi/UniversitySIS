namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed record BranchCreatedDto
{
    public long Id { get; init; }
    public required string Code { get; init; }
    public bool IsMain { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public required string RowVersion { get; init; }
}
