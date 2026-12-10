using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Application.UseCases;
using YouTubeTranscriptManager.Domain.Common;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Tests.UseCases;

public class GetTranscriptUseCaseTests
{
    private const string ValidUrl = "https://www.youtube.com/watch?v=pWi0b9w7-VY";
    private static readonly VideoId ExpectedVideoId = VideoId.Create("pWi0b9w7-VY").Value;

    private readonly Mock<IVideoMetadataProvider> _metadataProvider = new();
    private readonly Mock<ISubtitleProvider> _subtitleProvider = new();
    private readonly Mock<ISubtitleParser> _subtitleParser = new();
    private readonly Mock<ITranscriptNormalizer> _normalizer = new();

    private GetTranscriptUseCase CreateUseCase() => new(
        _metadataProvider.Object,
        _subtitleProvider.Object,
        _subtitleParser.Object,
        _normalizer.Object,
        NullLogger<GetTranscriptUseCase>.Instance);

    private void SetUpNormalizedContent(string text)
    {
        _subtitleParser
            .Setup(p => p.Parse(It.IsAny<RawSubtitleContent>()))
            .Returns(new List<SubtitleCue> { new(TimeSpan.Zero, TimeSpan.FromSeconds(1), text) });

        _normalizer
            .Setup(n => n.Normalize(It.IsAny<IReadOnlyList<SubtitleCue>>()))
            .Returns(TranscriptContent.Create(text));
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsInvalidUrl_WithoutCallingAnyPort_WhenUrlIsMalformed()
    {
        var useCase = CreateUseCase();

        var result = await useCase.ExecuteAsync("not a url", "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.InvalidUrl, result.FailureReason);
        _metadataProvider.VerifyNoOtherCalls();
        _subtitleProvider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_PrefersManualTrack_AndReturnsTranscript()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título de prueba"));

        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack>
            {
                new(LanguageCode.Create("es").Value, SubtitleKind.Automatic),
                new(LanguageCode.Create("es").Value, SubtitleKind.Manual),
            });

        _subtitleProvider
            .Setup(p => p.GetTrackContentAsync(
                ExpectedVideoId,
                It.Is<SubtitleTrack>(t => t.Kind == SubtitleKind.Manual),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RawSubtitleContent("WEBVTT...", "vtt"));

        SetUpNormalizedContent("Hola mundo.");

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Título de prueba", result.Value!.Title);
        Assert.Equal(SubtitleKind.Manual, result.Value.SubtitleType);
        Assert.Equal("Hola mundo.", result.Value.Transcript.Text);
    }

    [Fact]
    public async Task ExecuteAsync_FallsBackToAutomaticTrack_WhenNoManualTrackInRequestedLanguage()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack> { new(LanguageCode.Create("es").Value, SubtitleKind.Automatic) });

        _subtitleProvider
            .Setup(p => p.GetTrackContentAsync(ExpectedVideoId, It.IsAny<SubtitleTrack>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RawSubtitleContent("WEBVTT...", "vtt"));

        SetUpNormalizedContent("Contenido automático.");

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SubtitleKind.Automatic, result.Value!.SubtitleType);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsSubtitlesNotFound_WhenProviderReportsNoTracksAtAll()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack>());

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.SubtitlesNotFound, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsLanguageNotAvailable_WhenTracksExistButNotInRequestedLanguage()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _subtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack> { new(LanguageCode.Create("en").Value, SubtitleKind.Manual) });

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.LanguageNotAvailable, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsVideoUnavailable_WhenMetadataProviderSignalsIt()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new VideoUnavailableException("gone"));

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.VideoUnavailable, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsProviderError_WithoutLeakingExceptionDetails_WhenProviderFails()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExternalProviderException("yt-dlp exited with code 1: secret/local/path"));

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.ProviderError, result.FailureReason);
        Assert.DoesNotContain("secret/local/path", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsTimeout_WhenProviderTimesOut()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExternalProviderTimeoutException("timed out"));

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.Timeout, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsUnexpectedError_OnUnknownException()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var useCase = CreateUseCase();
        var result = await useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(TranscriptFailureReason.UnexpectedError, result.FailureReason);
    }

    [Fact]
    public async Task ExecuteAsync_PropagatesCancellation_InsteadOfReturningAFailureResult()
    {
        _metadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var useCase = CreateUseCase();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(ValidUrl, "es", CancellationToken.None));
    }
}
