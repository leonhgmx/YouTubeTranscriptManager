using System.Text.RegularExpressions;
using YouTubeTranscriptManager.Domain.Common;

namespace YouTubeTranscriptManager.Domain.ValueObjects;

/// <summary>
/// The 11-character identifier YouTube assigns to a video. Validating its shape here,
/// rather than trusting whatever a URL parser extracted, stops malformed or malicious
/// identifiers from ever reaching the subtitle-retrieval pipeline.
/// </summary>
public sealed partial class VideoId : IEquatable<VideoId>
{
    public string Value { get; }

    private VideoId(string value)
    {
        Value = value;
    }

    public static Result<VideoId> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<VideoId>.Failure("El identificador del video no puede estar vacío.");
        }

        return IdPattern().IsMatch(raw)
            ? Result<VideoId>.Success(new VideoId(raw))
            : Result<VideoId>.Failure($"'{raw}' no tiene el formato de un identificador de video de YouTube.");
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex IdPattern();

    public bool Equals(VideoId? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as VideoId);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value;
}
