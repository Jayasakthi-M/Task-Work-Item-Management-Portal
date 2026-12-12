using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.DTOs;
using TaskPortal.Api.Exceptions;

namespace TaskPortal.Api.Middleware;

/// <summary>
/// Global exception handling middleware translating domain and database exceptions
/// into consistent JSON error payloads.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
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
        var traceId = context.TraceIdentifier;
        HttpStatusCode statusCode;
        string message;
        IDictionary<string, string[]>? errors = null;

        switch (exception)
        {
            case NotFoundException notFoundEx:
                statusCode = HttpStatusCode.NotFound;
                message = notFoundEx.Message;
                _logger.LogWarning("Resource not found ({TraceId}): {Message}", traceId, message);
                break;

            case ConflictException conflictEx:
                statusCode = HttpStatusCode.Conflict;
                message = conflictEx.Message;
                _logger.LogWarning("Conflict ({TraceId}): {Message}", traceId, message);
                break;

            case DomainValidationException validationEx:
                statusCode = HttpStatusCode.BadRequest;
                message = validationEx.Message;
                errors = validationEx.Errors;
                _logger.LogWarning("Validation failed ({TraceId}): {Message}", traceId, message);
                break;

            case DbUpdateException dbEx:
                statusCode = HttpStatusCode.Conflict;
                message = "A database constraint prevented the operation. Verify referenced records and unique names.";
                _logger.LogError(dbEx, "Database update error ({TraceId})", traceId);
                break;

            case SqlException sqlEx:
                statusCode = HttpStatusCode.ServiceUnavailable;
                message = _environment.IsDevelopment()
                    ? $"SQL Server error: {sqlEx.Message}"
                    : "Unable to communicate with SQL Server. Please verify database connectivity.";
                _logger.LogError(sqlEx, "SQL Server exception ({TraceId})", traceId);
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError;
                message = _environment.IsDevelopment()
                    ? $"Unexpected error: {exception.Message}"
                    : "An unexpected server error occurred. Please try again later.";
                _logger.LogError(exception, "Unhandled exception ({TraceId})", traceId);
                break;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = ApiResponse<object>.Fail(message, errors, traceId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
