using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using UniversitySIS.API.Controllers;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Domain.Exceptions;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api;

[ApiVersion("1.0")]
[Authorize(Policy = "Probe.Access")]
public sealed class ProbeController(PaginationLimits limits) : BaseApiController
{
    [HttpGet("page")]
    public IActionResult GetPage([FromQuery] PagedRequest page) =>
        HandleResult(page.GetOffset(limits.Maximum));

    [HttpPost("body")]
    public IActionResult Body([FromBody] PagedRequest request) =>
        HandleResult(request.GetOffset(limits.Maximum));

    [HttpGet("{scenario}")]
    public IActionResult Run(string scenario) => scenario switch
    {
        "badRequestException" => throw new Microsoft.AspNetCore.Http.BadHttpRequestException("Private reason"),
        "status404" => StatusCode(404),
        "status405" => StatusCode(405),
        "ok" => HandleResult(Result<int>.Success(7)),
        "empty" => HandleResult(Result.Success()),
        "created" => HandleResult(Result<int>.Success(7), id => Created("/items/7", id)),
        "accepted" => HandleResult(Result<int>.Success(7), id => Accepted("/jobs/7", id)),
        "rule" => throw new BusinessRuleViolationException("Probe.Invalid", "Private reason"),
        "unexpected" => throw new InvalidOperationException("Private reason"),
        _ => HandleResult(Result.Failure(new Error(
            "Probe.Error", "Public message", Enum.Parse<ErrorType>(scenario))))
    };
}

public sealed class ResponseTests : IClassFixture<CustomWebApplicationFactory>, IDisposable
{
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;

    public ResponseTests(CustomWebApplicationFactory factory)
    {
        _host = factory.WithTestIdentity();
        _client = _host.CreateHttpsClient();
    }

    [Theory]
    [InlineData("ok", 200)]
    [InlineData("empty", 204)]
    [InlineData("created", 201)]
    [InlineData("accepted", 202)]
    [InlineData("page?pageSize=100", 200)]
    public async Task Success_ShouldReturnExpectedStatus(string scenario, int status)
    {
        using var response = await _client.GetAsync("/api/v1/Probe/" + scenario, TestContext.Current.CancellationToken);
        Assert.Equal(status, (int)response.StatusCode);
    }

    [Theory]
    [InlineData("badRequestException", 400, "Request.Invalid")]
    [InlineData("status404", 404, "Http.404")]
    [InlineData("status405", 405, "Http.405")]
    [InlineData("Validation", 400, "Probe.Error")]
    [InlineData("Unauthorized", 401, "Probe.Error")]
    [InlineData("Forbidden", 403, "Probe.Error")]
    [InlineData("NotFound", 404, "Probe.Error")]
    [InlineData("Conflict", 409, "Probe.Error")]
    [InlineData("BusinessRule", 422, "Probe.Error")]
    [InlineData("rule", 422, "Probe.Invalid")]
    [InlineData("unexpected", 500, "Server.UnexpectedError")]
    [InlineData("page?pageSize=101", 400, "Pagination.InvalidRequest")]
    [InlineData("page?pageSize=oops", 400, "Validation.Failed")]
    public async Task Error_ShouldReturnProblem(string scenario, int status, string code)
    {
        using var response = await _client.GetAsync("/api/v1/Probe/" + scenario, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Private reason", body);
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        Assert.Equal(status, root.GetProperty("status").GetInt32());
        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
        if (scenario.StartsWith("page", StringComparison.Ordinal))
        {
            var errors = root.GetProperty("errors");
            Assert.Equal("pageSize", Assert.Single(errors.EnumerateObject()).Name);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
    }
}
