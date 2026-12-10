using System.Text.RegularExpressions;
using YouTubeTranscriptManager.Domain.Common;

namespace YouTubeTranscriptManager.Domain.ValueObjects;

/// <summary>
/// An IETF-style language tag ("es", "en", "es-ES"). Normalized to a canonical casing
/// so that comparisons between a user's request and a provider's track listing never
/// fail just because of "ES" vs "es".
/// </summary>
public sealed partial class LanguageCode : IEquatable<LanguageCode>
{
    public string Value { get; }

    private LanguageCode(string value)
    {
        Value = value;
    }

    public static Result<LanguageCode> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<LanguageCode>.Failure("El idioma no puede estar vacío.");
        }

        var trimmed = raw.Trim();
        if (!TagPattern().IsMatch(trimmed))
        {
            return Result<LanguageCode>.Failure($"'{raw}' no es un código de idioma válido.");
        }

        return Result<LanguageCode>.Success(new LanguageCode(Normalize(trimmed)));
    }

    private static string Normalize(string tag)
    {
        var parts = tag.Split('-');
        return parts.Length == 1
            ? parts[0].ToLowerInvariant()
            : $"{parts[0].ToLowerInvariant()}-{parts[1].ToUpperInvariant()}";
    }

    [GeneratedRegex("^[A-Za-z]{2,3}(-[A-Za-z]{2})?$")]
    private static partial Regex TagPattern();

    public bool Equals(LanguageCode? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as LanguageCode);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value;
}
