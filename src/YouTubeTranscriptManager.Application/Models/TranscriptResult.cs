using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Models;

/// <summary>The successful result of <c>GetTranscriptUseCase</c>.</summary>
public sealed record TranscriptResult(
    VideoId VideoId,
    string? Title,
    LanguageCode Language,
    SubtitleKind SubtitleType,
    TranscriptContent Transcript);
