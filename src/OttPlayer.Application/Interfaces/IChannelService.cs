using OttPlayer.Application.DTOs.Channel;
using OttPlayer.Application.DTOs.Common;

namespace OttPlayer.Application.Interfaces;

public interface IChannelService
{
    Task<PagedResult<ChannelDto>> GetChannelsAsync(string playlistId, string userId, int page, int pageSize, string? group = null, string? search = null, CancellationToken ct = default);
    Task<ChannelStreamUrlDto> GetStreamUrlAsync(string channelId, string userId, CancellationToken ct = default);
    Task<IEnumerable<ChannelGroupDto>> GetGroupsAsync(string playlistId, string userId, CancellationToken ct = default);
}
