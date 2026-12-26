using UniversitySIS.Infrastructure.Persistence.Initializations;
using UniversitySIS.IntegrationTests.Common;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

internal static class OrganizationTestData
{
    public static UniversityBootstrapOptions CreateOptions()
    {
        return new UniversityBootstrapOptions(
            UniversityCode: "DEMO",
            UniversityNameAr: "الجامعة التجريبية",
            UniversityNameEn: "Demo University",
            MainBranchCode: "MAIN",
            MainBranchNameAr: "الفرع الرئيسي",
            MainBranchNameEn: "Main Branch",
            MainBranchCity: "صنعاء",
            OpeningDate: new DateOnly(2020, 1, 1)
        );
    }

    public static async Task InitializeAsync(SqlServerTestDatabase database, CancellationToken token)
    {
        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);

        await initializer.InitializeAsync(CreateOptions(), token);
    }
}
