namespace YouTubeTranscriptManager.Contracts;

/// <summary>Successful response body for <c>GET /api/v1/transcripts/available-subtitles</c>.</summary>
public sealed record AvailableSubtitlesResponse(
    string VideoId,
    string? Title,
    IReadOnlyList<SubtitleTrackDto> AvailableTracks);
