using System.ComponentModel.DataAnnotations;

namespace OttPlayer.Application.DTOs.Playlist;

public class CreatePlaylistFromUrlRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Url]
    public string Url { get; set; } = string.Empty;
}
