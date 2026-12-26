using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Queries;

public sealed class UniversitySettingsQueries : IUniversitySettingsQueries
{
    private readonly UniversityDbContext _context;

    public UniversitySettingsQueries(UniversityDbContext context)
    {
        _context = context;
    }

    public async Task<UniversitySettingsDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _context.Set<UniversitySettings>()
            .AsNoTracking()
            .Where(x => x.Id == University.SingleUniversityId)
            .Select(x => new
            {
                x.Id,
                x.DefaultLanguage,
                x.TimeZoneId,
                x.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (settings is null)
            return null;

        return new UniversitySettingsDto
        {
            UniversityId = settings.Id,
            DefaultLanguage = settings.DefaultLanguage,
            TimeZoneId = settings.TimeZoneId,
            RowVersion = Convert.ToBase64String(settings.RowVersion)
        };
    }
}
