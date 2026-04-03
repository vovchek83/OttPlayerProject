using Microsoft.Extensions.Logging;
using OttPlayer.Application.DTOs.Playlist;
using OttPlayer.Application.Exceptions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class PlaylistService : IPlaylistService
{
    private readonly IPlaylistRepository _playlistRepo;
    private readonly IChannelRepository _channelRepo;
    private readonly IChannelLogoRepository _logoRepo;
    private readonly IM3uParserService _parser;
    private readonly ILogService _logService;
    private readonly ILogger<PlaylistService> _logger;

    private const long MaxFileSizeBytes = 50 * 1024 * 1024; // 50 MB
    private const int MaxPlaylistsPerUser = 50;

    public PlaylistService(
        IPlaylistRepository playlistRepo,
        IChannelRepository channelRepo,
        IChannelLogoRepository logoRepo,
        IM3uParserService parser,
        ILogService logService,
        ILogger<PlaylistService> logger)
    {
        _playlistRepo = playlistRepo;
        _channelRepo = channelRepo;
        _logoRepo = logoRepo;
        _parser = parser;
        _logService = logService;
        _logger = logger;
    }

    public async Task<PlaylistDto> UploadPlaylistAsync(
        string userId, string name, string? description,
        Stream content, string fileName, CancellationToken ct = default)
    {
        if (content.Length > MaxFileSizeBytes)
            throw new ValidationException($"File size exceeds the maximum allowed size of {MaxFileSizeBytes / 1024 / 1024} MB.");

        var userPlaylistCount = await _playlistRepo.CountByUserIdAsync(userId, ct);
        if (userPlaylistCount >= MaxPlaylistsPerUser)
            throw new ValidationException($"Maximum number of playlists ({MaxPlaylistsPerUser}) reached.");

        using var reader = new StreamReader(content);
        var rawContent = await reader.ReadToEndAsync(ct);

        if (!_parser.IsValidM3u(rawContent))
            throw new ValidationException("Invalid M3U/M3U8 format. File must start with #EXTM3U.");

        var playlist = new Playlist
        {
            UserId = userId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Source = PlaylistSource.Upload,
            IsValid = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        playlist = await _playlistRepo.CreateAsync(playlist, ct);

        try
        {
            var channels = (await _parser.ParseFromStringAsync(rawContent, playlist.Id, userId, ct)).ToList();

            if (channels.Count == 0)
                throw new ValidationException("No channels found in the playlist.");

            await EnrichWithLogosAsync(channels, ct);
            await _channelRepo.BulkInsertAsync(channels, ct);

            playlist.ChannelCount = channels.Count;
            playlist.IsValid = true;
            playlist.UpdatedAt = DateTime.UtcNow;
            await _playlistRepo.UpdateAsync(playlist, ct);

            await _logService.LogAsync(userId, null, LogAction.PlaylistUpload,
                $"Playlist '{name}' uploaded with {channels.Count} channels", ct: ct);

            _logger.LogInformation("Playlist {Name} uploaded for user {UserId} with {Count} channels",
                name, userId, channels.Count);
        }
        catch (Exception ex) when (ex is not ValidationException)
        {
            playlist.IsValid = false;
            playlist.ValidationError = ex.Message;
            await _playlistRepo.UpdateAsync(playlist, ct);
            throw;
        }

        return MapToDto(playlist);
    }

    public async Task<PlaylistDto> AddPlaylistFromUrlAsync(
        string userId, CreatePlaylistFromUrlRequest request, CancellationToken ct = default)
    {
        var userPlaylistCount = await _playlistRepo.CountByUserIdAsync(userId, ct);
        if (userPlaylistCount >= MaxPlaylistsPerUser)
            throw new ValidationException($"Maximum number of playlists ({MaxPlaylistsPerUser}) reached.");

        var playlist = new Playlist
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Source = PlaylistSource.Url,
            SourceUrl = request.Url,
            IsValid = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        playlist = await _playlistRepo.CreateAsync(playlist, ct);

        try
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var response = await httpClient.GetAsync(request.Url, ct);
            response.EnsureSuccessStatusCode();

            var rawContent = await response.Content.ReadAsStringAsync(ct);

            if (!_parser.IsValidM3u(rawContent))
                throw new ValidationException("URL does not point to a valid M3U/M3U8 playlist.");

            var channels = (await _parser.ParseFromStringAsync(rawContent, playlist.Id, userId, ct)).ToList();

            if (channels.Count == 0)
                throw new ValidationException("No channels found in the playlist.");

            await EnrichWithLogosAsync(channels, ct);
            await _channelRepo.BulkInsertAsync(channels, ct);

            playlist.ChannelCount = channels.Count;
            playlist.IsValid = true;
            playlist.UpdatedAt = DateTime.UtcNow;
            await _playlistRepo.UpdateAsync(playlist, ct);

            await _logService.LogAsync(userId, null, LogAction.PlaylistUpload,
                $"Playlist '{request.Name}' added from URL with {channels.Count} channels", ct: ct);
        }
        catch (Exception ex) when (ex is not ValidationException)
        {
            playlist.IsValid = false;
            playlist.ValidationError = ex.Message;
            await _playlistRepo.UpdateAsync(playlist, ct);
            throw;
        }

        return MapToDto(playlist);
    }

    public async Task<IEnumerable<PlaylistDto>> GetUserPlaylistsAsync(string userId, CancellationToken ct = default)
    {
        var playlists = await _playlistRepo.GetByUserIdAsync(userId, ct);
        await _logService.LogAsync(userId, null, LogAction.PlaylistFetch, "User playlists fetched", ct: ct);
        return playlists.Where(p => !p.IsDeleted).Select(MapToDto);
    }

    public async Task<PlaylistDto> GetPlaylistAsync(string playlistId, string userId, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this playlist.");

        return MapToDto(playlist);
    }

    public async Task DeletePlaylistAsync(string playlistId, string userId, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this playlist.");

        await _channelRepo.DeleteByPlaylistIdAsync(playlistId, ct);
        await _playlistRepo.DeleteAsync(playlistId, ct);

        await _logService.LogAsync(userId, null, LogAction.PlaylistDelete,
            $"Playlist '{playlist.Name}' deleted", ct: ct);

        _logger.LogInformation("Playlist {PlaylistId} deleted by user {UserId}", playlistId, userId);
    }

    public async Task<PlaylistDto> RefreshPlaylistAsync(string playlistId, string userId, CancellationToken ct = default)
    {
        var playlist = await _playlistRepo.GetByIdAsync(playlistId, ct)
            ?? throw new NotFoundException("Playlist", playlistId);

        if (playlist.UserId != userId)
            throw new ForbiddenException("You do not have access to this playlist.");

        if (playlist.Source != PlaylistSource.Url || string.IsNullOrEmpty(playlist.SourceUrl))
            throw new ValidationException("Only URL-based playlists can be refreshed.");

        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var response = await httpClient.GetAsync(playlist.SourceUrl, ct);
        response.EnsureSuccessStatusCode();

        var rawContent = await response.Content.ReadAsStringAsync(ct);

        if (!_parser.IsValidM3u(rawContent))
            throw new ValidationException("URL no longer points to a valid M3U/M3U8 playlist.");

        await _channelRepo.DeleteByPlaylistIdAsync(playlistId, ct);

        var channels = (await _parser.ParseFromStringAsync(rawContent, playlistId, userId, ct)).ToList();
        await EnrichWithLogosAsync(channels, ct);
        await _channelRepo.BulkInsertAsync(channels, ct);

        playlist.ChannelCount = channels.Count;
        playlist.IsValid = true;
        playlist.UpdatedAt = DateTime.UtcNow;
        await _playlistRepo.UpdateAsync(playlist, ct);

        _logger.LogInformation("Playlist {PlaylistId} refreshed with {Count} channels", playlistId, channels.Count);

        return MapToDto(playlist);
    }

    /// <summary>
    /// Saves logos from channels that have them, then fills in logos for channels that don't.
    /// Matching priority: tvg-id first, then normalized channel name.
    /// </summary>
    private async Task EnrichWithLogosAsync(List<Channel> channels, CancellationToken ct)
    {
        // 1. Save logos from channels that have them
        var withLogo = channels.Where(c => !string.IsNullOrWhiteSpace(c.Logo)).ToList();
        if (withLogo.Count > 0)
        {
            var entries = withLogo.Select(c => new ChannelLogoEntry
            {
                NormalizedName = c.Name.Trim().ToLowerInvariant(),
                TvgId = string.IsNullOrWhiteSpace(c.TvgId) ? null : c.TvgId.Trim(),
                LogoUrl = c.Logo!
            });
            await _logoRepo.BulkUpsertAsync(entries, ct);
        }

        // 2. Fill in missing logos
        var withoutLogo = channels.Where(c => string.IsNullOrWhiteSpace(c.Logo)).ToList();
        if (withoutLogo.Count == 0) return;

        // Look up by tvg-id first (more reliable)
        var tvgIds = withoutLogo
            .Where(c => !string.IsNullOrWhiteSpace(c.TvgId))
            .Select(c => c.TvgId!)
            .Distinct()
            .ToList();

        var byTvgId = (await _logoRepo.GetByTvgIdsAsync(tvgIds, ct))
            .ToDictionary(e => e.TvgId!, e => e.LogoUrl);

        // Look up by name for the rest
        var namesToLookup = withoutLogo
            .Where(c => string.IsNullOrWhiteSpace(c.TvgId) || !byTvgId.ContainsKey(c.TvgId!))
            .Select(c => c.Name.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        var byName = (await _logoRepo.GetByNamesAsync(namesToLookup, ct))
            .ToDictionary(e => e.NormalizedName, e => e.LogoUrl);

        // Apply
        foreach (var ch in withoutLogo)
        {
            if (!string.IsNullOrWhiteSpace(ch.TvgId) && byTvgId.TryGetValue(ch.TvgId!, out var logoByTvg))
                ch.Logo = logoByTvg;
            else if (byName.TryGetValue(ch.Name.Trim().ToLowerInvariant(), out var logoByName))
                ch.Logo = logoByName;
        }
    }

    private static PlaylistDto MapToDto(Playlist p) => new()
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
    };
}
