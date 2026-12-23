using UniversitySIS.Infrastructure.Persistence.Initializations;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

public sealed class UniversityInitializationTests
{
    private const string ConnectionString =
        "Server=127.0.0.1,1;Database=UniversitySIS_BootstrapTests;Connect Timeout=1;Integrated Security=True;";

    private static UniversityBootstrapOptions CreateOptions()
    {
        return new UniversityBootstrapOptions(
            "FU",
            "جامعة المستقبل",
            "Future University",
            "SAN",
            "فرع صنعاء",
            "Sanaa Branch",
            "Sanaa",
            new DateOnly(2026, 1, 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_WithEmptyConnectionString_ShouldThrow(string connectionString)
    {
        Assert.Throws<ArgumentException>(
            () => new UniversityDatabaseInitializer(connectionString, TimeProvider.System));
    }

    [Fact]
    public void Constructor_WithNullConnectionString_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UniversityDatabaseInitializer(null!, TimeProvider.System));
    }

    [Fact]
    public void Constructor_WithNullTimeProvider_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(
            () => new UniversityDatabaseInitializer(ConnectionString, null!));
    }

    [Fact]
    public async Task InitializeAsync_WithNullOptions_ShouldThrow()
    {
        var initializer = new UniversityDatabaseInitializer(ConnectionString, TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => initializer.InitializeAsync(null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InitializeAsync_WhenCancelled_ShouldStopBeforeDatabaseAccess()
    {
        var initializer = new UniversityDatabaseInitializer(ConnectionString, TimeProvider.System);

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => initializer.InitializeAsync(CreateOptions(), cancellation.Token));
    }
}
