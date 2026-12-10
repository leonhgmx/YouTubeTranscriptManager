namespace YouTubeTranscriptManager.Application.Models;

/// <summary>
/// The unparsed subtitle file content exactly as a provider returned it, tagged with
/// its format so <c>ISubtitleParser</c> knows how to read it.
/// </summary>
public sealed record RawSubtitleContent(string Content, string Format);
