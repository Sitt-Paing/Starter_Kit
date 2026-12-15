using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starter_Kit.Application.DTOs.Auth;
using Starter_Kit.Application.Interfaces;

namespace Starter_Kit.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IAuthService authService,
    ICurrentUserService currentUserService) : ControllerBase
{
    /// <summary>Register a new user and return access and refresh tokens.</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        AuthResponse result = await authService.RegisterAsync(request);
        return Ok(result);
    }

    /// <summary>Authenticate a user and return access and refresh tokens.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        AuthResponse result = await authService.LoginAsync(request);
        return Ok(result);
    }

    /// <summary>Rotate a valid refresh token and issue a new access/refresh token pair.</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        AuthResponse result = await authService.RefreshTokenAsync(request.RefreshToken);
        return Ok(result);
    }

    /// <summary>Revoke the specified refresh token for the current user (single-device logout).</summary>
    [Authorize]
    [HttpPost("revoke")]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenRequest request)
    {
        await authService.RevokeTokenAsync(currentUserService.UserId!, request.RefreshToken);
        return Ok("Token revoked successfully.");
    }

    /// <summary>Revoke all active refresh tokens for the current user (logout all devices).</summary>
    [Authorize]
    [HttpPost("revoke-all")]
    public async Task<IActionResult> RevokeAll()
    {
        await authService.RevokeAllTokensAsync(currentUserService.UserId!);
        return Ok("All sessions revoked successfully.");
    }

    /// <summary>Return the authenticated user's claims.</summary>
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            currentUserService.UserId,
            currentUserService.UserName
        });
    }
}
