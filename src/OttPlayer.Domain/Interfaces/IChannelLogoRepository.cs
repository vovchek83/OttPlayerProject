using OttPlayer.Domain.Entities;

namespace OttPlayer.Domain.Interfaces;

public interface IChannelLogoRepository
{
    /// <summary>Look up logos by a batch of normalized names. Returns only entries that exist.</summary>
    Task<IEnumerable<ChannelLogoEntry>> GetByNamesAsync(IEnumerable<string> normalizedNames, CancellationToken ct = default);

    /// <summary>Look up logos by a batch of tvg-ids. Returns only entries that exist.</summary>
    Task<IEnumerable<ChannelLogoEntry>> GetByTvgIdsAsync(IEnumerable<string> tvgIds, CancellationToken ct = default);

    /// <summary>Insert or update logo entries (keyed by normalizedName).</summary>
    Task BulkUpsertAsync(IEnumerable<ChannelLogoEntry> entries, CancellationToken ct = default);
}
