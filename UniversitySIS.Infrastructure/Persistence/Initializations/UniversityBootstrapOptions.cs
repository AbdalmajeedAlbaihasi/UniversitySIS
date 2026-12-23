namespace UniversitySIS.Infrastructure.Persistence.Initializations;

public sealed record UniversityBootstrapOptions(
    string UniversityCode,
    string UniversityNameAr,
    string UniversityNameEn,
    string MainBranchCode,
    string MainBranchNameAr,
    string MainBranchNameEn,
    string MainBranchCity,
    DateOnly OpeningDate);
