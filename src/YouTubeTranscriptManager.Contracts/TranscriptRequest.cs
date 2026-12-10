using System.ComponentModel.DataAnnotations;

namespace YouTubeTranscriptManager.Contracts;

/// <summary>
/// Request body for <c>POST /api/v1/transcripts</c>. <see cref="Required"/> here only
/// catches a structurally missing field with a plain 400 before the request even
/// reaches a use case — the actual URL/language *format* validation is Domain's job
/// (see <c>YouTubeUrl</c>/<c>LanguageCode</c>), not duplicated here.
/// </summary>
public sealed record TranscriptRequest(
    [Required] string VideoUrl,
    [Required] string Language);
