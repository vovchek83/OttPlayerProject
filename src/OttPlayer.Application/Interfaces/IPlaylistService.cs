using OttPlayer.Application.DTOs.Playlist;
using OttPlayer.Application.DTOs.Common;

namespace OttPlayer.Application.Interfaces;

public interface IPlaylistService
{
    Task<PlaylistDto> UploadPlaylistAsync(string userId, string name, string? description, Stream content, string fileName, CancellationToken ct = default);
    Task<PlaylistDto> AddPlaylistFromUrlAsync(string userId, CreatePlaylistFromUrlRequest request, CancellationToken ct = default);
    Task<IEnumerable<PlaylistDto>> GetUserPlaylistsAsync(string userId, CancellationToken ct = default);
    Task<PlaylistDto> GetPlaylistAsync(string playlistId, string userId, CancellationToken ct = default);
    Task DeletePlaylistAsync(string playlistId, string userId, CancellationToken ct = default);
    Task<PlaylistDto> RefreshPlaylistAsync(string playlistId, string userId, CancellationToken ct = default);
}
