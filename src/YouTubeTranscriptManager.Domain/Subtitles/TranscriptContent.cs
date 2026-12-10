using YouTubeTranscriptManager.Domain.Common;

namespace YouTubeTranscriptManager.Domain.Subtitles;

/// <summary>
/// The final, human-readable transcript text. Construction itself enforces the rule
/// that an empty or whitespace-only transcript is never a success — a provider that
/// produced no real content must be reported as "no transcript available", never as
/// an empty string wearing a 200 OK.
/// </summary>
public sealed class TranscriptContent
{
    public string Text { get; }

    public int WordCount { get; }

    private TranscriptContent(string text, int wordCount)
    {
        Text = text;
        WordCount = wordCount;
    }

    public static Result<TranscriptContent> Create(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Result<TranscriptContent>.Failure("El contenido de la transcripción no puede estar vacío.");
        }

        var trimmed = text.Trim();
        var wordCount = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        return Result<TranscriptContent>.Success(new TranscriptContent(trimmed, wordCount));
    }
}
