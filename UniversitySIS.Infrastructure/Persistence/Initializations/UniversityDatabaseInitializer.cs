using System.Data;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Interceptors;

namespace UniversitySIS.Infrastructure.Persistence.Initializations;

public sealed class UniversityDatabaseInitializer
{
    private readonly string _connectionString;
    private readonly TimeProvider _timeProvider;

    public UniversityDatabaseInitializer(string connectionString, TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _connectionString = connectionString;
        _timeProvider = timeProvider;
    }

    public async Task<bool> InitializeAsync(
        UniversityBootstrapOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        cancellationToken.ThrowIfCancellationRequested();

        await using var context = CreateContext();

        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var university = await context.Universities
            .SingleOrDefaultAsync(cancellationToken);

        var settings = await context.UniversitySettings
            .SingleOrDefaultAsync(cancellationToken);

        var mainBranch = await context.Branches
            .SingleOrDefaultAsync(x => x.IsMain, cancellationToken);

        if (university is not null)
        {
            if (settings is null || mainBranch is null)
            {
                throw new InvalidOperationException(
                    "The university initialization is incomplete.");
            }

            if (!string.Equals(university.Code, options.UniversityCode?.Trim(),
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The database belongs to a different university.");
            }

            var currentDate = GetUniversityDate(settings.TimeZoneId);

            if (!mainBranch.IsActiveOn(currentDate))
            {
                throw new InvalidOperationException(
                    "The existing main branch is inactive.");
            }

            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        if (settings is not null || await context.Branches.AnyAsync(cancellationToken))
        {
            throw new InvalidOperationException(
                "Unexpected organization data exists in the database.");
        }

        university = University.Create(
            options.UniversityCode, options.UniversityNameAr, options.UniversityNameEn);

        settings = UniversitySettings.CreateDefault();

        var today = GetUniversityDate(settings.TimeZoneId);

        mainBranch = Branch.CreateMain(
            options.MainBranchCode, options.MainBranchNameAr, options.MainBranchNameEn,
            options.MainBranchCity, options.OpeningDate, today);

        context.Universities.Add(university);
        context.UniversitySettings.Add(settings);
        context.Branches.Add(mainBranch);

        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private UniversityDbContext CreateContext()
    {
        var actor = new BootstrapAuditActor();

        var interceptor = new AuditableEntityInterceptor(actor, _timeProvider);

        var options = new DbContextOptionsBuilder<UniversityDbContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(interceptor)
            .Options;

        return new UniversityDbContext(options);
    }

    private DateOnly GetUniversityDate(string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var localTime = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), timeZone);

        return DateOnly.FromDateTime(localTime.DateTime);
    }
}
