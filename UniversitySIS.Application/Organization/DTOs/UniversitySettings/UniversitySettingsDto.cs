namespace UniversitySIS.Application.Organization.DTOs.UniversitySettings;

public sealed record UniversitySettingsDto
{
    public long UniversityId { get; init; }
    public required string DefaultLanguage { get; init; }
    public required string TimeZoneId { get; init; }
    public required string RowVersion { get; init; }
}
