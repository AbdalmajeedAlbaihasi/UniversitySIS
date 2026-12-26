namespace UniversitySIS.Application.Common.Exceptions;

public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException(Exception innerException)
        : base("A concurrency conflict occurred while saving changes.", innerException)
    {
    }
}
