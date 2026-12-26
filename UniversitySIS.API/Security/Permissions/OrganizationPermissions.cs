namespace UniversitySIS.API.Security.Permissions;

public static class OrganizationPermissions
{
    public const string UniversityRead = "university.read";
    public const string UniversityUpdate = "university.update";
    public const string UniversitySettingsRead = "university.settings.read";
    public const string UniversitySettingsUpdate = "university.settings.update";
    public const string BranchReadAll = "branch.read.all";
    public const string BranchReadPrefix = "branch.read:";
    public const string BranchCreate = "branch.create";
    public const string BranchUpdateAll = "branch.update.all";
    public const string BranchUpdatePrefix = "branch.update:";
}
