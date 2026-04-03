using OttPlayer.Application.DTOs.Auth;

namespace OttPlayer.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress = null, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null, CancellationToken ct = default);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken ct = default);
    Task RevokeTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken ct = default);
    Task<UserDto> GetCurrentUserAsync(string userId, CancellationToken ct = default);
}
