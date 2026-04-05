using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class FavoriteService : IFavoriteService
{
    private readonly IFavoriteRepository _favoriteRepo;
    private readonly IChannelRepository _channelRepo;
    private readonly IPlaylistRepository _playlistRepo;

    public FavoriteService(
        IFavoriteRepository favoriteRepo,
        IChannelRepository channelRepo,
        IPlaylistRepository playlistRepo)
    {
        _favoriteRepo = favoriteRepo;
        _channelRepo = channelRepo;
        _playlistRepo = playlistRepo;
    }

    public async Task AddFavoriteAsync(string channelId, string userId, CancellationToken ct = default)
    {
        var channel = await _channelRepo.GetByIdAsync(channelId, ct)
            ?? throw new NotFoundException("Channel", channelId);

        var playlist = await _playlistRepo.GetByIdAsync(channel.PlaylistId, ct)
            ?? throw new NotFoundException("Playlist", channel.PlaylistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this channel.");

        var alreadyExists = await _favoriteRepo.ExistsAsync(userId, channelId, ct);
        if (alreadyExists) return;

        await _favoriteRepo.AddAsync(new Favorite
        {
            UserId = userId,
            ChannelId = channelId,
            PlaylistId = channel.PlaylistId,
        }, ct);
    }

    public async Task RemoveFavoriteAsync(string channelId, string userId, CancellationToken ct = default)
        => await _favoriteRepo.RemoveAsync(userId, channelId, ct);
}
