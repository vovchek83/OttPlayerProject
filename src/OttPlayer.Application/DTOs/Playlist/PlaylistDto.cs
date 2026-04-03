namespace OttPlayer.Application.DTOs.Playlist;

public class PlaylistDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public int ChannelCount { get; set; }
    public bool IsValid { get; set; }
    public string? ValidationError { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
