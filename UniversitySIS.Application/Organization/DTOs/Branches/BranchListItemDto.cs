namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed record BranchListItemDto
{
    public long Id { get; init; }
    public required string Code { get; init; }
    public required string NameAr { get; init; }
    public required string NameEn { get; init; }
    public required string City { get; init; }
    public bool IsMain { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public required string RowVersion { get; init; }
}
