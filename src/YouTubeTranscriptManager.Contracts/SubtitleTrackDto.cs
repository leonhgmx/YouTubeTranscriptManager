namespace YouTubeTranscriptManager.Contracts;

/// <summary>One entry in <see cref="AvailableSubtitlesResponse.AvailableTracks"/>.</summary>
public sealed record SubtitleTrackDto(string Language, string Type);
