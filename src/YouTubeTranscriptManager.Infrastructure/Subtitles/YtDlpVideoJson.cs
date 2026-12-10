using System.Text.Json.Serialization;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <summary>
/// The subset of yt-dlp's <c>--dump-json</c> output this application reads. yt-dlp
/// emits dozens of other fields (formats, thumbnails, chapters...) which are simply
/// ignored by <see cref="System.Text.Json"/> since this type has no property for them.
/// </summary>
public sealed class YtDlpVideoJson
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("subtitles")]
    public Dictionary<string, List<YtDlpSubtitleFormatJson>>? Subtitles { get; set; }

    [JsonPropertyName("automatic_captions")]
    public Dictionary<string, List<YtDlpSubtitleFormatJson>>? AutomaticCaptions { get; set; }
}

/// <summary>One subtitle format entry under a language key; only the language key itself is used today.</summary>
public sealed class YtDlpSubtitleFormatJson
{
    [JsonPropertyName("ext")]
    public string? Ext { get; set; }
}
