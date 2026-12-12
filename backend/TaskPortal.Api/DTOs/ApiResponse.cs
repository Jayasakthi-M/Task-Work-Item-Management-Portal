namespace TaskPortal.Api.DTOs;

/// <summary>
/// Standardized API envelope for responses and error payloads.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public IDictionary<string, string[]>? Errors { get; set; }
    public string? TraceId { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Success") => new()
    {
        Success = true,
        Message = message,
        Data = data
    };

    public static ApiResponse<T> Fail(
        string message,
        IDictionary<string, string[]>? errors = null,
        string? traceId = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors,
        TraceId = traceId
    };
}
