using OttPlayer.Application.DTOs.Admin;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Domain.Enums;

namespace OttPlayer.Application.Interfaces;

public interface ILogService
{
    Task LogAsync(string? userId, string? userEmail, LogAction action, string? details = null,
        string? ipAddress = null, string? userAgent = null, bool isSuccess = true,
        string? errorMessage = null, CancellationToken ct = default);

    Task<PagedResult<LogEntryDto>> GetLogsAsync(int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<LogEntryDto>> GetLogsByUserAsync(string userId, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<LogEntryDto>> GetLogsByActionAsync(LogAction action, int page, int pageSize, CancellationToken ct = default);
}
