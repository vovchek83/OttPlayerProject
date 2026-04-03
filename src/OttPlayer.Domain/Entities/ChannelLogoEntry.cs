namespace OttPlayer.Domain.Entities;

public class ChannelLogoEntry
{
    public string Id { get; set; } = string.Empty;
    /// <summary>Lowercase trimmed channel name used as lookup key.</summary>
    public string NormalizedName { get; set; } = string.Empty;
    /// <summary>tvg-id value when present — higher-confidence match key.</summary>
    public string? TvgId { get; set; }
    public string LogoUrl { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
