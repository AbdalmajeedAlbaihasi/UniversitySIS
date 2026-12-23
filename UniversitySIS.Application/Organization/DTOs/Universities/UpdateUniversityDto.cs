namespace UniversitySIS.Application.Organization.DTOs.Universities;

public sealed record UpdateUniversityDto
{
    public required string NameAr { get; init; }
    public required string NameEn { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Website { get; init; }
    public string? Address { get; init; }
    public required string RowVersion { get; init; }
}
