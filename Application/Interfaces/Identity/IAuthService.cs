using Application.DTOs.Request.Identity;

namespace Application.Interfaces.Identity
{
    public interface IAuthService
    {
        Task<LoginOutcome> LoginAsync(LoginRequest request);
        Task<bool> RegisterAsync(RegisterRequest request);
        Task<bool> LogoutAsync(string token);
    }
}
