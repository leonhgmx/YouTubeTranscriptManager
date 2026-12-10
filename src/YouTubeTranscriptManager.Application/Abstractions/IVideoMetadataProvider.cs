using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Abstractions;

/// <summary>
/// Retrieves metadata about a YouTube video. Implemented in Infrastructure; Application
/// knows nothing about how (yt-dlp, an API, or anything else).
/// </summary>
public interface IVideoMetadataProvider
{
    /// <exception cref="YouTubeTranscriptManager.Application.Common.VideoUnavailableException">
    /// The video does not exist, is private, or was removed.
    /// </exception>
    /// <exception cref="YouTubeTranscriptManager.Application.Common.ExternalProviderException">
    /// The provider could not complete the request.
    /// </exception>
    Task<VideoMetadata> GetMetadataAsync(VideoId videoId, CancellationToken cancellationToken);
}
