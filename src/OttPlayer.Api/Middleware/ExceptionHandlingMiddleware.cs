using System.Net;
using System.Text.Json;
using OttPlayer.Application.DTOs.Common;
using OttPlayer.Application.Exceptions;

namespace OttPlayer.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, errors) = exception switch
        {
            ValidationException vex => (HttpStatusCode.UnprocessableEntity, vex.Errors),
            NotFoundException nex => (HttpStatusCode.NotFound, new[] { nex.Message }),
            UnauthorizedException uex => (HttpStatusCode.Unauthorized, new[] { uex.Message }),
            ForbiddenException fex => (HttpStatusCode.Forbidden, new[] { fex.Message }),
            ConflictException cex => (HttpStatusCode.Conflict, new[] { cex.Message }),
            AppException aex => ((HttpStatusCode)aex.StatusCode, new[] { aex.Message }),
            OperationCanceledException => (HttpStatusCode.BadRequest, new[] { "Request was cancelled." }),
            _ => (HttpStatusCode.InternalServerError, new[] { "An unexpected error occurred." })
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        else
            _logger.LogWarning(exception, "Handled exception [{Status}]: {Message}", statusCode, exception.Message);

        var response = new ApiResponse<object>
        {
            Success = false,
            Errors = errors
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
