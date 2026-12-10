using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Contracts;

namespace YouTubeTranscriptManager.Api.Mapping;

/// <summary>
/// Translates Application's internal result models into the HTTP-facing Contracts
/// DTOs. Kept out of the controller so the controller stays a thin HTTP/use-case
/// adapter (section 4.4 of the spec: "los controladores deben ser delgados").
/// </summary>
public static class TranscriptMappingExtensions
{
    public static TranscriptResponse ToResponse(this TranscriptResult result) =>
        new(
            result.VideoId.Value,
            result.Title,
            result.Language.Value,
            result.SubtitleType.ToString(),
            result.Transcript.WordCount,
            result.Transcript.Text);

    public static AvailableSubtitlesResponse ToResponse(this AvailableSubtitlesResult result) =>
        new(
            result.VideoId.Value,
            result.Title,
            result.AvailableTracks
                .Select(track => new SubtitleTrackDto(track.Language.Value, track.Kind.ToString()))
                .ToList());
}
