using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;
using UniversitySIS.API;
using UniversitySIS.API.Errors;
using UniversitySIS.API.Initialization;
using UniversitySIS.API.Security;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Infrastructure;

using var startupLogger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    if (args.Length == 1 && args[0] == "bootstrap-dev")
    {
        await DevelopmentBootstrap.RunAsync(builder);
        return;
    }

    builder.Services.AddSerilog((services, configuration) =>
    {
        configuration.ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();

        if (!builder.Environment.IsEnvironment("Testing"))
        {
            var path = builder.Configuration["LogFiles:Path"]
                ?? "Logs/universitysis-.log";

            configuration.WriteTo.File(
                Path.GetFullPath(path, builder.Environment.ContentRootPath),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                fileSizeLimitBytes: 10485760,
                rollOnFileSizeLimit: true);
        }
    }, preserveStaticLogger: true);

    builder.Services.AddApiServices(builder.Configuration);
    builder.Services.AddInfrastructure(builder.Configuration);

    var app = builder.Build();
    _ = app.Services.GetRequiredService<PaginationLimits>();

    app.UseSecurityHeaders();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    app.UseStatusCodePages(context =>
    {
        var http = context.HttpContext;

        return ApiProblem.WriteAsync(
            http,
            ApiProblem.Create(http, http.Response.StatusCode));
    });

    app.UseHttpsRedirection();
    app.UseRouting();

    if (app.Environment.IsDevelopment())
    {
        var openApi = app.MapOpenApi();
        openApi.WithDocumentPerVersion();
        openApi.AllowAnonymous();

        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(
                "/openapi/v1.json",
                "UniversitySIS API V1");

            options.RoutePrefix = "swagger";
        });
    }

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false
    }).AllowAnonymous();

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    }).RequireAuthorization(ApiSecurity.ReadinessPolicy);

    app.Run();
}
catch (Exception ex)
    when (ex is not Microsoft.Extensions.Hosting.HostAbortedException)
{
    startupLogger.Fatal(ex, "Application terminated unexpectedly.");
    throw;
}

public partial class Program { }
