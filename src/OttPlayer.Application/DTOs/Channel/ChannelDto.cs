namespace OttPlayer.Application.DTOs.Channel;

public class ChannelDto
{
    public string Id { get; set; } = string.Empty;
    public string PlaylistId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string StreamUrl { get; set; } = string.Empty;
    public string? Logo { get; set; }
    public string? Group { get; set; }
    public string? TvgId { get; set; }
    public string? TvgName { get; set; }
    public string? TvgLanguage { get; set; }
    public string? TvgCountry { get; set; }
    public int Order { get; set; }
    public bool IsFavorite { get; set; }
}

public class ChannelStreamUrlDto
{
    public string ChannelId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string StreamUrl { get; set; } = string.Empty;
}

public class ChannelGroupDto
{
    public string Name { get; set; } = string.Empty;
    public int ChannelCount { get; set; }
}
