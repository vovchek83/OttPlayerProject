using FluentAssertions;
using OttPlayer.Infrastructure.Services;
using Xunit;

namespace OttPlayer.Tests.Services;

public class M3uParserServiceTests
{
    private readonly M3uParserService _sut = new();

    private const string PlaylistId = "playlist123";
    private const string UserId = "user123";

    // ─── IsValidM3u ────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("#EXTM3U\n#EXTINF:-1,Channel\nhttp://example.com/stream", true)]
    [InlineData("#EXTM3U url-tvg=\"http://example.com\"\n#EXTINF:-1,Ch\nhttp://x.com/s", true)]
    [InlineData("not a playlist", false)]
    [InlineData("", false)]
    [InlineData("  \n\n  ", false)]
    [InlineData("PLS\nFile1=http://example.com", false)]
    public void IsValidM3u_ReturnsCorrectResult(string content, bool expected)
    {
        _sut.IsValidM3u(content).Should().Be(expected);
    }

    // ─── ParseFromStringAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task Parse_SimplePlaylist_ReturnsCorrectChannelCount()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1,Channel One
            http://example.com/stream1
            #EXTINF:-1,Channel Two
            http://example.com/stream2
            #EXTINF:-1,Channel Three
            http://example.com/stream3
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels.Should().HaveCount(3);
    }

    [Fact]
    public async Task Parse_ChannelWithAttributes_ExtractsMetadataCorrectly()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1 tvg-id="bbc1.uk" tvg-name="BBC One" tvg-logo="http://example.com/bbc.png" group-title="News" tvg-language="English" tvg-country="GB",BBC One
            http://example.com/bbc1
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels.Should().HaveCount(1);
        var ch = channels[0];
        ch.Name.Should().Be("BBC One");
        ch.TvgId.Should().Be("bbc1.uk");
        ch.TvgName.Should().Be("BBC One");
        ch.Logo.Should().Be("http://example.com/bbc.png");
        ch.Group.Should().Be("News");
        ch.TvgLanguage.Should().Be("English");
        ch.TvgCountry.Should().Be("GB");
        ch.StreamUrl.Should().Be("http://example.com/bbc1");
    }

    [Fact]
    public async Task Parse_AssignsCorrectOrder()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1,First
            http://example.com/1
            #EXTINF:-1,Second
            http://example.com/2
            #EXTINF:-1,Third
            http://example.com/3
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels[0].Order.Should().Be(0);
        channels[1].Order.Should().Be(1);
        channels[2].Order.Should().Be(2);
    }

    [Fact]
    public async Task Parse_SetsPlaylistIdAndUserId()
    {
        var m3u = "#EXTM3U\n#EXTINF:-1,Ch\nhttp://example.com/s";

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels.Single().PlaylistId.Should().Be(PlaylistId);
        channels.Single().UserId.Should().Be(UserId);
    }

    [Fact]
    public async Task Parse_EmptyPlaylist_ReturnsEmpty()
    {
        var m3u = "#EXTM3U\n# This is a comment\n";
        var channels = await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId);
        channels.Should().BeEmpty();
    }

    [Fact]
    public async Task Parse_SkipsInvalidUrls()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1,Valid Channel
            http://example.com/valid
            #EXTINF:-1,Invalid Channel
            not-a-url
            #EXTINF:-1,Another Valid
            https://example.com/another
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels.Should().HaveCount(2);
        channels.Should().OnlyContain(c => c.StreamUrl.StartsWith("http"));
    }

    [Fact]
    public async Task Parse_ChannelWithMultipleGroups_HandlesCorrectly()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1 group-title="Sports",Sports Channel
            http://example.com/sports
            #EXTINF:-1 group-title="News",News Channel
            http://example.com/news
            #EXTINF:-1 group-title="Sports",Another Sports
            http://example.com/sports2
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        channels.Should().HaveCount(3);
        channels.Count(c => c.Group == "Sports").Should().Be(2);
        channels.Count(c => c.Group == "News").Should().Be(1);
    }

    [Fact]
    public async Task Parse_RtspAndRtmpUrls_AreAccepted()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1,RTSP Channel
            rtsp://example.com/live/stream
            #EXTINF:-1,RTMP Channel
            rtmp://example.com/live/stream
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();
        channels.Should().HaveCount(2);
    }

    [Fact]
    public async Task Parse_WithWindowsLineEndings_ParsesCorrectly()
    {
        var m3u = "#EXTM3U\r\n#EXTINF:-1,Channel\r\nhttp://example.com/stream\r\n";

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();
        channels.Should().HaveCount(1);
        channels[0].Name.Should().Be("Channel");
    }

    [Fact]
    public async Task Parse_ChannelNameAfterComma_IsExtractedCorrectly()
    {
        var m3u = """
            #EXTM3U
            #EXTINF:-1 tvg-id="test",My Channel Name With Commas, Extra
            http://example.com/stream
            """;

        var channels = (await _sut.ParseFromStringAsync(m3u, PlaylistId, UserId)).ToList();

        // Name should be everything after the last comma in EXTINF line
        channels[0].Name.Should().Contain("Extra");
    }
}
