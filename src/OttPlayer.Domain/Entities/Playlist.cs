namespace OttPlayer.Domain.Entities;

public class Playlist
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public PlaylistSource Source { get; set; } = PlaylistSource.Upload;
    public string? SourceUrl { get; set; }
    public int ChannelCount { get; set; }
    public bool IsValid { get; set; }
    public string? ValidationError { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}

public enum PlaylistSource
{
    Upload = 0,
    Url = 1
}
