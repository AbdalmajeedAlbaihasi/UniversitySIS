using UniversitySIS.Domain.Common;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Common
{
    public sealed class AuditableEntityTests
    {
        private sealed class TestEntity : AuditableEntity
        {
        }

        [Fact]
        public void SetCreated_WithValidData_ShouldSetCreationInformation()
        {
            var entity = new TestEntity();

            var userId = "User-1";

            var timestamp = new DateTimeOffset(
                2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

            entity.SetCreated(userId, timestamp);

            Assert.Equal(userId, entity.CreatedBy);
            Assert.Equal(timestamp, entity.CreatedAt);
            Assert.Null(entity.UpdatedAt);
            Assert.Null(entity.UpdatedBy);
        }

        [Fact]
        public void SetCreated_WithDifferentTimeZone_ShouldConvertToUtc()
        {
            var entity = new TestEntity();

            var timestamp = new DateTimeOffset(
                2026, 12, 19, 13, 0, 0,
                TimeSpan.FromHours(3));

            entity.SetCreated("User-1", timestamp);

            Assert.Equal(TimeSpan.Zero, entity.CreatedAt.Offset);
            Assert.Equal(10, entity.CreatedAt.Hour);
        }

        [Fact]
        public void SetCreated_WhenCalledTwice_ShouldThrowInvalidOperationException()
        {
            var entity = new TestEntity();

            var timestamp = DateTimeOffset.UtcNow;

            entity.SetCreated("User-1", timestamp);

            Assert.Throws<InvalidOperationException>(() =>
                entity.SetCreated("User-2", timestamp));

            Assert.Equal("User-1", entity.CreatedBy);
        }

        [Fact]
        public void SetCreated_WithDefaultTimestamp_ShouldThrowArgumentOutOfRangeException()
        {
            var entity = new TestEntity();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                entity.SetCreated("User-1", default));
        }

        [Fact]
        public void SetCreated_WithNullUserId_ShouldAllowSystemOperation()
        {
            var entity = new TestEntity();

            entity.SetCreated(null, DateTimeOffset.UtcNow);

            Assert.Null(entity.CreatedBy);
            Assert.NotEqual(default(DateTimeOffset), entity.CreatedAt);
        }

        [Fact]
        public void SetUpdated_WithoutCreation_ShouldThrowInvalidOperationException()
        {
            var entity = new TestEntity();

            Assert.Throws<InvalidOperationException>(() =>
                entity.SetUpdated("User-1", DateTimeOffset.UtcNow));
        }

        [Fact]
        public void SetUpdated_WithValidData_ShouldSetUpdateInformation()
        {
            var entity = new TestEntity();

            var createdAt = DateTimeOffset.UtcNow;

            var updatedAt = createdAt.AddHours(1);

            entity.SetCreated("User-1", createdAt);

            entity.SetUpdated("User-2", updatedAt);

            Assert.Equal("User-2", entity.UpdatedBy);
            Assert.Equal(updatedAt, entity.UpdatedAt);
            Assert.Equal("User-1", entity.CreatedBy);
            Assert.Equal(createdAt, entity.CreatedAt);
        }

        [Fact]
        public void SetUpdated_BeforeCreationTime_ShouldThrowArgumentOutOfRangeException()
        {
            var entity = new TestEntity();

            var createdAt = DateTimeOffset.UtcNow;

            entity.SetCreated("User-1", createdAt);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                entity.SetUpdated("User-2", createdAt.AddMinutes(-1)));
        }

        [Fact]
        public void SetUpdated_BeforePreviousUpdate_ShouldThrowArgumentOutOfRangeException()
        {
            var entity = new TestEntity();

            var createdAt = DateTimeOffset.UtcNow;

            entity.SetCreated("User-1", createdAt);

            entity.SetUpdated("User-2", createdAt.AddHours(2));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                entity.SetUpdated("User-3", createdAt.AddHours(1)));

            Assert.Equal("User-2", entity.UpdatedBy);
        }
    }
}