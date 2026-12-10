namespace YouTubeTranscriptManager.Domain.Subtitles;

/// <summary>
/// Why <see cref="SubtitleTrackSelectionPolicy"/> could not pick a track. Kept separate
/// from Application's broader failure taxonomy because this one is purely about the
/// selection rule itself, not about the video or the provider.
/// </summary>
public enum SubtitleSelectionFailure
{
    NoTracksAvailable,
    LanguageNotAvailable,
}
