using Asp.Versioning;
using UniversitySIS.API.ExceptionHandlers;
using UniversitySIS.API.Services;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Infrastructure.Persistence;
using System.Diagnostics;
using Asp.Versioning.OpenApi;

namespace UniversitySIS.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApiServices(
            this IServiceCollection services)
        {
            services.AddControllers();

            services.AddAuthorization();

            services.AddHttpContextAccessor();

            services.AddScoped<ICurrentUser, CurrentUser>();

            services.AddExceptionHandler<GlobalExceptionHandler>();

            services.AddProblemDetails(options =>
            {
                options.CustomizeProblemDetails = context =>
                {
                    context.ProblemDetails.Extensions["traceId"] =
                        Activity.Current?.Id
                        ?? context.HttpContext.TraceIdentifier;
                };
            });

            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);

                options.AssumeDefaultVersionWhenUnspecified = false;

                options.ReportApiVersions = true;

                options.ApiVersionReader =
                    new UrlSegmentApiVersionReader();
            })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";

                    options.SubstituteApiVersionInUrl = true;
                })
                .AddOpenApi();

            services.AddOpenApi("v1");

            services.AddHealthChecks()
                .AddDbContextCheck<UniversityDbContext>(
                    name: "sql-server",
                    tags: new[] { "ready" });

            return services;
        }
    }
}