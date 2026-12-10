using System.Net;
using System.Net.Http.Json;
using Moq;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Contracts;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Api.Tests;

/// <summary>
/// End-to-end (HTTP in, HTTP out) tests of the real Api host, with only the two
/// yt-dlp-backed ports mocked (see <see cref="TranscriptsApiFactory"/>). The VTT
/// parser and transcript normalizer running underneath are the real implementations
/// — this is what proves the controller, the DI wiring, and the
/// <c>TranscriptFailureReason</c> → HTTP mapping all actually fit together, not just
/// that each piece works in isolation.
/// </summary>
public class TranscriptsControllerTests : IClassFixture<TranscriptsApiFactory>
{
    private const string ValidUrl = "https://www.youtube.com/watch?v=pWi0b9w7-VY";
    private static readonly VideoId ExpectedVideoId = VideoId.Create("pWi0b9w7-VY").Value;

    private readonly TranscriptsApiFactory _factory;
    private readonly HttpClient _client;

    public TranscriptsControllerTests(TranscriptsApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        // xUnit shares one TranscriptsApiFactory (and therefore one pair of mocks)
        // across every test in this class via IClassFixture; reset them here so each
        // test starts from a clean slate instead of inheriting a previous test's setups.
        _factory.MetadataProvider.Reset();
        _factory.SubtitleProvider.Reset();
    }

    [Fact]
    public async Task PostTranscript_ReturnsValidationProblem_WhenBodyFieldsAreMissing()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/transcripts", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTranscript_ReturnsInvalidUrlProblem_WithoutCallingAnyPort_WhenUrlIsMalformed()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/transcripts", new TranscriptRequest("not a url", "es"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsBody>();
        Assert.Equal("InvalidUrl", body!.FailureReason);
        _factory.MetadataProvider.VerifyNoOtherCalls();
        _factory.SubtitleProvider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PostTranscript_ReturnsTranscript_OnTheHappyPath_UsingTheRealVttParserAndNormalizer()
    {
        _factory.MetadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Un video de prueba"));

        _factory.SubtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack> { new(LanguageCode.Create("es").Value, SubtitleKind.Manual) });

        const string vtt = "WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nHola a todos.\n";
        _factory.SubtitleProvider
            .Setup(p => p.GetTrackContentAsync(ExpectedVideoId, It.IsAny<SubtitleTrack>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RawSubtitleContent(vtt, "vtt"));

        var response = await _client.PostAsJsonAsync(
            "/api/v1/transcripts", new TranscriptRequest(ValidUrl, "es"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TranscriptResponse>();
        Assert.Equal("pWi0b9w7-VY", body!.VideoId);
        Assert.Equal("Manual", body.SubtitleType);
        Assert.Equal("Hola a todos.", body.Transcript);
        Assert.Equal(3, body.WordCount);
    }

    [Fact]
    public async Task PostTranscript_ReturnsVideoUnavailableProblem_With404_WhenMetadataProviderSignalsIt()
    {
        _factory.MetadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new VideoUnavailableException("gone"));

        var response = await _client.PostAsJsonAsync(
            "/api/v1/transcripts", new TranscriptRequest(ValidUrl, "es"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsBody>();
        Assert.Equal("VideoUnavailable", body!.FailureReason);
    }

    [Fact]
    public async Task PostTranscript_ReturnsProviderErrorProblem_With502_WithoutLeakingExceptionDetails()
    {
        _factory.MetadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExternalProviderException("yt-dlp exited 1: C:\\Temp\\SUBS\\secret-internal-path"));

        var response = await _client.PostAsJsonAsync(
            "/api/v1/transcripts", new TranscriptRequest(ValidUrl, "es"));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret-internal-path", raw);
    }

    [Fact]
    public async Task GetAvailableSubtitles_ReturnsTracks_OnSuccess()
    {
        _factory.MetadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _factory.SubtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack>
            {
                new(LanguageCode.Create("es").Value, SubtitleKind.Manual),
                new(LanguageCode.Create("en").Value, SubtitleKind.Automatic),
            });

        var response = await _client.GetAsync($"/api/v1/transcripts/available-subtitles?videoUrl={Uri.EscapeDataString(ValidUrl)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AvailableSubtitlesResponse>();
        Assert.Equal(2, body!.AvailableTracks.Count);
    }

    [Fact]
    public async Task GetAvailableSubtitles_ReturnsSubtitlesNotFoundProblem_With404_WhenThereAreNoTracks()
    {
        _factory.MetadataProvider
            .Setup(p => p.GetMetadataAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata(ExpectedVideoId, "Título"));

        _factory.SubtitleProvider
            .Setup(p => p.GetAvailableTracksAsync(ExpectedVideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SubtitleTrack>());

        var response = await _client.GetAsync($"/api/v1/transcripts/available-subtitles?videoUrl={Uri.EscapeDataString(ValidUrl)}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ProblemDetailsBody>();
        Assert.Equal("SubtitlesNotFound", body!.FailureReason);
    }

    private sealed record ProblemDetailsBody(string? Type, string? Title, int? Status, string? Detail, string? FailureReason);
}
