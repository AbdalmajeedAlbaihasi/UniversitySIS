using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text;
using System.Text.Json;
using UniversitySIS.API.ExceptionHandlers;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api;

public sealed class ContractTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task InvalidJson_ShouldReturnSafeValidationProblem()
    {
        using var host = factory.WithTestIdentity();
        using var client = host.CreateHttpsClient();
        using var body = new StringContent("{\"pageSize\":", Encoding.UTF8, "application/json");
        var token = TestContext.Current.CancellationToken;
        using var response = await client.PostAsync("/api/v1/Probe/body", body, token);
        Assert.Equal(400, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var content = await response.Content.ReadAsStringAsync(token);
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
        Assert.Equal("Validation.Failed", root.GetProperty("code").GetString());
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        Assert.NotEmpty(root.GetProperty("errors").EnumerateObject());
        Assert.DoesNotContain("JsonException", content);
    }

    [Fact]
    public async Task UnknownPath_ShouldRespectFallbackPolicy()
    {
        using var client = factory.CreateHttpsClient();
        var token = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync("/api/v1/NoSuch", token);
        Assert.Equal(401, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        Assert.Equal("Http.401", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ConfiguredLimit_ShouldApplyToDefaultAndExplicitPageSizes()
    {
        using var identity = factory.WithTestIdentity();
        using var host = identity.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Pagination:MaxPageSize"] = "8"
                })));
        using var client = host.CreateHttpsClient();
        var token = TestContext.Current.CancellationToken;
        using var ok = await client.GetAsync("/api/v1/Probe/page?pageNumber=3", token);
        Assert.Equal(200, (int)ok.StatusCode);
        Assert.Equal("16", await ok.Content.ReadAsStringAsync(token));
        using var invalid = await client.GetAsync("/api/v1/Probe/page?pageSize=9", token);
        Assert.Equal(400, (int)invalid.StatusCode);
    }

    [Fact]
    public async Task AbortedRequest_HandlerShouldSet499WithoutBody()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        cancellation.Cancel();
        var context = new DefaultHttpContext { RequestAborted = cancellation.Token };
        using var output = new MemoryStream();
        context.Response.Body = output;
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);
        var handled = await handler.TryHandleAsync(context,
            new OperationCanceledException(cancellation.Token), TestContext.Current.CancellationToken);
        Assert.True(handled);
        Assert.Equal(499, context.Response.StatusCode);
        Assert.Empty(output.ToArray());
    }
}
