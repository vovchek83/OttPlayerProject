using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OttPlayer.Application.DTOs.Channel;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Interfaces;
using System.Security.Claims;

namespace OttPlayer.Api.Controllers;

/// <summary>
/// Channel browsing — list channels, filter by group, search, and retrieve stream URLs.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
[Produces("application/json")]
public class ChannelController : ControllerBase
{
    private readonly IChannelService _channelService;

    public ChannelController(IChannelService channelService)
    {
        _channelService = channelService;
    }

    /// <summary>List channels for a given playlist with optional filtering and search.</summary>
    /// <param name="playlistId">The playlist ID.</param>
    /// <param name="page">Page number (default 1).</param>
    /// <param name="pageSize">Results per page (default 50, max 200).</param>
    /// <param name="group">Filter by group/category.</param>
    /// <param name="search">Search by channel name.</param>
    /// <response code="200">Paged list of channels.</response>
    [HttpGet("playlists/{playlistId}/channels")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ChannelDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChannels(
        string playlistId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? group = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 200) pageSize = 200;

        var userId = GetUserId();
        var result = await _channelService.GetChannelsAsync(playlistId, userId, page, pageSize, group, search, ct);
        return Ok(ApiResponse<PagedResult<ChannelDto>>.Ok(result));
    }

    /// <summary>Get all channel groups (categories) for a playlist.</summary>
    /// <param name="playlistId">The playlist ID.</param>
    /// <response code="200">List of groups with channel counts.</response>
    [HttpGet("playlists/{playlistId}/groups")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ChannelGroupDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGroups(string playlistId, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _channelService.GetGroupsAsync(playlistId, userId, ct);
        return Ok(ApiResponse<IEnumerable<ChannelGroupDto>>.Ok(result));
    }

    /// <summary>Get the stream URL for a specific channel.</summary>
    /// <param name="channelId">The channel ID.</param>
    /// <response code="200">Channel stream URL.</response>
    /// <response code="404">Channel not found.</response>
    [HttpGet("channels/{channelId}/stream")]
    [ProducesResponseType(typeof(ApiResponse<ChannelStreamUrlDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStreamUrl(string channelId, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _channelService.GetStreamUrlAsync(channelId, userId, ct);
        return Ok(ApiResponse<ChannelStreamUrlDto>.Ok(result));
    }

    private string GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID not found in token.");
}
