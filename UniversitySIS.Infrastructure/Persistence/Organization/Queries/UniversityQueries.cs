using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Queries;

public sealed class UniversityQueries : IUniversityQueries
{
    private readonly UniversityDbContext _context;

    public UniversityQueries(UniversityDbContext context)
    {
        _context = context;
    }

    public async Task<UniversityDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        var university = await _context.Set<University>()
            .AsNoTracking()
            .Where(x => x.Id == University.SingleUniversityId)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.NameAr,
                x.NameEn,
                x.LogoPath,
                x.Email,
                x.PhoneNumber,
                x.Website,
                x.Address,
                x.IsActive,
                x.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (university is null)
            return null;

        return new UniversityDto
        {
            Id = university.Id,
            Code = university.Code,
            NameAr = university.NameAr,
            NameEn = university.NameEn,
            LogoPath = university.LogoPath,
            Email = university.Email,
            PhoneNumber = university.PhoneNumber,
            Website = university.Website,
            Address = university.Address,
            IsActive = university.IsActive,
            RowVersion = Convert.ToBase64String(university.RowVersion)
        };
    }
}
