namespace UniversitySIS.Application.Interfaces.Services
{
    public interface ICurrentUser
    {
        string? UserId { get; }

        bool IsAuthenticated { get; }
    }
}