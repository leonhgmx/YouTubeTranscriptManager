namespace YouTubeTranscriptManager.Domain.Common;

/// <summary>
/// Outcome of a Domain-level parsing/validation operation. Used instead of exceptions
/// for expected failures (malformed input), since those are not programmer errors.
/// </summary>
public readonly struct Result<T>
{
    private readonly T? _value;

    public bool IsSuccess { get; }

    public string? Error { get; }

    public T Value =>
        IsSuccess
            ? _value!
            : throw new InvalidOperationException($"Cannot access Value of a failed Result. Error: {Error}");

    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        _value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failure(string error) => new(false, default, error);

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<string, TOut> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(Error!);
}
