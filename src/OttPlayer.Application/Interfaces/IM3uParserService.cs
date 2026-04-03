using OttPlayer.Domain.Entities;

namespace OttPlayer.Application.Interfaces;

public interface IM3uParserService
{
    Task<IEnumerable<Channel>> ParseAsync(Stream content, string playlistId, string userId, CancellationToken ct = default);
    Task<IEnumerable<Channel>> ParseFromStringAsync(string content, string playlistId, string userId, CancellationToken ct = default);
    bool IsValidM3u(string content);
}
