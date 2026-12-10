namespace YouTubeTranscriptManager.Contracts;

/// <summary>Successful response body for <c>POST /api/v1/transcripts</c>.</summary>
public sealed record TranscriptResponse(
    string VideoId,
    string? Title,
    string Language,
    string SubtitleType,
    int WordCount,
    string Transcript);
