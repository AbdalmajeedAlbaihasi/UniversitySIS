namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed record CreateBranchDto
{
    public required string Code { get; init; }
    public required string NameAr { get; init; }
    public required string NameEn { get; init; }
    public required string City { get; init; }
    public string? Address { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Email { get; init; }
    public DateOnly EffectiveFrom { get; init; }
}
