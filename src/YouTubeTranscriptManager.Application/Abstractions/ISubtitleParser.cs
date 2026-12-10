using YouTubeTranscriptManager.Application.Models;

namespace YouTubeTranscriptManager.Application.Abstractions;

/// <summary>
/// Turns a provider's raw subtitle file (e.g. VTT) into structured cues. Purely a
/// text transformation on already-fetched content, so it is synchronous — there is
/// no I/O left to await by this point in the pipeline.
/// </summary>
public interface ISubtitleParser
{
    IReadOnlyList<SubtitleCue> Parse(RawSubtitleContent content);
}
