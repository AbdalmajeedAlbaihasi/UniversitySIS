namespace UniversitySIS.API.Security.Policies;

public static class OrganizationPolicies
{
    public const string UniversityRead = "Organization.University.Read";
    public const string UniversityUpdate = "Organization.University.Update";
    public const string UniversitySettingsRead = "Organization.UniversitySettings.Read";
    public const string UniversitySettingsUpdate = "Organization.UniversitySettings.Update";
    public const string BranchRead = "Organization.Branch.Read";
    public const string BranchCreate = "Organization.Branch.Create";
    public const string BranchUpdate = "Organization.Branch.Update";
}
