using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class PlaylistRepository : IPlaylistRepository
{
    private readonly IMongoCollection<Playlist> _collection;

    public PlaylistRepository(MongoDbContext context)
    {
        _collection = context.Playlists;
    }

    public async Task<Playlist?> GetByIdAsync(string id, CancellationToken ct = default)
        => await _collection.Find(p => p.Id == id && !p.IsDeleted).FirstOrDefaultAsync(ct);

    public async Task<IEnumerable<Playlist>> GetByUserIdAsync(string userId, CancellationToken ct = default)
        => await _collection
            .Find(p => p.UserId == userId && !p.IsDeleted)
            .SortByDescending(p => p.CreatedAt)
            .ToListAsync(ct);

    public async Task<IEnumerable<Playlist>> GetAllAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(p => !p.IsDeleted)
            .SortByDescending(p => p.CreatedAt)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<long> CountAsync(CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(p => !p.IsDeleted, cancellationToken: ct);

    public async Task<long> CountByUserIdAsync(string userId, CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(p => p.UserId == userId && !p.IsDeleted, cancellationToken: ct);

    public async Task<Playlist> CreateAsync(Playlist playlist, CancellationToken ct = default)
    {
        playlist.Id = ObjectId.GenerateNewId().ToString();
        await _collection.InsertOneAsync(playlist, cancellationToken: ct);
        return playlist;
    }

    public async Task UpdateAsync(Playlist playlist, CancellationToken ct = default)
        => await _collection.ReplaceOneAsync(p => p.Id == playlist.Id, playlist, cancellationToken: ct);

    public async Task DeleteAsync(string id, CancellationToken ct = default)
    {
        var update = Builders<Playlist>.Update.Set(p => p.IsDeleted, true);
        await _collection.UpdateOneAsync(p => p.Id == id, update, cancellationToken: ct);
    }

    public async Task DeleteByUserIdAsync(string userId, CancellationToken ct = default)
    {
        var update = Builders<Playlist>.Update.Set(p => p.IsDeleted, true);
        await _collection.UpdateManyAsync(p => p.UserId == userId, update, cancellationToken: ct);
    }
}
