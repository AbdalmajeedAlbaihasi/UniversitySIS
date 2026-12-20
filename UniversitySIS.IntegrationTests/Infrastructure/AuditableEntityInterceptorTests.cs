using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UniversitySIS.Application.Interfaces.Services;
using UniversitySIS.Domain.Common;
using UniversitySIS.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure;

public sealed class AuditableEntityInterceptorTests
{
    private sealed class Item : AuditableEntity
    {
        public string Name { get; set; } = "Original";
        public Item() => Id = 1;
    }

    private sealed class TestDb(DbContextOptions<TestDb> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder builder) =>
            builder.Entity<Item>().HasKey(x => x.Id);
    }

    private sealed class User : ICurrentUser
    {
        public string? UserId { get; set; } = "staff-1";
        public bool IsAuthenticated { get; set; } = true;
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class SkipDatabaseWrite : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData, InterceptionResult<int> result) =>
            InterceptionResult<int>.SuppressWithResult(1);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(1));
    }

    private static TestDb CreateDb(User user, Clock clock)
    {
        var options = new DbContextOptionsBuilder<TestDb>()
            .UseSqlServer("Server=127.0.0.1,1;Database=AuditTest;Connect Timeout=1")
            .AddInterceptors(new AuditableEntityInterceptor(user, clock),
                new SkipDatabaseWrite())
            .Options;
        return new TestDb(options);
    }

    [Fact]
    public async Task SaveChanges_Update_ShouldPreserveCreationAndStampEditor()
    {
        var user = new User();
        var clock = new Clock();
        using var db = CreateDb(user, clock);
        var item = new Item();
        db.Add(item);
        db.Entry(item).Property(x => x.CreatedBy).CurrentValue = "untrusted";
        db.SaveChanges();
        Assert.Equal("staff-1", item.CreatedBy);
        Assert.Equal(clock.Now, item.CreatedAt);
        Assert.Null(item.UpdatedAt);
        db.ChangeTracker.AcceptAllChanges();

        clock.Now = clock.Now.AddMinutes(1);
        user.UserId = "staff-2";
        item.Name = "Updated";
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal("staff-1", item.CreatedBy);
        Assert.Equal(DateTimeOffset.UnixEpoch, item.CreatedAt);
        Assert.Equal("staff-2", item.UpdatedBy);
        Assert.Equal(clock.Now, item.UpdatedAt);
        Assert.False(db.Entry(item).Property(x => x.CreatedAt).IsModified);
        Assert.False(db.Entry(item).Property(x => x.CreatedBy).IsModified);
    }

    [Fact]
    public void SaveChanges_SystemOperation_ShouldLeaveUserNull()
    {
        using var db = CreateDb(new User { IsAuthenticated = false }, new Clock());
        var item = new Item();
        db.Add(item);
        db.SaveChanges();
        Assert.Null(item.CreatedBy);
        Assert.Equal(DateTimeOffset.UnixEpoch, item.CreatedAt);
    }

    [Fact]
    public async Task SaveChanges_AuthenticatedWithoutId_ShouldFail()
    {
        using var db = CreateDb(new User { UserId = null }, new Clock());
        db.Add(new Item());
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(TestContext.Current.CancellationToken));
    }
}
