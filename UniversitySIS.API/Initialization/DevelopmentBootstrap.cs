using Microsoft.Data.SqlClient;
using UniversitySIS.Infrastructure.Persistence.Initializations;

namespace UniversitySIS.API.Initialization;

internal static class DevelopmentBootstrap
{
    public static async Task RunAsync(WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment())
            throw new InvalidOperationException("Bootstrap is allowed only in Development.");

        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("DefaultConnection was not found.");

        var connection = new SqlConnectionStringBuilder(connectionString);

        if (!string.Equals(connection.InitialCatalog, "UniversitySIS_Dev", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid development database.");

        if (!string.Equals(connection.DataSource, Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Bootstrap requires the local SQL Server instance.");

        var options = new UniversityBootstrapOptions(
            UniversityCode: "DEMO",
            UniversityNameAr: "الجامعة التجريبية",
            UniversityNameEn: "Demo University",
            MainBranchCode: "MAIN",
            MainBranchNameAr: "الفرع الرئيسي",
            MainBranchNameEn: "Main Branch",
            MainBranchCity: "صنعاء",
            OpeningDate: new DateOnly(2020, 1, 1)
        );

        var initializer = new UniversityDatabaseInitializer(connectionString, TimeProvider.System);

        var created = await initializer.InitializeAsync(options, CancellationToken.None);

        Console.WriteLine(created
            ? "University initialized successfully."
            : "University is already initialized.");
    }
}
