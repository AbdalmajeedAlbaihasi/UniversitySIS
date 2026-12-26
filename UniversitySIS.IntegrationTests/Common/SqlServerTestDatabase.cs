using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Interceptors;

namespace UniversitySIS.IntegrationTests.Common;

internal sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly string _databaseName;
    private bool _created;

    public string ConnectionString { get; }

    private SqlServerTestDatabase()
    {
        _databaseName = $"UniversitySIS_Test_{Guid.NewGuid():N}";

        var connection = new SqlConnectionStringBuilder
        {
            DataSource = ServerName,
            InitialCatalog = _databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15,
            Pooling = false
        };

        connection["Encrypt"] = true;

        ConnectionString = connection.ConnectionString;
    }

    private sealed class TestAuditActor(string actorId) : IAuditActor
    {
        public string GetRequiredActorId() => actorId;
    }

    private static string ServerName =>
    Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true"
        ? @"(localdb)\MSSQLLocalDB"
        : Environment.MachineName;

    public static async Task<SqlServerTestDatabase> CreateAsync(CancellationToken token)
    {
        var database = new SqlServerTestDatabase();

        try
        {
            await database.CreateDatabaseAsync(token);

            await using var context = database.CreateContext();
            await context.Database.MigrateAsync(token);

            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public UniversityDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<UniversityDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        return new UniversityDbContext(options);
    }

    public UniversityDbContext CreateContext(string actorId, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);

        var actor = new TestAuditActor(actorId);
        var interceptor = new AuditableEntityInterceptor(actor, timeProvider ?? TimeProvider.System);

        var options = new DbContextOptionsBuilder<UniversityDbContext>()
            .UseSqlServer(ConnectionString)
            .AddInterceptors(interceptor)
            .Options;

        return new UniversityDbContext(options);
    }

    private async Task CreateDatabaseAsync(CancellationToken token)
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "master"
        };

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(token);

        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE [{_databaseName}] COLLATE Arabic_100_CI_AS";

        await command.ExecuteNonQueryAsync(token);

        _created = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_created)
            return;

        var connection = new SqlConnectionStringBuilder(ConnectionString);

        if (connection.InitialCatalog != _databaseName ||
            connection.DataSource != ServerName ||
            !_databaseName.StartsWith("UniversitySIS_Test_", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Refusing to delete an unexpected database.");
        }

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync(CancellationToken.None);

        _created = false;
    }
}
