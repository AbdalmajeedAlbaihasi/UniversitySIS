using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

public sealed class OrganizationCollationTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public void Database_ShouldUseArabicCollation()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var model = context.GetService<IDesignTimeModel>().Model;

        Assert.Equal("Arabic_100_CI_AS", model.GetCollation());
    }

    [Theory]
    [InlineData(typeof(University))]
    [InlineData(typeof(Branch))]
    public void Code_ShouldUseCaseInsensitiveCollation(Type entityType)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<UniversityDbContext>();
        var model = context.GetService<IDesignTimeModel>().Model;

        var entity = model.FindEntityType(entityType);
        Assert.NotNull(entity);

        var property = entity.FindProperty("Code");
        Assert.NotNull(property);

        Assert.Equal("Latin1_General_100_CI_AS", property.GetCollation());
    }
}
