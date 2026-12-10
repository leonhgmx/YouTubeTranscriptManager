using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Subtitles;

/// <summary>
/// Describes one subtitle track a provider reports as available for a video,
/// without carrying its (potentially large) content. Used to decide which track
/// to actually download.
/// </summary>
public sealed record SubtitleTrack(LanguageCode Language, SubtitleKind Kind);
