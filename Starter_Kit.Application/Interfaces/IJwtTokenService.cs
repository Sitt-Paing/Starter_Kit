namespace Starter_Kit.Application.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(
        string userId,
        string userName,
        IEnumerable<string>? roles = null);

    string GenerateRefreshToken();
    string HashToken(string rawToken);
}
