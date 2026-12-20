using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace UniversitySIS.IntegrationTests.Common;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        const string key = "ConnectionStrings:DefaultConnection";
        const string connection = "Server=127.0.0.1,1;Database=UniversitySIS_Test;" +
            "Integrated Security=True;Connect Timeout=1;" +
            "Encrypt=True;TrustServerCertificate=True;";

        builder.UseEnvironment("Testing");
        builder.UseSetting(key, connection);
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { [key] = connection }));
    }
}
