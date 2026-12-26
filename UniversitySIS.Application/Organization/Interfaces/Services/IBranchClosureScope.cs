namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IBranchClosureScope
{
    bool CanSchedule(long id);
    bool CanCancel(long id);
}
