using System.Text.Json;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.ValueObjects;
using YouTubeTranscriptManager.Infrastructure.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Subtitles;

public class YtDlpOutputMapperTests
{
    private static readonly VideoId SampleVideoId = VideoId.Create("pWi0b9w7-VY").Value;

    private const string RealisticDumpJson = """
        {
          "id": "pWi0b9w7-VY",
          "title": "Un video de prueba",
          "subtitles": {
            "es": [{ "ext": "vtt" }]
          },
          "automatic_captions": {
            "en": [{ "ext": "vtt" }],
            "live_chat": [{ "ext": "json" }],
            "en-orig": [{ "ext": "vtt" }]
          }
        }
        """;

    [Fact]
    public void MapMetadata_ReadsTitle_FromRealisticDumpJson()
    {
        var json = JsonSerializer.Deserialize<YtDlpVideoJson>(RealisticDumpJson)!;

        var metadata = YtDlpOutputMapper.MapMetadata(SampleVideoId, json);

        Assert.Equal(SampleVideoId, metadata.VideoId);
        Assert.Equal("Un video de prueba", metadata.Title);
    }

    [Fact]
    public void MapTracks_DistinguishesManualFromAutomatic_AndFiltersNonLanguageKeys()
    {
        var json = JsonSerializer.Deserialize<YtDlpVideoJson>(RealisticDumpJson)!;

        var tracks = YtDlpOutputMapper.MapTracks(json);

        Assert.Equal(2, tracks.Count);
        Assert.Contains(tracks, t => t.Language.Value == "es" && t.Kind == SubtitleKind.Manual);
        Assert.Contains(tracks, t => t.Language.Value == "en" && t.Kind == SubtitleKind.Automatic);
        Assert.DoesNotContain(tracks, t => t.Language.Value.Contains("live_chat"));
        Assert.DoesNotContain(tracks, t => t.Language.Value.Contains("orig"));
    }

    [Fact]
    public void MapTracks_ReturnsEmpty_WhenNeitherSubtitlesNorCaptionsArePresent()
    {
        var json = new YtDlpVideoJson { Title = "Sin subtítulos" };

        var tracks = YtDlpOutputMapper.MapTracks(json);

        Assert.Empty(tracks);
    }
}
