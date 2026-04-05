namespace OttPlayer.Application.Interfaces;

public interface IFavoriteService
{
    Task AddFavoriteAsync(string channelId, string userId, CancellationToken ct = default);
    Task RemoveFavoriteAsync(string channelId, string userId, CancellationToken ct = default);
}
