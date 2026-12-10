using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <inheritdoc cref="IVideoMetadataProvider"/>
public sealed class YtDlpVideoMetadataProvider : IVideoMetadataProvider
{
    private readonly YtDlpVideoCatalog _catalog;

    public YtDlpVideoMetadataProvider(YtDlpVideoCatalog catalog)
    {
        _catalog = catalog;
    }

    public async Task<VideoMetadata> GetMetadataAsync(VideoId videoId, CancellationToken cancellationToken)
    {
        var json = await _catalog.GetAsync(videoId, cancellationToken);
        return YtDlpOutputMapper.MapMetadata(videoId, json);
    }
}
