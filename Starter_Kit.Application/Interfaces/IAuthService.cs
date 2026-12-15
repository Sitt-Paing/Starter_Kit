using Starter_Kit.Application.DTOs.Auth;

namespace Starter_Kit.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task RevokeTokenAsync(string userId, string refreshToken);
    Task RevokeAllTokensAsync(string userId);
}
