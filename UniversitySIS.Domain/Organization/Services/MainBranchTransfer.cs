using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Domain.Organization.Services;

public static class MainBranchTransfer
{
    public static void Apply(Branch current, Branch target, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(target);

        if (today == default)
            throw new BusinessRuleViolationException("Branch.InvalidTransferDate", "A transfer date is required.");

        if (ReferenceEquals(current, target) || (current.Id > 0 && current.Id == target.Id))
            throw new BusinessRuleViolationException("Branch.SameBranch", "Select a different branch.");

        if (current.UniversityId != target.UniversityId)
            throw new BusinessRuleViolationException("Branch.UniversityMismatch", "Both branches must belong to the same university.");

        if (!current.IsMain)
            throw new BusinessRuleViolationException("Branch.NotMain", "The current branch is not the main branch.");

        target.MarkAsMain(today);
        current.RemoveMainStatus();
    }
}
