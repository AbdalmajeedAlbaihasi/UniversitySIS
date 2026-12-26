using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Interfaces.Persistence;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Application.Organization.Errors;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Services;
using UniversitySIS.Domain.Organization.Entities;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class UniversityServiceTests
{
    private sealed class FakeQueries : IUniversityQueries
    {
        public UniversityDto? Data { get; set; }

        public Task<UniversityDto?> GetAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(Data);
        }
    }

    private sealed class FakeRepository : IUniversityRepository
    {
        public University? Data { get; set; }
        public int GetCalls { get; private set; }

        public Task<University?> GetAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            GetCalls++;

            return Task.FromResult(Data);
        }

        public void SetOriginalRowVersion(University university, byte[] rowVersion)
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

    private UniversityService CreateService()
    {
        return new UniversityService(_queries, _repository, _unitOfWork);
    }

    private static UpdateUniversityDto CreateRequest()
    {
        return new UpdateUniversityDto
        {
            NameAr = "جامعة المستقبل",
            NameEn = "Future University",
            Email = "info@example.edu",
            PhoneNumber = "777123456",
            Website = "https://example.edu",
            Address = "صنعاء",
            RowVersion = "AAAAAAAAAAE="
        };
    }

    [Fact]
    public async Task GetAsync_WhenUniversityExists_ShouldReturnSuccess()
    {
        _queries.Data = new UniversityDto
        {
            Id = 1,
            Code = "DEMO",
            NameAr = "جامعة المستقبل",
            NameEn = "Future University",
            IsActive = true,
            RowVersion = "AAAAAAAAAAE="
        };

        var service = CreateService();

        var result = await service.GetAsync(TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("DEMO", result.Value.Code);
        Assert.Equal("جامعة المستقبل", result.Value.NameAr);
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task GetAsync_WhenUniversityDoesNotExist_ShouldReturnNotFound()
    {
        var service = CreateService();

        var result = await service.GetAsync(TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversityErrors.NotFound, result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task UpdateAsync_InvalidRequest_ShouldNotAccessDatabase()
    {
        var service = CreateService();
        var request = CreateRequest() with { NameAr = "", Email = "invalid" };

        var result = await service.UpdateAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(2, result.Error.Fields.Count);
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_InvalidVersion_ShouldNotAccessDatabase()
    {
        var service = CreateService();
        var request = CreateRequest() with { RowVersion = "invalid" };

        var result = await service.UpdateAsync(request, TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(result.Error.Fields, x => x.Field == "rowVersion");
        Assert.Equal(0, _repository.GetCalls);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task UpdateAsync_MissingUniversity_ShouldReturnNotFound()
    {
        var service = CreateService();

        var result = await service.UpdateAsync(CreateRequest(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(UniversityErrors.NotFound, result.Error);
        Assert.Equal(1, _repository.GetCalls);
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
