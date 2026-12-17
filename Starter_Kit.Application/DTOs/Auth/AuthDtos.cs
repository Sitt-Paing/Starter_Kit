using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Starter_Kit.Application.DTOs.Auth;

public record RegisterRequest(
    [Required] string UserName,
    [EmailAddress] string? Email,
    string? PhoneNumber,
    [Required, MinLength(6)] string Password);

public record LoginRequest(
    [Required] string UserNameOrEmail,
    [Required] string Password);

public record RefreshTokenRequest(
    [Required] string RefreshToken);

public record RevokeTokenRequest(
    [Required] string RefreshToken);

public record AuthUserResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("userName")] string UserName,
    [property: JsonPropertyName("email")] string? Email,
    [property: JsonPropertyName("phoneNumber")] string? PhoneNumber,
    [property: JsonPropertyName("user_role")] string UserRole);

public record AuthResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("refresh_token")] string RefreshToken,
    [property: JsonPropertyName("expiration")] int Expiration,
    [property: JsonPropertyName("user")] AuthUserResponse User);
