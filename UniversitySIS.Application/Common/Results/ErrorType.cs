namespace UniversitySIS.Application.Common.Results
{
    public enum ErrorType
    {
        None = 0,
        Validation = 1,
        NotFound = 2,
        Conflict = 3,
        Unauthorized = 4,
        Forbidden = 5,
        BusinessRule = 6,
        Failure = 7
    }
}