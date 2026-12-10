using System.Text.Json;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Domain.ValueObjects;
using YouTubeTranscriptManager.Infrastructure.Processes;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <summary>
/// A single <c>yt-dlp --dump-json</c> call already contains both the video's title
/// and its full subtitle/caption listing. <see cref="GetTranscriptUseCase"/> asks for
/// those through two separate ports (<c>IVideoMetadataProvider</c> and
/// <c>ISubtitleProvider</c>), so this catalog memoizes the one JSON fetch per video
/// and hands it to both — halving how many yt-dlp processes a single transcript
/// request spawns. Registered scoped: the cache's lifetime is one request.
/// </summary>
public sealed class YtDlpVideoCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly YtDlpProcessRunner _processRunner;
    private (VideoId VideoId, Task<YtDlpVideoJson> Json)? _cached;

    public YtDlpVideoCatalog(YtDlpProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    public Task<YtDlpVideoJson> GetAsync(VideoId videoId, CancellationToken cancellationToken)
    {
        if (_cached is { } cached && cached.VideoId.Equals(videoId))
        {
            return cached.Json;
        }

        var fetchTask = FetchAsync(videoId, cancellationToken);
        _cached = (videoId, fetchTask);
        return fetchTask;
    }

    private async Task<YtDlpVideoJson> FetchAsync(VideoId videoId, CancellationToken cancellationToken)
    {
        var arguments = new List<string>
        {
            "--dump-json",
            "--skip-download",
            "--no-warnings",
            YouTubeWatchUrl.For(videoId),
        };

        var result = await _processRunner.RunAsync(arguments, cancellationToken);
        if (result.ExitCode != 0)
        {
            throw YtDlpErrorMapper.MapFailure(result);
        }

        try
        {
            return JsonSerializer.Deserialize<YtDlpVideoJson>(result.StandardOutput, JsonOptions)
                ?? throw new ExternalProviderException("yt-dlp devolvió una respuesta JSON vacía.");
        }
        catch (JsonException ex)
        {
            throw new ExternalProviderException("yt-dlp devolvió una respuesta que no se pudo interpretar como JSON.", ex);
        }
    }
}
