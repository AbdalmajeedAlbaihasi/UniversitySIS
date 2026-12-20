using UniversitySIS.Domain.Common;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Common;

public sealed class AuditableEntityTests
{
    [Theory]
    [InlineData(nameof(AuditableEntity.CreatedAt))]
    [InlineData(nameof(AuditableEntity.CreatedBy))]
    [InlineData(nameof(AuditableEntity.UpdatedAt))]
    [InlineData(nameof(AuditableEntity.UpdatedBy))]
    public void AuditProperty_ShouldHavePrivateSetter(string name)
    {
        var property = typeof(AuditableEntity).GetProperty(name);
        Assert.True(property?.GetSetMethod(true)?.IsPrivate == true);
    }
}
