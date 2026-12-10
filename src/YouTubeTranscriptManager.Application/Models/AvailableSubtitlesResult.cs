using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Models;

/// <summary>
/// The successful result of <c>GetAvailableSubtitlesUseCase</c>: everything the
/// frontend's language selector needs, without downloading any subtitle content.
/// </summary>
public sealed record AvailableSubtitlesResult(
    VideoId VideoId,
    string? Title,
    IReadOnlyList<SubtitleTrack> AvailableTracks);
