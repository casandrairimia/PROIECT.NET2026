namespace CampusCanteen.Api.Common.Results;

public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
    }

    private Result(Error error)
    {
        IsSuccess = false;
        _error = error;
    }

    public bool IsSuccess { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("A failed result has no value.");

    public Error Error => !IsSuccess
        ? _error!
        : throw new InvalidOperationException("A successful result has no error.");

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Validation(string code, string message) =>
        new(new Error(ErrorType.Validation, code, message));

    public static Result<T> Validation(
        string code, string message, IReadOnlyDictionary<string, string[]> fieldErrors) =>
        new(new Error(ErrorType.Validation, code, message, fieldErrors));

    public static Result<T> NotFound(string code, string message) =>
        new(new Error(ErrorType.NotFound, code, message));

    public static Result<T> Conflict(string code, string message) =>
        new(new Error(ErrorType.Conflict, code, message));
}
