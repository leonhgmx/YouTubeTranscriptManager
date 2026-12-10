using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Common;
using YouTubeTranscriptManager.Domain.Subtitles;

namespace YouTubeTranscriptManager.Application.Abstractions;

/// <summary>
/// Turns structured cues into the final readable transcript: drops duplication from
/// consecutive overlapping cues, joins text into paragraphs, and enforces (via
/// <c>TranscriptContent.Create</c>) that the result is never empty.
/// </summary>
public interface ITranscriptNormalizer
{
    Result<TranscriptContent> Normalize(IReadOnlyList<SubtitleCue> cues);
}
