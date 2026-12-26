using Microsoft.Extensions.DependencyInjection;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Services;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Interceptors;
using UniversitySIS.Infrastructure.Persistence.Organization.Queries;
using UniversitySIS.Infrastructure.Persistence.Organization.Repositories;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure
{
    public sealed class DependencyInjectionTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public DependencyInjectionTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public void UnitOfWork_ShouldUseSameDbContextInstance()
        {
            using var scope = _factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<UniversityDbContext>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            Assert.Same(context, unitOfWork);
        }

        [Fact]
        public void UniversityService_ShouldResolveWithAllDependencies()
        {
            using var scope = _factory.Services.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IUniversityService>();

            Assert.IsType<UniversityService>(service);
        }

        [Fact]
        public void UniversityRepository_ShouldResolveCorrectImplementation()
        {
            using var scope = _factory.Services.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IUniversityRepository>();

            Assert.IsType<UniversityRepository>(repository);
        }

        [Fact]
        public void UniversityQueries_ShouldResolveCorrectImplementation()
        {
            using var scope = _factory.Services.CreateScope();

            var queries = scope.ServiceProvider.GetRequiredService<IUniversityQueries>();

            Assert.IsType<UniversityQueries>(queries);
        }

        [Fact]
        public void DbContext_WithDifferentScopes_ShouldUseDifferentInstances()
        {
            using var firstScope = _factory.Services.CreateScope();

            using var secondScope = _factory.Services.CreateScope();

            var firstContext = firstScope.ServiceProvider
                .GetRequiredService<UniversityDbContext>();

            var secondContext = secondScope.ServiceProvider
                .GetRequiredService<UniversityDbContext>();

            Assert.NotSame(firstContext, secondContext);
        }

        [Fact]
        public void CurrentUser_WithoutRequest_ShouldBeUnauthenticated()
        {
            using var scope = _factory.Services.CreateScope();

            var currentUser = scope.ServiceProvider
                .GetRequiredService<ICurrentUser>();

            Assert.False(currentUser.IsAuthenticated);
            Assert.Null(currentUser.UserId);
        }

        [Fact]
        public void AuditInterceptor_ShouldBeRegistered()
        {
            using var scope = _factory.Services.CreateScope();

            var interceptor = scope.ServiceProvider
                .GetRequiredService<AuditableEntityInterceptor>();

            Assert.NotNull(interceptor);
        }

        [Fact]
        public void TimeProvider_ShouldBeSingleton()
        {
            using var firstScope = _factory.Services.CreateScope();

            using var secondScope = _factory.Services.CreateScope();

            var firstProvider = firstScope.ServiceProvider
                .GetRequiredService<TimeProvider>();

            var secondProvider = secondScope.ServiceProvider
                .GetRequiredService<TimeProvider>();

            Assert.Same(firstProvider, secondProvider);
        }
    }
}
