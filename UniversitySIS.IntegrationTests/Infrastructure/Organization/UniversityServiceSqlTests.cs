using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Common.Exceptions;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Services;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Organization.Queries;
using UniversitySIS.Infrastructure.Persistence.Organization.Repositories;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class UniversityServiceSqlTests
{
    private static UniversityService CreateService(UniversityDbContext context)
    {
        return new UniversityService(
            new UniversityQueries(context),
            new UniversityRepository(context),
            context);
    }

    private static UpdateUniversityDto CreateRequest(string rowVersion)
    {
        return new UpdateUniversityDto
        {
            NameAr = "جامعة المستقبل",
            NameEn = "Future University",
            Email = "info@example.edu",
            PhoneNumber = "777123456",
            Website = "https://example.edu",
            Address = "صنعاء",
            RowVersion = rowVersion
        };
    }

    [Fact]
    public async Task GetAsync_ShouldReturnUniversityWithoutTracking()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var service = CreateService(context);
        var result = await service.GetAsync(token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1L, result.Value.Id);
        Assert.Equal("DEMO", result.Value.Code);
        Assert.Equal("الجامعة التجريبية", result.Value.NameAr);
        Assert.Equal("Demo University", result.Value.NameEn);
        Assert.True(result.Value.IsActive);
        Assert.Equal(8, Convert.FromBase64String(result.Value.RowVersion).Length);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetAsync_EmptyDatabase_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await using var context = database.CreateContext();

        var service = CreateService(context);
        var result = await service.GetAsync(token);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversityErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Repository_GetAsync_ShouldReturnTrackedEntity()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext("1001");

        var repository = new UniversityRepository(context);
        var university = await repository.GetAsync(token);

        Assert.NotNull(university);
        Assert.Equal(EntityState.Unchanged, context.Entry(university).State);
        Assert.Single(context.ChangeTracker.Entries<University>());
    }

    [Fact]
    public async Task UpdateAsync_ShouldPersistUniversityChangesAndAuditInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        string originalVersion;

        await using (var context = database.CreateContext("1001"))
        {
            var service = CreateService(context);
            var current = await service.GetAsync(token);

            Assert.True(current.IsSuccess);

            originalVersion = current.Value.RowVersion;

            var request = CreateRequest(originalVersion);
            var result = await service.UpdateAsync(request, token);

            Assert.True(result.IsSuccess);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
        Assert.Equal("Future University", saved.NameEn);
        Assert.Equal("info@example.edu", saved.Email);
        Assert.Equal("777123456", saved.PhoneNumber);
        Assert.Equal("https://example.edu", saved.Website);
        Assert.Equal("صنعاء", saved.Address);

        Assert.Equal("DEMO", saved.Code);
        Assert.True(saved.IsActive);

        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.NotNull(saved.UpdatedAt);

        Assert.NotEqual(originalVersion, Convert.ToBase64String(saved.RowVersion));
    }

    [Fact]
    public async Task UpdateAsync_ShouldNormalizeOptionalFields()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using (var context = database.CreateContext("1001"))
        {
            var service = CreateService(context);
            var current = await service.GetAsync(token);

            var request = CreateRequest(current.Value.RowVersion) with
            {
                NameAr = "  جامعة المستقبل  ",
                NameEn = "  Future University  ",
                Email = "   ",
                PhoneNumber = "",
                Website = null,
                Address = "  صنعاء  "
            };

            var result = await service.UpdateAsync(request, token);

            Assert.True(result.IsSuccess);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
        Assert.Equal("Future University", saved.NameEn);
        Assert.Null(saved.Email);
        Assert.Null(saved.PhoneNumber);
        Assert.Null(saved.Website);
        Assert.Equal("صنعاء", saved.Address);
    }

    [Fact]
    public async Task UpdateAsync_StaleVersion_ShouldReturnConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        string originalVersion;

        await using (var firstContext = database.CreateContext("1001"))
        {
            var service = CreateService(firstContext);
            var current = await service.GetAsync(token);

            originalVersion = current.Value.RowVersion;

            var result = await service.UpdateAsync(CreateRequest(originalVersion), token);

            Assert.True(result.IsSuccess);
        }

        await using (var secondContext = database.CreateContext("1002"))
        {
            var service = CreateService(secondContext);

            var request = CreateRequest(originalVersion) with
            {
                NameAr = "جامعة العلوم"
            };

            var result = await service.UpdateAsync(request, token);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(UniversityErrors.ConcurrencyConflict, result.Error);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
        Assert.Equal("1001", saved.UpdatedBy);
    }

    [Fact]
    public async Task UpdateAsync_ConflictDuringSave_ShouldReturnConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var firstContext = database.CreateContext("1001");
        await using var secondContext = database.CreateContext("1002");

        var firstService = CreateService(firstContext);
        var secondService = CreateService(secondContext);

        var original = await firstService.GetAsync(token);

        var secondRepository = new UniversityRepository(secondContext);
        var tracked = await secondRepository.GetAsync(token);

        Assert.NotNull(tracked);

        var firstResult = await firstService.UpdateAsync(CreateRequest(original.Value.RowVersion), token);

        Assert.True(firstResult.IsSuccess);

        var secondRequest = CreateRequest(original.Value.RowVersion) with
        {
            NameAr = "جامعة العلوم"
        };

        var secondResult = await secondService.UpdateAsync(secondRequest, token);

        Assert.True(secondResult.IsFailure);
        Assert.Equal(UniversityErrors.ConcurrencyConflict, secondResult.Error);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
        Assert.Equal("1001", saved.UpdatedBy);
    }

    [Fact]
    public async Task UnitOfWork_ShouldTranslateConcurrencyException()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var firstContext = database.CreateContext("1001");
        await using var secondContext = database.CreateContext("1002");

        var first = await firstContext.Set<University>().SingleAsync(token);
        var second = await secondContext.Set<University>().SingleAsync(token);

        first.UpdateBasicInfo("الجامعة الأولى", "First University");
        second.UpdateBasicInfo("الجامعة الثانية", "Second University");

        await firstContext.SaveChangesAsync(token);

        IUnitOfWork unitOfWork = secondContext;

        var exception = await Assert.ThrowsAsync<ConcurrencyException>(
            () => unitOfWork.SaveChangesAsync(token));

        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
    }
}
