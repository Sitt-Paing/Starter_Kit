using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Starter_Kit.Application.DTOs.Auth;
using Starter_Kit.Application.Interfaces;
using Starter_Kit.Application.Interfaces.Repository;
using Starter_Kit.Domain.Entities;
using Starter_Kit.Infrastructure.Auth;

namespace Starter_Kit.Infrastructure.Identity;

public class AuthService(
    UserManager<IdentityUser> userManager,
    IJwtTokenService jwtTokenService,
    IUnitOfWork unitOfWork,
    IOptions<JwtSettings> jwtOptions) : IAuthService
{
    private readonly JwtSettings _jwt = jwtOptions.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        IdentityUser user = new()
        {
            UserName = request.UserName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber
        };

        IdentityResult result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            string errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new ArgumentException(errors);
        }

        return await IssueTokensAsync(user, []);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        IdentityUser? user = await userManager.FindByNameAsync(request.UserNameOrEmail)
            ?? await userManager.FindByEmailAsync(request.UserNameOrEmail);

        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        IList<string> roles = await userManager.GetRolesAsync(user);
        return await IssueTokensAsync(user, roles);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)
    {
        string tokenHash = jwtTokenService.HashToken(refreshToken);

        RefreshToken? storedToken = await unitOfWork.Repository<RefreshToken>()
            .GetFirstAsync(x => x.TokenHash == tokenHash, disabledTracking: false);

        if (storedToken is null)
        {
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        if (storedToken.IsRevoked)
        {
            await RevokeAllTokensAsync(storedToken.UserId);
            throw new UnauthorizedAccessException("Refresh token reuse detected. Please log in again.");
        }

        if (storedToken.IsExpired)
        {
            throw new UnauthorizedAccessException("Refresh token has expired.");
        }

        IdentityUser user = await userManager.FindByIdAsync(storedToken.UserId)
            ?? throw new UnauthorizedAccessException("User not found.");

        IList<string> roles = await userManager.GetRolesAsync(user);

        string newRawRefreshToken = jwtTokenService.GenerateRefreshToken();
        string newTokenHash = jwtTokenService.HashToken(newRawRefreshToken);
        DateTime refreshExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenExpirationDays);

        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.ReplacedByTokenHash = newTokenHash;

        unitOfWork.Repository<RefreshToken>().Create(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newTokenHash,
            ExpiresAt = refreshExpiresAt
        });

        await unitOfWork.SaveAsync();

        (string accessToken, _) = jwtTokenService.GenerateAccessToken(user.Id, user.UserName!, roles);
        return BuildAuthResponse(accessToken, newRawRefreshToken, user, roles);
    }

    public async Task RevokeTokenAsync(string userId, string refreshToken)
    {
        string tokenHash = jwtTokenService.HashToken(refreshToken);

        RefreshToken? storedToken = await unitOfWork.Repository<RefreshToken>()
            .GetFirstAsync(x => x.TokenHash == tokenHash && x.UserId == userId, disabledTracking: false);

        if (storedToken is null || storedToken.IsRevoked)
        {
            return;
        }

        storedToken.RevokedAt = DateTime.UtcNow;
        await unitOfWork.SaveAsync();
    }

    public async Task RevokeAllTokensAsync(string userId)
    {
        await unitOfWork.Repository<RefreshToken>().UpdateBulk(
            x => x.UserId == userId && x.RevokedAt == null,
            s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
    }

    private async Task<AuthResponse> IssueTokensAsync(IdentityUser user, IList<string> roles)
    {
        (string accessToken, _) = jwtTokenService.GenerateAccessToken(user.Id, user.UserName!, roles);
        string rawRefreshToken = jwtTokenService.GenerateRefreshToken();
        DateTime refreshExpiresAt = DateTime.UtcNow.AddDays(_jwt.RefreshTokenExpirationDays);

        unitOfWork.Repository<RefreshToken>().Create(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = jwtTokenService.HashToken(rawRefreshToken),
            ExpiresAt = refreshExpiresAt
        });

        await unitOfWork.SaveAsync();

        return BuildAuthResponse(accessToken, rawRefreshToken, user, roles);
    }

    private AuthResponse BuildAuthResponse(
        string accessToken,
        string refreshToken,
        IdentityUser user,
        IList<string> roles)
    {
        AuthUserResponse userResponse = new(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email,
            user.PhoneNumber,
            roles.FirstOrDefault() ?? string.Empty);

        return new AuthResponse(
            accessToken,
            refreshToken,
            _jwt.AccessTokenExpirationMinutes,
            userResponse);
    }
}
