namespace FurkanVet.DTOs;

public class ServiceResult
{
    public bool Succeeded { get; init; }
    public int StatusCode { get; init; } = 200;
    public string? ErrorMessage { get; init; }

    public static ServiceResult Ok() => new() { Succeeded = true, StatusCode = 200 };
    public static ServiceResult Fail(int statusCode, string message) => new()
    {
        Succeeded = false,
        StatusCode = statusCode,
        ErrorMessage = message
    };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, int statusCode = 200) => new()
    {
        Succeeded = true,
        StatusCode = statusCode,
        Data = data
    };

    public new static ServiceResult<T> Fail(int statusCode, string message) => new()
    {
        Succeeded = false,
        StatusCode = statusCode,
        ErrorMessage = message
    };
}
