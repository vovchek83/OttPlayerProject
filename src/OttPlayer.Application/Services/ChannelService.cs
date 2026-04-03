using OttPlayer.Application.DTOs.Channel;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class ChannelService : IChannelService
{
    private readonly IChannelRepository _channelRepo;
    private readonly IPlaylistRepository _playlistRepo;
    private readonly ILogService _logService;

    public ChannelService(
        IChannelRepository channelRepo,
        IPlaylistRepository playlistRepo,
        ILogService logService)
    {
        _channelRepo = channelRepo;
        _playlistRepo = playlistRepo;
        _logService = logService;
    }

    public async Task<PagedResult<ChannelDto>> GetChannelsAsync(
        string playlistId, string userId, int page, int pageSize,
        string? group = null, string? search = null, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this playlist.");

        IEnumerable<Channel> channels;

        if (!string.IsNullOrWhiteSpace(search))
        {
            channels = await _channelRepo.SearchAsync(playlistId, search, ct);
            if (!string.IsNullOrWhiteSpace(group))
                channels = channels.Where(c => c.Group == group);
        }
        else if (!string.IsNullOrWhiteSpace(group))
        {
            var all = await _channelRepo.GetByPlaylistIdAsync(playlistId, ct);
            channels = all.Where(c => c.Group == group);
        }
        else
        {
            channels = await _channelRepo.GetByPlaylistIdAsync(playlistId, page, pageSize, ct);
            var total = await _channelRepo.CountByPlaylistIdAsync(playlistId, ct);

            await _logService.LogAsync(userId, null, LogAction.ChannelFetch,
                $"Channels fetched for playlist {playlistId}", ct: ct);

            return PagedResult<ChannelDto>.Create(
                channels.Select(MapToDto), page, pageSize, total);
        }

        var channelList = channels.ToList();
        var skip = (page - 1) * pageSize;
        var paged = channelList.Skip(skip).Take(pageSize);

        await _logService.LogAsync(userId, null, LogAction.ChannelFetch,
            $"Channels fetched for playlist {playlistId}", ct: ct);

        return PagedResult<ChannelDto>.Create(paged.Select(MapToDto), page, pageSize, channelList.Count);
    }

    public async Task<ChannelStreamUrlDto> GetStreamUrlAsync(string channelId, string userId, CancellationToken ct = default)
    {
        var channel = await _channelRepo.GetByIdAsync(channelId, ct)
            ?? throw new NotFoundException("Channel", channelId);

        var playlist = await _playlistRepo.GetByIdAsync(channel.PlaylistId, ct)
            ?? throw new NotFoundException("Playlist", channel.PlaylistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this channel.");

        await _logService.LogAsync(userId, null, LogAction.StreamUrlFetch,
            $"Stream URL fetched for channel {channelId}", ct: ct);

        return new ChannelStreamUrlDto
        {
            ChannelId = channel.Id,
            Name = channel.Name,
            StreamUrl = channel.StreamUrl
        };
    }

    public async Task<IEnumerable<ChannelGroupDto>> GetGroupsAsync(string playlistId, string userId, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this playlist.");

        var groups = await _channelRepo.GetGroupsByPlaylistIdAsync(playlistId, ct);
        var allChannels = await _channelRepo.GetByPlaylistIdAsync(playlistId, ct);

        var channelsByGroup = allChannels
            .GroupBy(c => c.Group ?? "Ungrouped")
            .ToDictionary(g => g.Key, g => g.Count());

        return groups.Select(g => new ChannelGroupDto
        {
            Name = g,
            ChannelCount = channelsByGroup.GetValueOrDefault(g, 0)
        });
    }

    private static ChannelDto MapToDto(Channel c) => new()
    {
        Id = c.Id,
        PlaylistId = c.PlaylistId,
        Name = c.Name,
        StreamUrl = c.StreamUrl,
        Logo = c.Logo,
        Group = c.Group,
        TvgId = c.TvgId,
        TvgName = c.TvgName,
        TvgLanguage = c.TvgLanguage,
        TvgCountry = c.TvgCountry,
        Order = c.Order
    };
}
