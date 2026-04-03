using OttPlayer.Domain.Entities;

namespace OttPlayer.Application.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    string? GetUserIdFromToken(string token);
    bool ValidateToken(string token);
}
