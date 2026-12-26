using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Services;
using UniversitySIS.Domain.Organization.Entities;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class UniversitySettingsServiceTests
{
    private sealed class FakeQueries : IUniversitySettingsQueries
    {
        public UniversitySettingsDto? Data { get; set; }

        public Task<UniversitySettingsDto?> GetAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Data);
        }
    }

    private sealed class FakeRepository : IUniversitySettingsRepository
    {
        public UniversitySettings? Data { get; set; }
        public int GetCalls { get; private set; }

        public Task<UniversitySettings?> GetAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            GetCalls++;

            return Task.FromResult(Data);
        }

        public void SetOriginalRowVersion(UniversitySettings settings, byte[] rowVersion)
        {
            throw new InvalidOperationException("Unexpected version assignment.");
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SaveCalls++;

            return Task.FromResult(1);
        }
    }

    private readonly FakeQueries _queries = new();
    private readonly FakeRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private UniversitySettingsService CreateService()
    {
        return new UniversitySettingsService(_queries, _repository, _unitOfWork);
    }

    private static UpdateUniversitySettingsDto CreateRequest()
    {
        return new UpdateUniversitySettingsDto
        {
            DefaultLanguage = "en",
            TimeZoneId = "Asia/Aden",
            RowVersion = "AAAAAAAAAAE="
        };
    }

    [Fact]
    public async Task GetAsync_ExistingSettings_ShouldReturnSuccess()
    {
        _queries.Data = new UniversitySettingsDto
        {
            UniversityId = 1,
            DefaultLanguage = "ar",
            TimeZoneId = "Asia/Aden",
            RowVersion = "AAAAAAAAAAE="
        };

        var service = CreateService();

        var result = await service.GetAsync(TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("ar", result.Value.DefaultLanguage);
        Assert.Equal("Asia/Aden", result.Value.TimeZoneId);
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task GetAsync_MissingSettings_ShouldReturnNotFound()
    {
        var service = CreateService();

        var result = await service.GetAsync(TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversitySettingsErrors.NotFound, result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task UpdateAsync_InvalidLanguage_ShouldNotAccessDatabase()
    {
        var service = CreateService();
        var request = CreateRequest() with { DefaultLanguage = "fr" };

        var result = await service.UpdateAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_InvalidTimeZone_ShouldNotAccessDatabase()
    {
        var service = CreateService();
        var request = CreateRequest() with { TimeZoneId = "Invalid/Zone" };

        var result = await service.UpdateAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_MissingSettings_ShouldReturnNotFound()
    {
        var service = CreateService();

        var result = await service.UpdateAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversitySettingsErrors.NotFound, result.Error);
        Assert.Equal(1, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_DifferentVersion_ShouldReturnConflict()
    {
        _repository.Data = UniversitySettings.CreateDefault();

        var service = CreateService();

        var result = await service.UpdateAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversitySettingsErrors.ConcurrencyConflict, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task GetAsync_CancelledRequest_ShouldPropagateCancellation()
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        source.Cancel();

        var service = CreateService();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAsync(source.Token));
    }
}
