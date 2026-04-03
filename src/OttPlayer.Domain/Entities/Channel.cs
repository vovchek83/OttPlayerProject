namespace OttPlayer.Domain.Entities;

public class Channel
{
    public string Id { get; set; } = string.Empty;
    public string PlaylistId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string StreamUrl { get; set; } = string.Empty;
    public string? Logo { get; set; }
    public string? Group { get; set; }
    public string? TvgId { get; set; }
    public string? TvgName { get; set; }
    public string? TvgLanguage { get; set; }
    public string? TvgCountry { get; set; }
    public string? TvgShift { get; set; }
    public Dictionary<string, string> ExtraAttributes { get; set; } = new();
    public int Order { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
