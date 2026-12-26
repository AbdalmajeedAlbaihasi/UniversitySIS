namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IBranchWriteScope
{
    bool CanCreate { get; }

    bool CanUpdateAll { get; }

    IReadOnlyCollection<long> AllowedUpdateBranchIds { get; }
}
