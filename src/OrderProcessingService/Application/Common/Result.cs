namespace OrderProcessingService.Application.Common;

public sealed class Result<T>
{
    public T? Value { get; }
    public string? Error { get; }
    public bool IsSuccess { get; }
    public ResultErrorType ErrorType { get; }

    private Result(T value)
    {
        Value = value;
        IsSuccess = true;
    }

    private Result(string error, ResultErrorType errorType)
    {
        Error = error;
        ErrorType = errorType;
        IsSuccess = false;
    }

    public static Result<T> Ok(T value) => new(value);
    public static Result<T> Fail(string error) => new(error, ResultErrorType.BadRequest);
    public static Result<T> NotFound(string error) => new(error, ResultErrorType.NotFound);
    public static Result<T> Conflict(string error) => new(error, ResultErrorType.Conflict);
    public static Result<T> Internal(string error) => new(error, ResultErrorType.Internal);
}

public enum ResultErrorType
{
    BadRequest,
    NotFound,
    Conflict,
    Internal
}