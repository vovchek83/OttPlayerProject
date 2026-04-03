using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.DTOs.Playlist;
using OttPlayer.Application.Interfaces;
using System.Security.Claims;

namespace OttPlayer.Api.Controllers;

/// <summary>
/// Playlist management — upload, list, refresh, and delete M3U/M3U8 playlists.
/// </summary>
[ApiController]
[Route("api/v1/playlists")]
[Authorize]
[Produces("application/json")]
public class PlaylistController : ControllerBase
{
    private readonly IPlaylistService _playlistService;

    public PlaylistController(IPlaylistService playlistService)
    {
        _playlistService = playlistService;
    }

    /// <summary>Upload an M3U/M3U8 playlist file.</summary>
    /// <response code="201">Playlist created and channels parsed.</response>
    /// <response code="400">Invalid file or playlist format.</response>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<PlaylistDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload(
        [FromForm] string name,
        [FromForm] string? description,
        IFormFile file,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<PlaylistDto>.Fail("No file provided."));

        var userId = GetUserId();
        var result = await _playlistService.UploadPlaylistAsync(
            userId, name, description, file.OpenReadStream(), file.FileName, ct);

        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<PlaylistDto>.Ok(result, "Playlist uploaded successfully."));
    }

    /// <summary>Add a playlist from a remote URL.</summary>
    /// <response code="201">Playlist fetched and channels parsed.</response>
    [HttpPost("url")]
    [ProducesResponseType(typeof(ApiResponse<PlaylistDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddFromUrl(
        [FromBody] CreatePlaylistFromUrlRequest request,
        CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _playlistService.AddPlaylistFromUrlAsync(userId, request, ct);

        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<PlaylistDto>.Ok(result, "Playlist added successfully."));
    }

    /// <summary>Get all playlists belonging to the current user.</summary>
    /// <response code="200">List of playlists.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlaylistDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _playlistService.GetUserPlaylistsAsync(userId, ct);
        return Ok(ApiResponse<IEnumerable<PlaylistDto>>.Ok(result));
    }

    /// <summary>Get a specific playlist by ID.</summary>
    /// <response code="200">Playlist details.</response>
    /// <response code="404">Playlist not found.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<PlaylistDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _playlistService.GetPlaylistAsync(id, userId, ct);
        return Ok(ApiResponse<PlaylistDto>.Ok(result));
    }

    /// <summary>Refresh a URL-based playlist (re-fetch and re-parse).</summary>
    /// <response code="200">Updated playlist with refreshed channel list.</response>
    [HttpPost("{id}/refresh")]
    [ProducesResponseType(typeof(ApiResponse<PlaylistDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(string id, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _playlistService.RefreshPlaylistAsync(id, userId, ct);
        return Ok(ApiResponse<PlaylistDto>.Ok(result, "Playlist refreshed."));
    }

    /// <summary>Delete a playlist and all its channels.</summary>
    /// <response code="204">Playlist deleted.</response>
    /// <response code="404">Playlist not found.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var userId = GetUserId();
        await _playlistService.DeletePlaylistAsync(id, userId, ct);
        return NoContent();
    }

    private string GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID not found in token.");
}
