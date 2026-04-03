using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OttPlayer.Application.DTOs.Admin;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.DTOs.Playlist;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Enums;

namespace OttPlayer.Api.Controllers;

/// <summary>
/// Admin panel endpoints — manage users, playlists, and view audit logs.
/// Requires the Admin role.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogService _logService;

    public AdminController(IAdminService adminService, ILogService logService)
    {
        _adminService = adminService;
        _logService = logService;
    }

    // ─── Users ───────────────────────────────────────────────────────────────

    /// <summary>List all registered users (paginated).</summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 20;

        var result = await _adminService.GetUsersAsync(page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<AdminUserDto>>.Ok(result));
    }

    /// <summary>Get details of a specific user by ID.</summary>
    [HttpGet("users/{userId}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUser(string userId, CancellationToken ct)
    {
        var result = await _adminService.GetUserAsync(userId, ct);
        return Ok(ApiResponse<AdminUserDto>.Ok(result));
    }

    /// <summary>Delete a user and all their data (playlists + channels).</summary>
    [HttpDelete("users/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken ct)
    {
        await _adminService.DeleteUserAsync(userId, ct);
        return NoContent();
    }

    /// <summary>Activate or deactivate a user account.</summary>
    [HttpPatch("users/{userId}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetUserStatus(
        string userId,
        [FromBody] SetUserStatusRequest request,
        CancellationToken ct)
    {
        await _adminService.SetUserActiveStatusAsync(userId, request.IsActive, ct);
        return NoContent();
    }

    // ─── Playlists ────────────────────────────────────────────────────────────

    /// <summary>Get all playlists belonging to a specific user.</summary>
    [HttpGet("users/{userId}/playlists")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlaylistDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserPlaylists(string userId, CancellationToken ct)
    {
        var result = await _adminService.GetUserPlaylistsAsync(userId, ct);
        return Ok(ApiResponse<IEnumerable<PlaylistDto>>.Ok(result));
    }

    /// <summary>Admin-delete any playlist by ID (regardless of owner).</summary>
    [HttpDelete("playlists/{playlistId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePlaylist(string playlistId, CancellationToken ct)
    {
        await _adminService.DeletePlaylistAsync(playlistId, ct);
        return NoContent();
    }

    // ─── Logs ─────────────────────────────────────────────────────────────────

    /// <summary>Get all audit logs (paginated, newest first).</summary>
    [HttpGet("logs")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LogEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 200) pageSize = 50;

        var result = await _logService.GetLogsAsync(page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<LogEntryDto>>.Ok(result));
    }

    /// <summary>Get audit logs for a specific user.</summary>
    [HttpGet("logs/users/{userId}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LogEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserLogs(
        string userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _logService.GetLogsByUserAsync(userId, page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<LogEntryDto>>.Ok(result));
    }

    /// <summary>Get audit logs filtered by action type.</summary>
    [HttpGet("logs/actions/{action}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LogEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLogsByAction(
        LogAction action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _logService.GetLogsByActionAsync(action, page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<LogEntryDto>>.Ok(result));
    }
}

public class SetUserStatusRequest
{
    public bool IsActive { get; set; }
}
