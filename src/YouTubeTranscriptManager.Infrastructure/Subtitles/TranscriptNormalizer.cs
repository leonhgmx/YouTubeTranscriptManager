using System.Text;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.Common;
using YouTubeTranscriptManager.Domain.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <inheritdoc cref="ITranscriptNormalizer"/>
public sealed class TranscriptNormalizer : ITranscriptNormalizer
{
    /// <summary>A gap this large between consecutive cues is treated as a paragraph break.</summary>
    private static readonly TimeSpan ParagraphGapThreshold = TimeSpan.FromSeconds(2);

    public Result<TranscriptContent> Normalize(IReadOnlyList<SubtitleCue> cues)
    {
        var builder = new StringBuilder();
        var previousText = string.Empty;
        TimeSpan? previousEnd = null;

        foreach (var cue in cues)
        {
            var text = cue.Text.Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var newPart = ExtractNewPart(previousText, text);
            previousText = text;

            if (newPart is null)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                var gap = previousEnd.HasValue ? cue.Start - previousEnd.Value : TimeSpan.Zero;
                builder.Append(gap > ParagraphGapThreshold ? "\n\n" : " ");
            }

            builder.Append(newPart);
            previousEnd = cue.End;
        }

        return TranscriptContent.Create(builder.ToString());
    }

    /// <summary>
    /// YouTube's real auto-generated captions scroll a fixed-size window of lines: cue
    /// N+1 commonly repeats the *tail* of cue N as its own *head*, then adds new words
    /// — not a strict "cue N+1 starts with the whole of cue N" growth (that pattern
    /// does also occur and is just the case where the whole overlap equals the whole
    /// previous cue). Finding the longest run where the end of the previous cue's
    /// words matches the start of the current cue's words — and keeping only what
    /// follows that run — handles both shapes with one algorithm, without ever
    /// touching cues whose resemblance isn't this specific scrolling overlap, which is
    /// what keeps legitimately repeated words/sentences intact.
    /// </summary>
    private static string? ExtractNewPart(string previousText, string currentText)
    {
        if (previousText.Length == 0)
        {
            return currentText;
        }

        if (currentText.Equals(previousText, StringComparison.Ordinal))
        {
            return null;
        }

        var previousWords = previousText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var currentWords = currentText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var overlap = FindOverlap(previousWords, currentWords);
        if (overlap == currentWords.Length)
        {
            // Every word of the current cue is already covered by the previous cue's tail.
            return null;
        }

        return string.Join(' ', currentWords.Skip(overlap));
    }

    /// <summary>
    /// The longest word count <c>k</c> such that the last <c>k</c> words of
    /// <paramref name="previousWords"/> equal the first <c>k</c> words of
    /// <paramref name="currentWords"/>. Prefers the longest match to avoid a short,
    /// coincidental overlap (a shared common word) masking a longer real one.
    /// </summary>
    private static int FindOverlap(string[] previousWords, string[] currentWords)
    {
        var maxPossibleOverlap = Math.Min(previousWords.Length, currentWords.Length);

        for (var candidate = maxPossibleOverlap; candidate > 0; candidate--)
        {
            var previousTailStart = previousWords.Length - candidate;
            var matches = true;
            for (var i = 0; i < candidate; i++)
            {
                if (!string.Equals(previousWords[previousTailStart + i], currentWords[i], StringComparison.Ordinal))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return candidate;
            }
        }

        return 0;
    }
}
