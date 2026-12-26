using Asp.Versioning;
using Asp.Versioning.OpenApi;
using UniversitySIS.API.Errors;
using UniversitySIS.API.ExceptionHandlers;
using UniversitySIS.API.Filters;
using UniversitySIS.API.Security;
using UniversitySIS.API.Services;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Services;

namespace UniversitySIS.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApiServices(
            this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<PaginationLimits>(_ =>
            {
                int maximum = configuration.GetValue(
                    "Pagination:MaxPageSize", PagedRequest.MaxPageSize);
                if (maximum is < 1 or > PagedRequest.MaxPageSize)
                    throw new InvalidOperationException("Pagination:MaxPageSize must be between 1 and 100.");

                return new PaginationLimits(maximum);
            });
            services.AddControllers(options =>
                options.Filters.Add<PaginationFilter>())
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.SuppressMapClientErrors = true;
                    options.InvalidModelStateResponseFactory = context =>
                    {
                        var errors = context.ModelState
                            .Where(pair => pair.Value?.Errors.Count > 0)
                            .Select(pair => new FieldError(
                                string.IsNullOrWhiteSpace(pair.Key) ? "$" : pair.Key,
                                "Validation.InvalidField", "The value is invalid."))
                            .ToArray();

                        return ApiProblem.AsResult(ApiProblem.Create(context.HttpContext,
                            400, "Validation.Failed", "Invalid request data.", errors));
                    };
                });

            services.AddApiSecurity();
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUser, CurrentUser>();
            services.AddScoped<IUniversityService, UniversityService>();
            services.AddScoped<IUniversitySettingsService, UniversitySettingsService>();
            services.AddScoped<IBranchReadScope, BranchReadScope>();
            services.AddScoped<IBranchService, BranchService>();
            services.AddScoped<IBranchWriteScope, BranchWriteScope>();

            services.AddScoped<IAuditActor, CurrentUserAuditActor>();
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddProblemDetails();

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


            global::UniversitySIS.API.Security.BranchClosureRegistration.AddBranchClosures(services);
            global::UniversitySIS.API.Security.MainBranchTransferRegistration.Register(services);
            return services;
        }
    }
}
