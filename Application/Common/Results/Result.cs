namespace Application.Common.Results;

public class Result
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public List<string> Errors { get; init; } = new();

    public static Result Ok() => new() { Success = true, StatusCode = 200 };

    public static Result NotFound(string message) =>
        new() { Success = false, StatusCode = 404, Errors = [message] };

    public static Result Conflict(string message) =>
        new() { Success = false, StatusCode = 409, Errors = [message] };

    public static Result BadRequest(IEnumerable<string> errors) =>
        new() { Success = false, StatusCode = 400, Errors = errors.ToList() };
}

public sealed class Result<T> : Result
{
    public T? Data { get; init; }

    public static Result<T> Ok(T data) => new() { Success = true, StatusCode = 200, Data = data };

    public static new Result<T> NotFound(string message) =>
        new() { Success = false, StatusCode = 404, Errors = [message] };

    public static new Result<T> Conflict(string message) =>
        new() { Success = false, StatusCode = 409, Errors = [message] };

    public static Result<T> Created(T data) => new() { Success = true, StatusCode = 201, Data = data };
}

