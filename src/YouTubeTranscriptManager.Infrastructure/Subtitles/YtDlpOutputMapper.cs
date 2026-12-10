using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <summary>
/// Turns a parsed <see cref="YtDlpVideoJson"/> into the Application-facing shapes.
/// Deliberately a pure function with no process/IO dependency, so the mapping logic
/// (which keys count as real languages, manual vs. automatic) is tested directly
/// against JSON fixtures instead of through a real yt-dlp invocation.
/// </summary>
public static class YtDlpOutputMapper
{
    public static VideoMetadata MapMetadata(VideoId videoId, YtDlpVideoJson json) =>
        new(videoId, json.Title);

    public static IReadOnlyList<SubtitleTrack> MapTracks(YtDlpVideoJson json)
    {
        var tracks = new List<SubtitleTrack>();
        AddTracks(tracks, json.Subtitles, SubtitleKind.Manual);
        AddTracks(tracks, json.AutomaticCaptions, SubtitleKind.Automatic);
        return tracks;
    }

    private static void AddTracks(
        List<SubtitleTrack> tracks,
        Dictionary<string, List<YtDlpSubtitleFormatJson>>? source,
        SubtitleKind kind)
    {
        if (source is null)
        {
            return;
        }

        foreach (var languageKey in source.Keys)
        {
            // yt-dlp also reports non-language entries (e.g. "live_chat") and
            // synthetic variants (e.g. "en-orig"). LanguageCode's strict format
            // check naturally filters those out without special-casing them here.
            var languageResult = LanguageCode.Create(languageKey);
            if (languageResult.IsSuccess)
            {
                tracks.Add(new SubtitleTrack(languageResult.Value, kind));
            }
        }
    }
}
