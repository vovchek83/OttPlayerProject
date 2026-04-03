using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class ChannelRepository : IChannelRepository
{
    private readonly IMongoCollection<Channel> _collection;

    public ChannelRepository(MongoDbContext context)
    {
        _collection = context.Channels;
    }

    public async Task<Channel?> GetByIdAsync(string id, CancellationToken ct = default)
        => await _collection.Find(c => c.Id == id).FirstOrDefaultAsync(ct);

    public async Task<IEnumerable<Channel>> GetByPlaylistIdAsync(string playlistId, int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(c => c.PlaylistId == playlistId)
            .SortBy(c => c.Order)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<Channel>> GetByPlaylistIdAsync(string playlistId, CancellationToken ct = default)
        => await _collection
            .Find(c => c.PlaylistId == playlistId)
            .SortBy(c => c.Order)
            .ToListAsync(ct);

    public async Task<IEnumerable<string>> GetGroupsByPlaylistIdAsync(string playlistId, CancellationToken ct = default)
    {
        var groups = await _collection
            .Distinct<string>("group", Builders<Channel>.Filter.Eq(c => c.PlaylistId, playlistId))
            .ToListAsync(ct);

        return groups.Where(g => g != null).OrderBy(g => g);
    }

    public async Task<IEnumerable<Channel>> SearchAsync(string playlistId, string query, CancellationToken ct = default)
    {
        // Use text search if available, fall back to regex
        var filter = Builders<Channel>.Filter.And(
            Builders<Channel>.Filter.Eq(c => c.PlaylistId, playlistId),
            Builders<Channel>.Filter.Regex(c => c.Name, new BsonRegularExpression(query, "i"))
        );

        return await _collection
            .Find(filter)
            .SortBy(c => c.Order)
            .Limit(500)
            .ToListAsync(ct);
    }

    public async Task<long> CountByPlaylistIdAsync(string playlistId, CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(c => c.PlaylistId == playlistId, cancellationToken: ct);

    public async Task BulkInsertAsync(IEnumerable<Channel> channels, CancellationToken ct = default)
    {
        var channelList = channels.ToList();
        if (!channelList.Any()) return;

        foreach (var channel in channelList)
            channel.Id = ObjectId.GenerateNewId().ToString();

        await _collection.InsertManyAsync(channelList, cancellationToken: ct);
    }

    public async Task DeleteByPlaylistIdAsync(string playlistId, CancellationToken ct = default)
        => await _collection.DeleteManyAsync(c => c.PlaylistId == playlistId, cancellationToken: ct);

    public async Task DeleteByUserIdAsync(string userId, CancellationToken ct = default)
        => await _collection.DeleteManyAsync(c => c.UserId == userId, cancellationToken: ct);
}
