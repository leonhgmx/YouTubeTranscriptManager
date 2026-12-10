using YouTubeTranscriptManager.Domain.Common;

namespace YouTubeTranscriptManager.Domain.ValueObjects;

/// <summary>
/// A YouTube video URL that has been proven to point at a real, well-formed YouTube
/// video page. Parsing is deliberately strict (exact host allowlist, known path
/// shapes only) because this value is the only thing standing between "a user pasted
/// text" and "the backend asks an external process to fetch something" — a loose
/// parser here is an SSRF/arbitrary-target vector, not just a UX nicety.
/// </summary>
public sealed class YouTubeUrl
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "youtu.be",
    };

    public string OriginalUrl { get; }

    public VideoId VideoId { get; }

    private YouTubeUrl(string originalUrl, VideoId videoId)
    {
        OriginalUrl = originalUrl;
        VideoId = videoId;
    }

    public static Result<YouTubeUrl> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<YouTubeUrl>.Failure("La URL no puede estar vacía.");
        }

        var trimmed = raw.Trim();

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return Result<YouTubeUrl>.Failure("La URL proporcionada no es una URL válida.");
        }

        if (uri.Scheme is not ("https" or "http"))
        {
            return Result<YouTubeUrl>.Failure("Solo se admiten URLs http o https.");
        }

        if (!AllowedHosts.Contains(uri.Host))
        {
            return Result<YouTubeUrl>.Failure($"El dominio '{uri.Host}' no está permitido.");
        }

        var rawIdResult = ExtractRawVideoId(uri);
        if (!rawIdResult.IsSuccess)
        {
            return Result<YouTubeUrl>.Failure(rawIdResult.Error!);
        }

        return VideoId.Create(rawIdResult.Value).Match(
            id => Result<YouTubeUrl>.Success(new YouTubeUrl(trimmed, id)),
            error => Result<YouTubeUrl>.Failure(error));
    }

    private static Result<string> ExtractRawVideoId(Uri uri)
    {
        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            return segments.Length >= 1
                ? Result<string>.Success(segments[0])
                : Result<string>.Failure("La URL de youtu.be no contiene un identificador de video.");
        }

        if (segments.Length == 0)
        {
            return Result<string>.Failure("La URL de YouTube no apunta a un video.");
        }

        if (segments[0] == "watch")
        {
            var videoParam = GetQueryParameter(uri.Query, "v");
            return videoParam is not null
                ? Result<string>.Success(videoParam)
                : Result<string>.Failure("La URL de YouTube no incluye el parámetro 'v'.");
        }

        if (segments[0] == "shorts" && segments.Length >= 2)
        {
            return Result<string>.Success(segments[1]);
        }

        return Result<string>.Failure("La variante de URL de YouTube no está soportada.");
    }

    private static string? GetQueryParameter(string query, string key)
    {
        if (string.IsNullOrEmpty(query))
        {
            return null;
        }

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[0] == key)
            {
                return Uri.UnescapeDataString(parts[1]);
            }
        }

        return null;
    }

    public override string ToString() => OriginalUrl;
}
