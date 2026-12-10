using YouTubeTranscriptManager.Domain.Enums;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Domain.Subtitles;

/// <summary>
/// Encodes the business rule for picking one subtitle track out of everything a
/// provider reports as available: a manual track in the requested language beats an
/// automatic one in the same language, and neither is considered when the requested
/// language has no track at all. Pure and stateless on purpose — it is the one piece
/// of this feature's logic with no I/O, so it is tested directly with plain objects
/// instead of mocks.
/// </summary>
public static class SubtitleTrackSelectionPolicy
{
    public static SubtitleSelectionResult Select(IReadOnlyCollection<SubtitleTrack> availableTracks, LanguageCode requestedLanguage)
    {
        if (availableTracks.Count == 0)
        {
            return SubtitleSelectionResult.Failure(SubtitleSelectionFailure.NoTracksAvailable);
        }

        var manualMatch = availableTracks.FirstOrDefault(
            t => t.Kind == SubtitleKind.Manual && t.Language.Equals(requestedLanguage));
        if (manualMatch is not null)
        {
            return SubtitleSelectionResult.Success(manualMatch);
        }

        var automaticMatch = availableTracks.FirstOrDefault(
            t => t.Kind == SubtitleKind.Automatic && t.Language.Equals(requestedLanguage));
        if (automaticMatch is not null)
        {
            return SubtitleSelectionResult.Success(automaticMatch);
        }

        return SubtitleSelectionResult.Failure(SubtitleSelectionFailure.LanguageNotAvailable);
    }
}
