using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Domain.Organization.Services;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Organization;

public sealed class MainBranchTransferTests
{
    private static readonly DateOnly Today = new(2026, 12, 26);

    private static Branch CreateMainBranch() => Branch.CreateMain("MAIN", "صنعاء", "Sanaa", "Sanaa", Today.AddYears(-1), Today);
    private static Branch Target(int offset = -30) => Branch.Create("ADN", "عدن", "Aden", "Aden", Today.AddDays(offset));

    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    public void ActiveTarget_ReceivesMainStatus(int offset)
    {
        var current = CreateMainBranch();
        var target = Target(offset);
        MainBranchTransfer.Apply(current, target, Today);
        Assert.False(current.IsMain);
        Assert.True(target.IsMain);
        Assert.Equal("MAIN", current.Code);
        Assert.Equal("ADN", target.Code);
        Assert.Equal(Today.AddDays(offset), target.EffectiveFrom);
    }

    [Theory]
    [InlineData(1, null, "Branch.Inactive")]
    [InlineData(-30, 0, "Branch.Inactive")]
    [InlineData(-30, 10, "Branch.HasScheduledClosure")]
    public void Rejection_PreservesBothBranches(int opening, int? closing, string expected)
    {
        var current = CreateMainBranch();
        var target = Target(opening);
        if (closing.HasValue)
            target.ScheduleClosure(Today.AddDays(closing.Value), Today);

        var originalEnd = target.EffectiveTo;
        var error = Assert.Throws<BusinessRuleViolationException>(() => MainBranchTransfer.Apply(current, target, Today));
        Assert.Equal(expected, error.Code);
        Assert.True(current.IsMain);
        Assert.False(target.IsMain);
        Assert.Equal(originalEnd, target.EffectiveTo);
    }

    [Fact]
    public void SameBranch_IsRejected()
    {
        var current = CreateMainBranch();
        var error = Assert.Throws<BusinessRuleViolationException>(() => MainBranchTransfer.Apply(current, current, Today));
        Assert.Equal("Branch.SameBranch", error.Code);
        Assert.True(current.IsMain);
    }

    [Fact]
    public void WrongSource_DoesNotPromoteTarget()
    {
        var source = Branch.Create("TAZ", "تعز", "Taiz", "Taiz", Today);
        var target = Target();
        var error = Assert.Throws<BusinessRuleViolationException>(() => MainBranchTransfer.Apply(source, target, Today));
        Assert.Equal("Branch.NotMain", error.Code);
        Assert.False(target.IsMain);
    }

    [Fact]
    public void MissingDate_PreservesMainBranch()
    {
        var current = CreateMainBranch();
        var target = Target();
        var error = Assert.Throws<BusinessRuleViolationException>(() => MainBranchTransfer.Apply(current, target, default));
        Assert.Equal("Branch.InvalidTransferDate", error.Code);
        Assert.True(current.IsMain);
        Assert.False(target.IsMain);
    }
}
