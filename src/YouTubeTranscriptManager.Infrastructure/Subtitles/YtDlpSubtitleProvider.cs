using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;
using YouTubeTranscriptManager.Infrastructure.Configuration;
using YouTubeTranscriptManager.Infrastructure.Processes;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <inheritdoc cref="ISubtitleProvider"/>
public sealed class YtDlpSubtitleProvider : ISubtitleProvider
{
    private readonly YtDlpVideoCatalog _catalog;
    private readonly YtDlpProcessRunner _processRunner;
    private readonly IOptions<YtDlpOptions> _options;

    public YtDlpSubtitleProvider(YtDlpVideoCatalog catalog, YtDlpProcessRunner processRunner, IOptions<YtDlpOptions> options)
    {
        _catalog = catalog;
        _processRunner = processRunner;
        _options = options;
    }

    public async Task<IReadOnlyList<SubtitleTrack>> GetAvailableTracksAsync(VideoId videoId, CancellationToken cancellationToken)
    {
        var json = await _catalog.GetAsync(videoId, cancellationToken);
        return YtDlpOutputMapper.MapTracks(json);
    }

    public async Task<RawSubtitleContent> GetTrackContentAsync(VideoId videoId, SubtitleTrack track, CancellationToken cancellationToken)
    {
        var requestDirectory = Path.Combine(_options.Value.TemporaryDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(requestDirectory);

        try
        {
            var outputTemplate = Path.Combine(requestDirectory, "%(id)s");
            var arguments = new List<string>
            {
                "--skip-download",
                track.Kind == SubtitleKind.Manual ? "--write-sub" : "--write-auto-sub",
                "--sub-langs", track.Language.Value,
                "--sub-format", "vtt",
                "--no-playlist",
                "-o", outputTemplate,
                YouTubeWatchUrl.For(videoId),
            };

            var result = await _processRunner.RunAsync(arguments, cancellationToken);
            if (result.ExitCode != 0)
            {
                throw YtDlpErrorMapper.MapFailure(result);
            }

            var subtitleFile = Directory.EnumerateFiles(requestDirectory, "*.vtt").FirstOrDefault();
            if (subtitleFile is null)
            {
                throw new ExternalProviderException(
                    $"yt-dlp finalizó correctamente pero no generó un archivo .vtt para el idioma '{track.Language.Value}'.");
            }

            var content = await File.ReadAllTextAsync(subtitleFile, cancellationToken);
            return new RawSubtitleContent(content, "vtt");
        }
        finally
        {
            TryDeleteDirectory(requestDirectory);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup: a file the OS still has a transient lock on
            // should not fail an otherwise-successful transcript request.
        }
    }
}
