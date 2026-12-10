using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using YouTubeTranscriptManager.Application.Abstractions;

namespace YouTubeTranscriptManager.Api.Tests;

/// <summary>
/// Boots the real Api host (real DI graph, real middleware pipeline, real
/// controllers) but swaps the two yt-dlp-backed ports for mocks, so these tests
/// exercise HTTP routing, model validation, and the
/// <c>TranscriptFailureReason</c> → HTTP status mapping without ever spawning a
/// process or touching the network. <see cref="YtDlpOptions.ExecutablePath"/> is
/// still pointed at a real (dummy) file purely so the startup validation in
/// <c>Program.cs</c> (ADR-008) does not fail the host before it can even start.
/// </summary>
public sealed class TranscriptsApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dummyExecutablePath = Path.GetTempFileName();

    public Mock<IVideoMetadataProvider> MetadataProvider { get; } = new();

    public Mock<ISubtitleProvider> SubtitleProvider { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("YtDlp:ExecutablePath", _dummyExecutablePath);
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IVideoMetadataProvider>();
            services.AddScoped(_ => MetadataProvider.Object);

            services.RemoveAll<ISubtitleProvider>();
            services.AddScoped(_ => SubtitleProvider.Object);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            File.Delete(_dummyExecutablePath);
        }
    }
}
