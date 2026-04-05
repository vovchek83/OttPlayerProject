using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class FavoriteRepository : IFavoriteRepository
{
    private readonly IMongoCollection<Favorite> _collection;

    public FavoriteRepository(MongoDbContext context)
    {
        _collection = context.Favorites;
    }

    public async Task<IEnumerable<string>> GetChannelIdsByUserAndPlaylistAsync(
        string userId, string playlistId, CancellationToken ct = default)
    {
        var favorites = await _collection
            .Find(f => f.UserId == userId && f.PlaylistId == playlistId)
            .ToListAsync(ct);
        return favorites.Select(f => f.ChannelId);
    }

    public async Task<int> CountByUserAndPlaylistAsync(
        string userId, string playlistId, CancellationToken ct = default)
        => (int)await _collection.CountDocumentsAsync(
            f => f.UserId == userId && f.PlaylistId == playlistId, cancellationToken: ct);

    public async Task<bool> ExistsAsync(string userId, string channelId, CancellationToken ct = default)
        => await _collection.Find(f => f.UserId == userId && f.ChannelId == channelId).AnyAsync(ct);

    public async Task AddAsync(Favorite favorite, CancellationToken ct = default)
    {
        favorite.Id = ObjectId.GenerateNewId().ToString();
        await _collection.InsertOneAsync(favorite, cancellationToken: ct);
    }

    public async Task RemoveAsync(string userId, string channelId, CancellationToken ct = default)
        => await _collection.DeleteOneAsync(f => f.UserId == userId && f.ChannelId == channelId, ct);

    public async Task RemoveByPlaylistAsync(string userId, string playlistId, CancellationToken ct = default)
        => await _collection.DeleteManyAsync(f => f.UserId == userId && f.PlaylistId == playlistId, ct);
}
