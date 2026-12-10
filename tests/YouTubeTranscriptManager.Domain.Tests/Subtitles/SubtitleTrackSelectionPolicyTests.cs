using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Tests.Subtitles;

public class SubtitleTrackSelectionPolicyTests
{
    private static LanguageCode Lang(string code) => LanguageCode.Create(code).Value;

    [Fact]
    public void Select_PrefersManualTrack_OverAutomaticInSameLanguage()
    {
        var tracks = new[]
        {
            new SubtitleTrack(Lang("es"), SubtitleKind.Automatic),
            new SubtitleTrack(Lang("es"), SubtitleKind.Manual),
        };

        var result = SubtitleTrackSelectionPolicy.Select(tracks, Lang("es"));

        Assert.True(result.IsSuccess);
        Assert.Equal(SubtitleKind.Manual, result.SelectedTrack!.Kind);
    }

    [Fact]
    public void Select_FallsBackToAutomatic_WhenNoManualTrackInRequestedLanguage()
    {
        var tracks = new[]
        {
            new SubtitleTrack(Lang("en"), SubtitleKind.Manual),
            new SubtitleTrack(Lang("es"), SubtitleKind.Automatic),
        };

        var result = SubtitleTrackSelectionPolicy.Select(tracks, Lang("es"));

        Assert.True(result.IsSuccess);
        Assert.Equal(SubtitleKind.Automatic, result.SelectedTrack!.Kind);
        Assert.Equal(Lang("es"), result.SelectedTrack.Language);
    }

    [Fact]
    public void Select_FailsWithNoTracksAvailable_WhenThereAreNoTracksAtAll()
    {
        var result = SubtitleTrackSelectionPolicy.Select(Array.Empty<SubtitleTrack>(), Lang("es"));

        Assert.False(result.IsSuccess);
        Assert.Equal(SubtitleSelectionFailure.NoTracksAvailable, result.FailureReason);
    }

    [Fact]
    public void Select_FailsWithLanguageNotAvailable_WhenTracksExistButNotInRequestedLanguage()
    {
        var tracks = new[]
        {
            new SubtitleTrack(Lang("en"), SubtitleKind.Manual),
            new SubtitleTrack(Lang("fr"), SubtitleKind.Automatic),
        };

        var result = SubtitleTrackSelectionPolicy.Select(tracks, Lang("es"));

        Assert.False(result.IsSuccess);
        Assert.Equal(SubtitleSelectionFailure.LanguageNotAvailable, result.FailureReason);
    }
}
