using System.ComponentModel.DataAnnotations;

namespace Starter_Kit.Application.DTOs.Auth;

public record RegisterRequest(
    [Required] string UserName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password);

public record LoginRequest(
    [Required] string UserNameOrEmail,
    [Required] string Password);

public record RefreshTokenRequest(
    [Required] string RefreshToken);

public record RevokeTokenRequest(
    [Required] string RefreshToken);

public record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    string UserId,
    string UserName,
    IList<string> Roles);
