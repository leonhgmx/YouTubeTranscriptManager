namespace YouTubeTranscriptManager.Application.Models;

/// <summary>
/// One timed subtitle segment as produced by <c>ISubtitleParser</c> and consumed by
/// <c>ITranscriptNormalizer</c>. The timestamps are kept (rather than discarded at
/// parse time) because the normalizer needs them to detect and drop the duplicated
/// text that consecutive overlapping cues commonly carry.
/// </summary>
public sealed record SubtitleCue(TimeSpan Start, TimeSpan End, string Text);
