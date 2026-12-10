using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Infrastructure.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.Tests.Subtitles;

public class TranscriptNormalizerTests
{
    private readonly TranscriptNormalizer _normalizer = new();

    [Fact]
    public void Normalize_JoinsNonOverlappingCues_WithASpace()
    {
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "Hola a todos."),
            new(TimeSpan.FromSeconds(1.2), TimeSpan.FromSeconds(2), "Bienvenidos."),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal("Hola a todos. Bienvenidos.", result.Value.Text);
    }

    [Fact]
    public void Normalize_RemovesDuplication_FromGrowingAutomaticCaptions()
    {
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.FromSeconds(0), TimeSpan.FromSeconds(2), "hola"),
            new(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(3.5), "hola como estas"),
            new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(5), "hola como estas hoy"),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal("hola como estas hoy", result.Value.Text);
    }

    [Fact]
    public void Normalize_RemovesDuplication_FromRealYouTubeSlidingWindowOverlap()
    {
        // Reproduces an actual yt-dlp auto-caption pair: cue N+1 repeats the *tail* of
        // cue N as its own head (a sliding two-line window), which is not the same
        // shape as "cue N+1 fully contains cue N as a prefix".
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.Zero, TimeSpan.FromSeconds(3),
                "Quiero que me des como un panorama un poco macro y ya vamos aterrizando."),
            new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(6),
                "poco macro y ya vamos aterrizando. Mi background es de analista, yo trabajé"),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            "Quiero que me des como un panorama un poco macro y ya vamos aterrizando. Mi background es de analista, yo trabajé",
            result.Value.Text);
    }

    [Fact]
    public void Normalize_SkipsExactDuplicateCue()
    {
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "misma frase"),
            new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), "misma frase"),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal("misma frase", result.Value.Text);
    }

    [Fact]
    public void Normalize_PreservesLegitimatelyRepeatedWords_AcrossDistinctCues()
    {
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "muy muy lejos"),
            new(TimeSpan.FromSeconds(1.2), TimeSpan.FromSeconds(2), "de aqui"),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal("muy muy lejos de aqui", result.Value.Text);
    }

    [Fact]
    public void Normalize_InsertsParagraphBreak_OnLargeTimeGap()
    {
        var cues = new List<SubtitleCue>
        {
            new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "Primera parte."),
            new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(11), "Segunda parte, tras una pausa larga."),
        };

        var result = _normalizer.Normalize(cues);

        Assert.True(result.IsSuccess);
        Assert.Equal("Primera parte.\n\nSegunda parte, tras una pausa larga.", result.Value.Text);
    }

    [Fact]
    public void Normalize_FailsInsteadOfReturningEmptySuccess_WhenNoCuesHaveText()
    {
        var result = _normalizer.Normalize(new List<SubtitleCue>());

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Normalize_FailsInsteadOfReturningEmptySuccess_WhenAllCuesAreBlank()
    {
        var cues = new List<SubtitleCue> { new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "   ") };

        var result = _normalizer.Normalize(cues);

        Assert.False(result.IsSuccess);
    }
}
