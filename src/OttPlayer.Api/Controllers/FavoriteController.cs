using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Interfaces;
using System.Security.Claims;

namespace OttPlayer.Api.Controllers;

/// <summary>
/// Manage favorite channels per user.
/// </summary>
[ApiController]
[Route("api/v1/channels/{channelId}/favorite")]
[Authorize]
[Produces("application/json")]
public class FavoriteController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoriteController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    /// <summary>Add a channel to favorites.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AddFavorite(string channelId, CancellationToken ct)
    {
        await _favoriteService.AddFavoriteAsync(channelId, GetUserId(), ct);
        return Ok(ApiResponse.OkEmpty());
    }

    /// <summary>Remove a channel from favorites.</summary>
    [HttpDelete]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveFavorite(string channelId, CancellationToken ct)
    {
        await _favoriteService.RemoveFavoriteAsync(channelId, GetUserId(), ct);
        return Ok(ApiResponse.OkEmpty());
    }

    private string GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID not found in token.");
}
