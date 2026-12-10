namespace YouTubeTranscriptManager.Domain.Subtitles;

/// <summary>
/// Outcome of <see cref="SubtitleTrackSelectionPolicy.Select"/>. A dedicated type rather
/// than Domain.Common.Result&lt;T&gt; because the failure here is a specific enum, not a
/// free-text message, so callers can branch on it without string matching.
/// </summary>
public sealed class SubtitleSelectionResult
{
    public bool IsSuccess { get; }

    public SubtitleTrack? SelectedTrack { get; }

    public SubtitleSelectionFailure? FailureReason { get; }

    private SubtitleSelectionResult(bool isSuccess, SubtitleTrack? selectedTrack, SubtitleSelectionFailure? failureReason)
    {
        IsSuccess = isSuccess;
        SelectedTrack = selectedTrack;
        FailureReason = failureReason;
    }

    public static SubtitleSelectionResult Success(SubtitleTrack track) => new(true, track, null);

    public static SubtitleSelectionResult Failure(SubtitleSelectionFailure reason) => new(false, null, reason);
}
