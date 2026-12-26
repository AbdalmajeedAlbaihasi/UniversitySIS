namespace UniversitySIS.Application.Organization.Exceptions;

public sealed class DuplicateBranchCodeException : Exception
{
    public DuplicateBranchCodeException(Exception innerException)
        : base("The branch code already exists.", innerException)
    {
    }
}
