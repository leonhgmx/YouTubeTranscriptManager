using System.Net;
using System.Text.RegularExpressions;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Models;

namespace YouTubeTranscriptManager.Infrastructure.Subtitles;

/// <inheritdoc cref="ISubtitleParser"/>
public sealed partial class VttSubtitleParser : ISubtitleParser
{
    public IReadOnlyList<SubtitleCue> Parse(RawSubtitleContent content)
    {
        var cues = new List<SubtitleCue>();
        var lines = content.Content.Replace("\r\n", "\n").Split('\n');

        var index = 0;
        while (index < lines.Length)
        {
            var line = lines[index].Trim();

            if (line.Length == 0 || line.StartsWith("WEBVTT", StringComparison.Ordinal) ||
                line.StartsWith("NOTE", StringComparison.Ordinal) ||
                line.StartsWith("STYLE", StringComparison.Ordinal) ||
                line.StartsWith("REGION", StringComparison.Ordinal))
            {
                index++;
                continue;
            }

            var timestampMatch = TimestampLinePattern().Match(line);
            if (!timestampMatch.Success && index + 1 < lines.Length)
            {
                // This line was a cue identifier; the timestamp line follows it.
                timestampMatch = TimestampLinePattern().Match(lines[index + 1].Trim());
                if (timestampMatch.Success)
                {
                    index++;
                }
            }

            if (!timestampMatch.Success)
            {
                index++;
                continue;
            }

            var start = ParseTimestamp(timestampMatch.Groups["start"].Value);
            var end = ParseTimestamp(timestampMatch.Groups["end"].Value);
            index++;

            var textLines = new List<string>();
            while (index < lines.Length && lines[index].Trim().Length > 0)
            {
                textLines.Add(lines[index]);
                index++;
            }

            var text = CleanCueText(string.Join(' ', textLines));
            if (text.Length > 0)
            {
                cues.Add(new SubtitleCue(start, end, text));
            }
        }

        return cues;
    }

    private static string CleanCueText(string rawText)
    {
        var withoutTags = InlineTagPattern().Replace(rawText, string.Empty);
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return WhitespacePattern().Replace(decoded, " ").Trim();
    }

    private static TimeSpan ParseTimestamp(string raw)
    {
        var match = TimestampValuePattern().Match(raw);
        var hours = match.Groups["hours"].Success ? int.Parse(match.Groups["hours"].Value) : 0;
        var minutes = int.Parse(match.Groups["minutes"].Value);
        var seconds = int.Parse(match.Groups["seconds"].Value);
        var milliseconds = int.Parse(match.Groups["millis"].Value);
        return new TimeSpan(0, hours, minutes, seconds, milliseconds);
    }

    [GeneratedRegex(@"^(?<start>[\d:.,]+)\s*-->\s*(?<end>[\d:.,]+)")]
    private static partial Regex TimestampLinePattern();

    [GeneratedRegex(@"(?:(?<hours>\d+):)?(?<minutes>\d{2}):(?<seconds>\d{2})[.,](?<millis>\d{3})")]
    private static partial Regex TimestampValuePattern();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex InlineTagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
