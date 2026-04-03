using OttPlayer.Application.DTOs.Admin;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.DTOs.Playlist;
using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class AdminService : IAdminService
{
    private readonly IUserRepository _userRepo;
    private readonly IPlaylistRepository _playlistRepo;
    private readonly IChannelRepository _channelRepo;
    private readonly ILogService _logService;

    public AdminService(
        IUserRepository userRepo,
        IPlaylistRepository playlistRepo,
        IChannelRepository channelRepo,
        ILogService logService)
    {
        _userRepo = userRepo;
        _playlistRepo = playlistRepo;
        _channelRepo = channelRepo;
        _logService = logService;
    }

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var users = await _userRepo.GetAllAsync(page, pageSize, ct);
        var total = await _userRepo.CountAsync(ct);

        var dtos = new List<AdminUserDto>();
        foreach (var user in users)
        {
            var playlistCount = await _playlistRepo.CountByUserIdAsync(user.Id, ct);
            dtos.Add(MapToAdminDto(user, (int)playlistCount));
        }

        return PagedResult<AdminUserDto>.Create(dtos, page, pageSize, total);
    }

    public async Task<AdminUserDto> GetUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("User", userId);

        var playlistCount = await _playlistRepo.CountByUserIdAsync(userId, ct);
        return MapToAdminDto(user, (int)playlistCount);
    }

    public async Task DeleteUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("User", userId);

        await _channelRepo.DeleteByUserIdAsync(userId, ct);
        await _playlistRepo.DeleteByUserIdAsync(userId, ct);
        await _userRepo.DeleteAsync(userId, ct);

        await _logService.LogAsync(null, null, LogAction.AdminUserDelete,
            $"Admin deleted user {user.Email}", ct: ct);
    }

    public async Task<IEnumerable<PlaylistDto>> GetUserPlaylistsAsync(string userId, CancellationToken ct = default)
    {
        _ = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("User", userId);

        var playlists = await _playlistRepo.GetByUserIdAsync(userId, ct);
        return playlists.Select(p => new PlaylistDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Source = p.Source.ToString(),
            SourceUrl = p.SourceUrl,
            ChannelCount = p.ChannelCount,
            IsValid = p.IsValid,
            ValidationError = p.ValidationError,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });
    }

    public async Task DeletePlaylistAsync(string playlistId, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        await _channelRepo.DeleteByPlaylistIdAsync(playlistId, ct);
        await _playlistRepo.DeleteAsync(playlistId, ct);

        await _logService.LogAsync(null, null, LogAction.AdminPlaylistDelete,
            $"Admin deleted playlist '{playlist.Name}'", ct: ct);
    }

    public async Task SetUserActiveStatusAsync(string userId, bool isActive, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException("User", userId);

        user.IsActive = isActive;
        await _userRepo.UpdateAsync(user, ct);

        await _logService.LogAsync(null, null, LogAction.AdminUserDelete,
            $"Admin set user {user.Email} active status to {isActive}", ct: ct);
    }

    private static AdminUserDto MapToAdminDto(User user, int playlistCount) => new()
    {
        Id = user.Id,
        Email = user.Email,
        DisplayName = user.DisplayName,
        Role = user.Role.ToString(),
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt,
        PlaylistCount = playlistCount
    };
}
