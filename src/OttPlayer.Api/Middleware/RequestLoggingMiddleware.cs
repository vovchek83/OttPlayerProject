using System.Diagnostics;
using System.Security.Claims;

namespace OttPlayer.Api.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8];

        var userId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
        var method = context.Request.Method;
        var path = context.Request.Path;

        _logger.LogInformation(
            "[{RequestId}] {Method} {Path} | User: {UserId} | IP: {Ip}",
            requestId, method, path, userId,
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();
            _logger.LogInformation(
                "[{RequestId}] {Method} {Path} => {StatusCode} in {Elapsed}ms",
                requestId, method, path, context.Response.StatusCode, sw.ElapsedMilliseconds);
        }
    }
}
