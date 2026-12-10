using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Application.UseCases;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Tests.UseCases;

public class GetAvailableSubtitlesUseCaseTests
{
    private const string ValidUrl = "https://www.youtube.com/watch?v=pWi0b9w7-VY";
    private static readonly VideoId ExpectedVideoId = VideoId.Create("pWi0b9w7-VY").Value;

    private readonly Mock<IVideoMetadataProvider> _metadataProvider = new();
    private readonly Mock<ISubtitleProvider> _subtitleProvider = new();

    private GetAvailableSubtitlesUseCase CreateUseCase() => new(
        _metadataProvider.Object,
        _subtitleProvider.Object,
        NullLogger<GetAvailableSubtitlesUseCase>.Instance);

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidUrl_WithoutCallingAnyPort_WhenUrlIsMalformed()
    {
        var useCase = CreateUseCase();

        var result = await useCase.ExecuteAsync("not a url", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.InvalidUrl, result.FailureReason);
        _metadataProvider.VerifyNoOtherCalls();
        _subtitleProvider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsAllAvailableTracks_WhenThereAreAny()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        var tracks = new List<SubtitleTrack>
        {
            new(LanguageCode.Create("es").Value, SubtitleKind.Manual),
            new(LanguageCode.Create("en").Value, SubtitleKind.Automatic),
        };
        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tracks);

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.AvailableTracks.Count);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsSubtitlesNotFound_WhenThereAreNoTracks()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack>());

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.SubtitlesNotFound, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsVideoUnavailable_WhenMetadataProviderSignalsIt()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new VideoUnavailableException("gone"));

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.VideoUnavailable, result.FailureReason);
    }
}
