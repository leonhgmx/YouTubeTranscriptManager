using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Models;

/// <summary>Metadata about a video, independent of its subtitles.</summary>
public sealed record VideoMetadata(VideoId VideoId, string? Title);
