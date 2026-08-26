namespace LuxeWear.Application.Common;

public class ApiResponse
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<string>? Errors { get; init; }

    public static ApiResponse Ok(string? message = null) =>
        new() { Success = true, Message = message };

    public static ApiResponse Fail(string message, IEnumerable<string>? errors = null) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors?.ToList() ?? new List<string> { message }
        };

    public static ApiResponse FromResult(Result result) =>
        new()
        {
            Success = result.Success,
            Message = result.Message,
            Errors = result.Errors.Count > 0 ? result.Errors : null
        };
}

public class ApiResponse<T> : ApiResponse
{
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public new static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors?.ToList() ?? new List<string> { message }
        };

    public static ApiResponse<T> FromResult(Result<T> result) =>
        new()
        {
            Success = result.Success,
            Message = result.Message,
            Data = result.Data,
            Errors = result.Errors.Count > 0 ? result.Errors : null
        };
}
