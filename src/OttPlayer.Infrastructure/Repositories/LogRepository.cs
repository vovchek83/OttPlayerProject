using MongoDB.Bson;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;

namespace OttPlayer.Infrastructure.Repositories;

public class LogRepository : ILogRepository
{
    private readonly IMongoCollection<LogEntry> _collection;

    public LogRepository(MongoDbContext context)
    {
        _collection = context.Logs;
    }

    public async Task<LogEntry?> GetByIdAsync(string id, CancellationToken ct = default)
        => await _collection.Find(l => l.Id == id).FirstOrDefaultAsync(ct);

    public async Task<IEnumerable<LogEntry>> GetAllAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(FilterDefinition<LogEntry>.Empty)
            .SortByDescending(l => l.Timestamp)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<LogEntry>> GetByUserIdAsync(string userId, int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(l => l.UserId == userId)
            .SortByDescending(l => l.Timestamp)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<IEnumerable<LogEntry>> GetByActionAsync(LogAction action, int page, int pageSize, CancellationToken ct = default)
    {
        var skip = (page - 1) * pageSize;
        return await _collection
            .Find(l => l.Action == action)
            .SortByDescending(l => l.Timestamp)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(ct);
    }

    public async Task<long> CountAsync(CancellationToken ct = default)
        => await _collection.CountDocumentsAsync(FilterDefinition<LogEntry>.Empty, cancellationToken: ct);

    public async Task<LogEntry> CreateAsync(LogEntry entry, CancellationToken ct = default)
    {
        entry.Id = ObjectId.GenerateNewId().ToString();
        await _collection.InsertOneAsync(entry, cancellationToken: ct);
        return entry;
    }

    public async Task DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
        => await _collection.DeleteManyAsync(l => l.Timestamp < cutoff, cancellationToken: ct);
}
