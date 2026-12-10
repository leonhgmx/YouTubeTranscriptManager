using YouTubeTranscriptManager.Domain.Common;
using YouTubeTranscriptManager.Domain.Subtitles;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.Abstractions;

/// <summary>
/// Extension point for a future speech-recognition fallback (e.g. Whisper) for videos
/// that have no retrievable subtitles at all. Intentionally has no implementation yet:
/// the first version of this application only ever reads subtitles yt-dlp already
/// exposes, and never transcribes audio itself. Wiring this in later must still only
/// ever run against audio the user is authorized to process.
/// </summary>
public interface ISpeechTranscriptionEngine
{
    Task<Result<TranscriptContent>> TranscribeAsync(Stream audio, LanguageCode language, CancellationToken cancellationToken);
}
