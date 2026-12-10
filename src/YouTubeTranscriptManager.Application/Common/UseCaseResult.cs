namespace YouTubeTranscriptManager.Application.Common;

/// <summary>
/// Outcome of a use case: either the requested value, or a business-level reason the
/// value could not be produced. Use cases never throw for expected outcomes such as
/// "no subtitles" — only this type communicates that to callers.
/// </summary>
public sealed class UseCaseResult<T>
{
    public bool IsSuccess { get; }

    public T? Value { get; }

    public TranscriptFailureReason? FailureReason { get; }

    public string? ErrorMessage { get; }

    private UseCaseResult(bool isSuccess, T? value, TranscriptFailureReason? failureReason, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        FailureReason = failureReason;
        ErrorMessage = errorMessage;
    }

    public static UseCaseResult<T> Success(T value) => new(true, value, null, null);

    public static UseCaseResult<T> Failure(TranscriptFailureReason reason, string errorMessage) =>
        new(false, default, reason, errorMessage);
}
