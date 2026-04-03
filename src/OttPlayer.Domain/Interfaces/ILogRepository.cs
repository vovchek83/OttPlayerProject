using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;

namespace OttPlayer.Domain.Interfaces;

public interface ILogRepository
{
    Task<LogEntry?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IEnumerable<LogEntry>> GetAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<IEnumerable<LogEntry>> GetByUserIdAsync(string userId, int page, int pageSize, CancellationToken ct = default);
    Task<IEnumerable<LogEntry>> GetByActionAsync(LogAction action, int page, int pageSize, CancellationToken ct = default);
    Task<long> CountAsync(CancellationToken ct = default);
    Task<LogEntry> CreateAsync(LogEntry entry, CancellationToken ct = default);
    Task DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
}
