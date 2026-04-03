using System.Text.RegularExpressions;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;

namespace OttPlayer.Infrastructure.Services;

public class M3uParserService : IM3uParserService
{
    private static readonly Regex AttributeRegex = new(
        @"([a-zA-Z0-9\-]+)=""([^""]*)""|([a-zA-Z0-9\-]+)=([^\s,]+)",
        RegexOptions.Compiled);

    private static readonly Regex TvgNameRegex = new(
        @"tvg-name=""([^""]*)""|tvg-name=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TvgIdRegex = new(
        @"tvg-id=""([^""]*)""|tvg-id=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TvgLogoRegex = new(
        @"tvg-logo=""([^""]*)""|tvg-logo=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex GroupTitleRegex = new(
        @"group-title=""([^""]*)""|group-title=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TvgLanguageRegex = new(
        @"tvg-language=""([^""]*)""|tvg-language=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TvgCountryRegex = new(
        @"tvg-country=""([^""]*)""|tvg-country=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TvgShiftRegex = new(
        @"tvg-shift=""([^""]*)""|tvg-shift=([^\s,]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public async Task<IEnumerable<Channel>> ParseAsync(Stream content, string playlistId, string userId, CancellationToken ct = default)
    {
        using var reader = new StreamReader(content);
        var text = await reader.ReadToEndAsync(ct);
        return await ParseFromStringAsync(text, playlistId, userId, ct);
    }

    public Task<IEnumerable<Channel>> ParseFromStringAsync(string content, string playlistId, string userId, CancellationToken ct = default)
    {
        var channels = new List<Channel>();
        var lines = content.Split('\n');
        var order = 0;

        string? currentExtInf = null;
        string? currentExtGrp = null;

        for (var i = 0; i < lines.Length; i++)
        {
            ct.ThrowIfCancellationRequested();

            var line = lines[i].Trim();

            if (string.IsNullOrEmpty(line) || line.StartsWith("#EXTM3U"))
                continue;

            if (line.StartsWith("#EXTINF:"))
            {
                currentExtInf = line;
                continue;
            }

            if (line.StartsWith("#EXTGRP:", StringComparison.OrdinalIgnoreCase))
            {
                currentExtGrp = line[8..].Trim();
                if (string.IsNullOrWhiteSpace(currentExtGrp)) currentExtGrp = null;
                continue;
            }

            // Skip other directives
            if (line.StartsWith("#"))
                continue;

            // This is a URL line
            if (IsValidUrl(line))
            {
                var channel = new Channel
                {
                    PlaylistId = playlistId,
                    UserId = userId,
                    StreamUrl = line,
                    Order = order++,
                    CreatedAt = DateTime.UtcNow
                };

                if (currentExtInf != null)
                {
                    ParseExtInf(currentExtInf, channel);
                    currentExtInf = null;
                }
                else
                {
                    channel.Name = $"Channel {order}";
                }

                // #EXTGRP is a fallback — only used when group-title is absent
                if (channel.Group == null && currentExtGrp != null)
                    channel.Group = currentExtGrp;

                if (!string.IsNullOrWhiteSpace(channel.Name))
                    channels.Add(channel);
            }

            currentExtInf = null;
        }

        return Task.FromResult<IEnumerable<Channel>>(channels);
    }

    public bool IsValidM3u(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return false;

        var firstLine = content.TrimStart().Split('\n')[0].Trim();
        return firstLine.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase);
    }

    private static void ParseExtInf(string extInf, Channel channel)
    {
        // Format: #EXTINF:-1 tvg-id="..." tvg-name="..." tvg-logo="..." group-title="...",Channel Name
        var commaIndex = extInf.LastIndexOf(',');
        if (commaIndex >= 0 && commaIndex < extInf.Length - 1)
            channel.Name = extInf[(commaIndex + 1)..].Trim();
        else
            channel.Name = "Unknown Channel";

        // Extract attributes
        channel.TvgId = ExtractAttribute(TvgIdRegex, extInf);
        channel.TvgName = ExtractAttribute(TvgNameRegex, extInf);
        channel.Logo = ExtractAttribute(TvgLogoRegex, extInf);
        channel.Group = ExtractAttribute(GroupTitleRegex, extInf);
        channel.TvgLanguage = ExtractAttribute(TvgLanguageRegex, extInf);
        channel.TvgCountry = ExtractAttribute(TvgCountryRegex, extInf);
        channel.TvgShift = ExtractAttribute(TvgShiftRegex, extInf);

        // Clean up empty strings
        if (string.IsNullOrWhiteSpace(channel.TvgId)) channel.TvgId = null;
        if (string.IsNullOrWhiteSpace(channel.TvgName)) channel.TvgName = null;
        if (string.IsNullOrWhiteSpace(channel.Logo)) channel.Logo = null;
        if (string.IsNullOrWhiteSpace(channel.Group)) channel.Group = null;
        if (string.IsNullOrWhiteSpace(channel.TvgLanguage)) channel.TvgLanguage = null;
        if (string.IsNullOrWhiteSpace(channel.TvgCountry)) channel.TvgCountry = null;
        if (string.IsNullOrWhiteSpace(channel.TvgShift)) channel.TvgShift = null;

        // Parse all extra attributes
        foreach (Match match in AttributeRegex.Matches(extInf))
        {
            var key = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[3].Value;
            var value = match.Groups[2].Success ? match.Groups[2].Value : match.Groups[4].Value;

            if (!string.IsNullOrEmpty(key) && !IsKnownAttribute(key))
                channel.ExtraAttributes[key] = value;
        }
    }

    private static string? ExtractAttribute(Regex regex, string input)
    {
        var match = regex.Match(input);
        if (!match.Success) return null;

        return match.Groups[1].Success
            ? match.Groups[1].Value
            : match.Groups[2].Value;
    }

    private static bool IsKnownAttribute(string key) =>
        key.Equals("tvg-id", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("tvg-name", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("tvg-logo", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("group-title", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("tvg-language", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("tvg-country", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("tvg-shift", StringComparison.OrdinalIgnoreCase);

    private static bool IsValidUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uriResult) &&
        (uriResult.Scheme == Uri.UriSchemeHttp ||
         uriResult.Scheme == Uri.UriSchemeHttps ||
         url.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ||
         url.StartsWith("rtmp://", StringComparison.OrdinalIgnoreCase) ||
         url.StartsWith("udp://", StringComparison.OrdinalIgnoreCase) ||
         url.StartsWith("rtp://", StringComparison.OrdinalIgnoreCase));
}
