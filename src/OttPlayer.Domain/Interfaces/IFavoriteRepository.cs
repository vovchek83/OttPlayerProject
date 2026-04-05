using OttPlayer.Domain.Entities;

namespace OttPlayer.Domain.Interfaces;

public interface IFavoriteRepository
{
    Task<IEnumerable<string>> GetChannelIdsByUserAndPlaylistAsync(string userId, string playlistId, CancellationToken ct = default);
    Task<int> CountByUserAndPlaylistAsync(string userId, string playlistId, CancellationToken ct = default);
    Task<bool> ExistsAsync(string userId, string channelId, CancellationToken ct = default);
    Task AddAsync(Favorite favorite, CancellationToken ct = default);
    Task RemoveAsync(string userId, string channelId, CancellationToken ct = default);
    Task RemoveByPlaylistAsync(string userId, string playlistId, CancellationToken ct = default);
}
