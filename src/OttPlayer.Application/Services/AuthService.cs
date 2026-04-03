using Microsoft.Extensions.Logging;
using OttPlayer.Application.DTOs.Auth;
using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IJwtService _jwtService;
    private readonly IPasswordService _passwordService;
    private readonly ILogService _logService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepo,
        IJwtService jwtService,
        IPasswordService passwordService,
        ILogService logService,
        ILogger<AuthService> logger)
    {
        _userRepo = userRepo;
        _jwtService = jwtService;
        _passwordService = passwordService;
        _logService = logService;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress = null, CancellationToken ct = default)
    {
        if (await _userRepo.ExistsAsync(request.Email, ct))
            throw new ConflictException($"Email '{request.Email}' is already registered.");

        var user = new User
        {
            Email = request.Email.ToLowerInvariant().Trim(),
            PasswordHash = _passwordService.HashPassword(request.Password),
            DisplayName = request.DisplayName ?? request.Email.Split('@')[0],
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user = await _userRepo.CreateAsync(user, ct);

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = CreateRefreshToken(ipAddress);
        user.RefreshTokens.Add(refreshToken);
        await _userRepo.UpdateAsync(user, ct);

        await _logService.LogAsync(user.Id, user.Email, LogAction.Register, "User registered", ipAddress, ct: ct);

        _logger.LogInformation("User {Email} registered successfully", user.Email);

        return BuildAuthResponse(accessToken, refreshToken.Token, user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress = null, CancellationToken ct = default)
    {
        var email = request.Email.ToLowerInvariant().Trim();
        var user = await _userRepo.GetByEmailAsync(email, ct)
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedException("Account is deactivated. Contact support.");

        if (!_passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            await _logService.LogAsync(user.Id, user.Email, LogAction.Login, "Failed login attempt",
                ipAddress, isSuccess: false, errorMessage: "Invalid password", ct: ct);
            throw new UnauthorizedException("Invalid email or password.");
        }

        var accessToken = _jwtService.GenerateAccessToken(user);
        var refreshToken = CreateRefreshToken(ipAddress);

        // Remove expired tokens
        user.RefreshTokens.RemoveAll(rt => rt.IsExpired);
        user.RefreshTokens.Add(refreshToken);
        user.LastLoginAt = DateTime.UtcNow;
        await _userRepo.UpdateAsync(user, ct);

        await _logService.LogAsync(user.Id, user.Email, LogAction.Login, "User logged in", ipAddress, ct: ct);

        _logger.LogInformation("User {Email} logged in successfully", user.Email);

        return BuildAuthResponse(accessToken, refreshToken.Token, user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken ct = default)
    {
        var user = await FindUserByRefreshTokenAsync(refreshToken, ct)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        var storedToken = user.RefreshTokens.Single(rt => rt.Token == refreshToken);

        if (storedToken.IsRevoked)
        {
            // Revoke all tokens if a compromised token is reused
            user.RefreshTokens.ForEach(rt => rt.RevokedAt = DateTime.UtcNow);
            await _userRepo.UpdateAsync(user, ct);
            throw new UnauthorizedException("Refresh token has been revoked.");
        }

        if (storedToken.IsExpired)
            throw new UnauthorizedException("Refresh token has expired.");

        // Rotate refresh token
        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.RevokedByIp = ipAddress;

        var newRefreshToken = CreateRefreshToken(ipAddress);
        user.RefreshTokens.Add(newRefreshToken);
        user.RefreshTokens.RemoveAll(rt => rt.IsExpired && rt.RevokedAt.HasValue);
        await _userRepo.UpdateAsync(user, ct);

        var accessToken = _jwtService.GenerateAccessToken(user);

        await _logService.LogAsync(user.Id, user.Email, LogAction.RefreshToken, "Token refreshed", ipAddress, ct: ct);

        return BuildAuthResponse(accessToken, newRefreshToken.Token, user);
    }

    public async Task RevokeTokenAsync(string refreshToken, string? ipAddress = null, CancellationToken ct = default)
    {
        var user = await FindUserByRefreshTokenAsync(refreshToken, ct)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        var storedToken = user.RefreshTokens.Single(rt => rt.Token == refreshToken);

        if (!storedToken.IsActive)
            throw new UnauthorizedException("Token is already inactive.");

        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.RevokedByIp = ipAddress;
        await _userRepo.UpdateAsync(user, ct);

        await _logService.LogAsync(user.Id, user.Email, LogAction.Logout, "Token revoked", ipAddress, ct: ct);
    }

    public async Task<UserDto> GetCurrentUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("User", userId);

        return MapToUserDto(user);
    }

    private async Task<User?> FindUserByRefreshTokenAsync(string token, CancellationToken ct)
    {
        // We need to search through users — in production consider a dedicated refresh token collection
        // For now get all users is not ideal; use a dedicated index in production
        // This simplified implementation works for moderate user counts
        var users = await _userRepo.GetAllAsync(1, int.MaxValue, ct);
        return users.FirstOrDefault(u => u.RefreshTokens.Any(rt => rt.Token == token));
    }

    private static RefreshToken CreateRefreshToken(string? ipAddress) => new()
    {
        Token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)),
        ExpiresAt = DateTime.UtcNow.AddDays(30),
        CreatedAt = DateTime.UtcNow,
        CreatedByIp = ipAddress
    };

    private static AuthResponse BuildAuthResponse(string accessToken, string refreshToken, User user) => new()
    {
        AccessToken = accessToken,
        RefreshToken = refreshToken,
        AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(60),
        User = MapToUserDto(user)
    };

    private static UserDto MapToUserDto(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        Role = user.Role.ToString(),
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };
}
