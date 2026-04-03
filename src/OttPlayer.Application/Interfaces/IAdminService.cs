using OttPlayer.Application.DTOs.Admin;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.DTOs.Playlist;

namespace OttPlayer.Application.Interfaces;

public interface IAdminService
{
    Task<PagedResult<AdminUserDto>> GetUsersAsync(int page, int pageSize, CancellationToken ct = default);
    Task<AdminUserDto> GetUserAsync(string userId, CancellationToken ct = default);
    Task DeleteUserAsync(string userId, CancellationToken ct = default);
    Task<IEnumerable<PlaylistDto>> GetUserPlaylistsAsync(string userId, CancellationToken ct = default);
    Task DeletePlaylistAsync(string playlistId, CancellationToken ct = default);
    Task SetUserActiveStatusAsync(string userId, bool isActive, CancellationToken ct = default);
}
