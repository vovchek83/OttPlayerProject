using OttPlayer.Domain.Entities;

namespace OttPlayer.Domain.Interfaces;

public interface IChannelRepository
{
    Task<Channel?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<Channel>> GetByPlaylistIdAsync(string playlistId, int page, int pageSize, CancellationToken ct = default);
    Task<IEnumerable<Channel>> GetByPlaylistIdAsync(string playlistId, CancellationToken ct = default);
    Task<IEnumerable<string>> GetGroupsByPlaylistIdAsync(string playlistId, CancellationToken ct = default);
    Task<IEnumerable<Channel>> SearchAsync(string playlistId, string query, CancellationToken ct = default);
    Task<long> CountByPlaylistIdAsync(string playlistId, CancellationToken ct = default);
    Task BulkInsertAsync(IEnumerable<Channel> channels, CancellationToken ct = default);
    Task DeleteByPlaylistIdAsync(string playlistId, CancellationToken ct = default);
    Task DeleteByUserIdAsync(string userId, CancellationToken ct = default);
}
