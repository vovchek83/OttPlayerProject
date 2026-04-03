using OttPlayer.Domain.Entities;

namespace OttPlayer.Domain.Interfaces;

public interface IPlaylistRepository
{
    Task<Playlist?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<Playlist>> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task<IEnumerable<Playlist>> GetAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<long> CountAsync(CancellationToken ct = default);
    Task<long> CountByUserIdAsync(string userId, CancellationToken ct = default);
    Task<Playlist> CreateAsync(Playlist playlist, CancellationToken ct = default);
    Task UpdateAsync(Playlist playlist, CancellationToken ct = default);
    Task DeleteAsync(string id, CancellationToken ct = default);
    Task DeleteByUserIdAsync(string userId, CancellationToken ct = default);
}
