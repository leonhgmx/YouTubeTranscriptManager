using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Abstractions;

/// <summary>
/// Lists and fetches subtitle tracks for a video. Split into two methods so the use
/// case can apply <c>SubtitleTrackSelectionPolicy</c> before paying the cost of
/// downloading any actual subtitle content.
/// </summary>
public interface ISubtitleProvider
{
    /// <exception cref="YouTubeTranscriptManager.Application.Common.ExternalProviderException">
    /// The provider could not list the available tracks.
    /// </exception>
    Task<IReadOnlyList<SubtitleTrack>> GetAvailableTracksAsync(VideoId videoId, CancellationToken cancellationToken);

    /// <exception cref="YouTubeTranscriptManager.Application.Common.ExternalProviderException">
    /// The provider could not fetch the content of the requested track.
    /// </exception>
    Task<RawSubtitleContent> GetTrackContentAsync(VideoId videoId, SubtitleTrack track, CancellationToken cancellationToken);
}
