using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OttPlayer.Application.DTOs.Auth;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Interfaces;

namespace OttPlayer.Api.Controllers;

/// <summary>
/// Authentication endpoints — register, login, token refresh, and logout.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Register a new user account.</summary>
    /// <response code="201">User created and JWT tokens returned.</response>
    /// <response code="409">Email already registered.</response>
    /// <response code="422">Validation error.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct)
    {
        var result = await _authService.RegisterAsync(request, GetClientIp(), ct);
        return CreatedAtAction(nameof(Me), ApiResponse<AuthResponse>.Ok(result, "Registration successful."));
    }

    /// <summary>Authenticate with email and password.</summary>
    /// <response code="200">JWT tokens returned.</response>
    /// <response code="401">Invalid credentials.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, GetClientIp(), ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Login successful."));
    }

    /// <summary>Obtain a new access token using a refresh token.</summary>
    /// <response code="200">New JWT tokens returned.</response>
    /// <response code="401">Invalid or expired refresh token.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, GetClientIp(), ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result));
    }

    /// <summary>Revoke the provided refresh token (logout).</summary>
    /// <response code="204">Token revoked successfully.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        await _authService.RevokeTokenAsync(request.RefreshToken, GetClientIp(), ct);
        return NoContent();
    }

    /// <summary>Get the currently authenticated user's profile.</summary>
    /// <response code="200">User profile returned.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
        var result = await _authService.GetCurrentUserAsync(userId, ct);
        return Ok(ApiResponse<UserDto>.Ok(result));
    }

    private string? GetClientIp() =>
        HttpContext.Connection.RemoteIpAddress?.ToString();
}
