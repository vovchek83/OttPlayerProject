using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IMongoCollection<User> _collection;

    public UserRepository(MongoDbContext context)
    {
        _collection = context.Users;
    }

    public async Task<User?> GetByIdAsync(string id, CancellationToken ct = default)
        => await _collection.Find(u => u.Id == id).FirstOrDefaultAsync(ct);

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        => await _collection.Find(u => u.Email == email).FirstOrDefaultAsync(ct);

    public async Task<IEnumerable<User>> GetAllAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(FilterDefinition<User>.Empty)
            .SortByDescending(u => u.CreatedAt)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<long> CountAsync(CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(FilterDefinition<User>.Empty, cancellationToken: ct);

    public async Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        user.Id = ObjectId.GenerateNewId().ToString();
        await _collection.InsertOneAsync(user, cancellationToken: ct);
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
        => await _collection.ReplaceOneAsync(u => u.Id == user.Id, user, cancellationToken: ct);

    public async Task DeleteAsync(string id, CancellationToken ct = default)
        => await _collection.DeleteOneAsync(u => u.Id == id, cancellationToken: ct);

    public async Task<bool> ExistsAsync(string email, CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(u => u.Email == email, cancellationToken: ct) > 0;
}
