using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Interceptors;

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

            services.AddHealthChecks()
                .AddDbContextCheck<UniversityDbContext>(
                    name: "sql-server", tags: new[] { "ready" });

            return services;
        }
    }
}