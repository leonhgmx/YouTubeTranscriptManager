namespace YouTubeTranscriptManager.Application.Common;

/// <summary>
/// Business vocabulary for every way a transcript request can fail to produce a
/// transcript. The API layer maps each value to one HTTP status, so this is the
/// single source of truth for that mapping instead of parsing exception messages.
/// </summary>
public enum TranscriptFailureReason
{
    InvalidUrl,
    VideoUnavailable,
    SubtitlesNotFound,
    LanguageNotAvailable,
    ProviderError,
    Timeout,
    UnexpectedError,
}
