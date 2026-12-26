using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Interceptors;
using UniversitySIS.Infrastructure.Persistence.Organization.Queries;
using UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

namespace UniversitySIS.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
            }

            services.AddSingleton<TimeProvider>(TimeProvider.System);

            services.AddScoped<AuditableEntityInterceptor>();

            services.AddDbContext<UniversityDbContext>((serviceProvider, options) =>
            {
                var interceptor = serviceProvider
                    .GetRequiredService<AuditableEntityInterceptor>();

                options.UseSqlServer(connectionString);

                options.AddInterceptors(interceptor);
            });

            services.AddScoped<IUnitOfWork>(serviceProvider =>
                serviceProvider.GetRequiredService<UniversityDbContext>());

            services.AddScoped<IUniversityRepository, UniversityRepository>();
            services.AddScoped<IUniversityQueries, UniversityQueries>();
            services.AddScoped<IUniversitySettingsRepository, UniversitySettingsRepository>();
            services.AddScoped<IUniversitySettingsQueries, UniversitySettingsQueries>();
            services.AddScoped<IBranchQueries, BranchQueries>();
            services.AddScoped<IBranchRepository, BranchRepository>();
            services.AddHealthChecks()
                .AddDbContextCheck<UniversityDbContext>(
                    name: "sql-server", tags: new[] { "ready" });
            services.AddScoped<IBranchClosureRepository, BranchClosureRepository>();
            return services;
        }
    }
}
