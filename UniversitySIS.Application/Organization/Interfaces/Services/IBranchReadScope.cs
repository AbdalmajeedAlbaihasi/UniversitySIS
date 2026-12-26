namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IBranchReadScope
{
    bool CanReadAll { get; }
    IReadOnlyCollection<long> AllowedBranchIds { get; }
}
