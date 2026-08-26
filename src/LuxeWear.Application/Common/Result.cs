namespace LuxeWear.Application.Common;

public class Result
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static Result Ok(string? message = null) =>
        new() { Success = true, Message = message };

    public static Result Failure(string message, params string[] errors) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors.Length > 0 ? errors : new[] { message }
        };

    public static Result Failure(IEnumerable<string> errors) =>
        new()
        {
            Success = false,
            Message = "One or more errors occurred.",
            Errors = errors.ToList()
        };
}

public class Result<T> : Result
{
    public T? Data { get; init; }

    public static Result<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public new static Result<T> Failure(string message, params string[] errors) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors.Length > 0 ? errors : new[] { message }
        };

    public new static Result<T> Failure(IEnumerable<string> errors) =>
        new()
        {
            Success = false,
            Message = "One or more errors occurred.",
            Errors = errors.ToList()
        };
}
