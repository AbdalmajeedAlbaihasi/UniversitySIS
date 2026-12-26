using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchDuplicateCodeSqlTests
{
    [Fact]
    public async Task UnitOfWork_DuplicateBranchCode_ShouldTranslateException()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext("1001");

        var branch = Branch.Create("MAIN", "فرع جديد", "New Branch", "عدن", new DateOnly(2025, 1, 1));

        context.Set<Branch>().Add(branch);

        IUnitOfWork unitOfWork = context;

        var exception = await Assert.ThrowsAsync<DuplicateBranchCodeException>(
            () => unitOfWork.SaveChangesAsync(token));

        Assert.IsType<DbUpdateException>(exception.InnerException);

        await using var verification = database.CreateContext();

        Assert.Equal(1, await verification.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task UnitOfWork_DifferentUniqueIndex_ShouldNotTranslateAsDuplicateCode()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext("1001");

        var branch = Branch.CreateMain("ADN", "فرع عدن", "Aden Branch", "عدن",
            new DateOnly(2025, 1, 1), new DateOnly(2026, 1, 1));

        context.Set<Branch>().Add(branch);

        IUnitOfWork unitOfWork = context;

        await Assert.ThrowsAsync<DbUpdateException>(() => unitOfWork.SaveChangesAsync(token));

        await using var verification = database.CreateContext();

        Assert.Equal(1, await verification.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task TwoContexts_WithSameBranchCode_ShouldPersistOnlyOneBranch()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var firstContext = database.CreateContext("1001");
        await using var secondContext = database.CreateContext("1002");

        var firstBranch = Branch.Create("ADN", "فرع عدن", "Aden Branch", "عدن", new DateOnly(2025, 1, 1));
        var secondBranch = Branch.Create("ADN", "فرع آخر", "Other Branch", "عدن", new DateOnly(2025, 1, 1));

        firstContext.Set<Branch>().Add(firstBranch);
        secondContext.Set<Branch>().Add(secondBranch);

        IUnitOfWork firstUnitOfWork = firstContext;
        IUnitOfWork secondUnitOfWork = secondContext;

        await firstUnitOfWork.SaveChangesAsync(token);

        await Assert.ThrowsAsync<DuplicateBranchCodeException>(
            () => secondUnitOfWork.SaveChangesAsync(token));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking()
            .SingleAsync(x => x.Code == "ADN", token);

        Assert.Equal("1001", saved.CreatedBy);
        Assert.Equal("فرع عدن", saved.NameAr);
    }
}
