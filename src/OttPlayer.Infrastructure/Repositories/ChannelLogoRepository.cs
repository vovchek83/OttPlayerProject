using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class ChannelLogoRepository : IChannelLogoRepository
{
    private readonly IMongoCollection<ChannelLogoEntry> _collection;

    public ChannelLogoRepository(MongoDbContext context)
    {
        _collection = context.ChannelLogos;
    }

    public async Task<IEnumerable<ChannelLogoEntry>> GetByNamesAsync(IEnumerable<string> normalizedNames, CancellationToken ct = default)
    {
        var names = normalizedNames.ToList();
        if (names.Count == 0) return Enumerable.Empty<ChannelLogoEntry>();

        return await _collection
            .Find(Builders<ChannelLogoEntry>.Filter.In(e => e.NormalizedName, names))
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<ChannelLogoEntry>> GetByTvgIdsAsync(IEnumerable<string> tvgIds, CancellationToken ct = default)
    {
        var ids = tvgIds.ToList();
        if (ids.Count == 0) return Enumerable.Empty<ChannelLogoEntry>();

        return await _collection
            .Find(Builders<ChannelLogoEntry>.Filter.In(e => e.TvgId, ids))
            .ToListAsync(ct);
    }

    public async Task BulkUpsertAsync(IEnumerable<ChannelLogoEntry> entries, CancellationToken ct = default)
    {
        var list = entries.ToList();
        if (list.Count == 0) return;

        var writes = list.Select(entry =>
        {
            entry.Id = ObjectId.GenerateNewId().ToString();
            entry.UpdatedAt = DateTime.UtcNow;

            var filter = Builders<ChannelLogoEntry>.Filter.Eq(e => e.NormalizedName, entry.NormalizedName);
            var update = Builders<ChannelLogoEntry>.Update
                .Set(e => e.LogoUrl, entry.LogoUrl)
                .Set(e => e.TvgId, entry.TvgId)
                .Set(e => e.UpdatedAt, entry.UpdatedAt)
                .SetOnInsert(e => e.Id, entry.Id)
                .SetOnInsert(e => e.NormalizedName, entry.NormalizedName);

            return new UpdateOneModel<ChannelLogoEntry>(filter, update) { IsUpsert = true };
        }).ToList();

        await _collection.BulkWriteAsync(writes, new BulkWriteOptions { IsOrdered = false }, ct);
    }
}
