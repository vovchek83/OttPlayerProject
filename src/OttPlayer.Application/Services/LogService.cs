using OttPlayer.Application.DTOs.Admin;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Entities;
using OttPlayer.Domain.Enums;
using OttPlayer.Domain.Interfaces;

namespace OttPlayer.Application.Services;

public class LogService : ILogService
{
    private readonly ILogRepository _logRepo;

    public LogService(ILogRepository logRepo)
    {
        _logRepo = logRepo;
    }

    public async Task LogAsync(
        string? userId, string? userEmail, LogAction action,
        string? details = null, string? ipAddress = null, string? userAgent = null,
        bool isSuccess = true, string? errorMessage = null, CancellationToken ct = default)
    {
        var entry = new LogEntry
        {
            UserId = userId,
            UserEmail = userEmail,
            Action = action,
            Details = details,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            IsSuccess = isSuccess,
            ErrorMessage = errorMessage,
            Timestamp = DateTime.UtcNow
        };

        await _logRepo.CreateAsync(entry, ct);
    }

    public async Task<PagedResult<LogEntryDto>> GetLogsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var logs = await _logRepo.GetAllAsync(page, pageSize, ct);
        var total = await _logRepo.CountAsync(ct);
        return PagedResult<LogEntryDto>.Create(logs.Select(MapToDto), page, pageSize, total);
    }

    public async Task<PagedResult<LogEntryDto>> GetLogsByUserAsync(string userId, int page, int pageSize, CancellationToken ct = default)
    {
        var logs = await _logRepo.GetByUserIdAsync(userId, page, pageSize, ct);
        var total = await _logRepo.CountAsync(ct);
        return PagedResult<LogEntryDto>.Create(logs.Select(MapToDto), page, pageSize, total);
    }

    public async Task<PagedResult<LogEntryDto>> GetLogsByActionAsync(LogAction action, int page, int pageSize, CancellationToken ct = default)
    {
        var logs = await _logRepo.GetByActionAsync(action, page, pageSize, ct);
        var total = await _logRepo.CountAsync(ct);
        return PagedResult<LogEntryDto>.Create(logs.Select(MapToDto), page, pageSize, total);
    }

    private static LogEntryDto MapToDto(LogEntry e) => new()
    {
        Id = e.Id,
        UserId = e.UserId,
        UserEmail = e.UserEmail,
        Action = e.Action.ToString(),
        Details = e.Details,
        IpAddress = e.IpAddress,
        UserAgent = e.UserAgent,
        IsSuccess = e.IsSuccess,
        ErrorMessage = e.ErrorMessage,
        Timestamp = e.Timestamp
    };
}
