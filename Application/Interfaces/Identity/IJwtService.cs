using Domain.Entities.Identity;

namespace Application.Interfaces.Identity
{
    public interface IJwtService
    {
        string GenerateToken(User user);
        DateTime GetExpirationDate();
        int? ValidateToken(string token);
    }
}
