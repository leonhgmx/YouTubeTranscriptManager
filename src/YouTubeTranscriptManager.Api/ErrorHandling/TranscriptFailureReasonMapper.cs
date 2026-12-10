using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using YouTubeTranscriptManager.Application.Common;

namespace YouTubeTranscriptManager.Api.ErrorHandling;

/// <summary>
/// The single place that turns a <see cref="TranscriptFailureReason"/> into an HTTP
/// response, per docs/api-design.md. Nothing else in the Api project decides a status
/// code for a failed use case — this is what keeps that mapping consistent across both
/// endpoints instead of duplicated per controller action.
/// </summary>
public static class TranscriptFailureReasonMapper
{
    public static ProblemDetails ToProblemDetails(TranscriptFailureReason reason, string detail)
    {
        var (statusCode, title, typeSlug) = reason switch
        {
            TranscriptFailureReason.InvalidUrl => (StatusCodes.Status400BadRequest, "URL inválida", "invalid-url"),
            TranscriptFailureReason.VideoUnavailable => (StatusCodes.Status404NotFound, "Video no disponible", "video-unavailable"),
            TranscriptFailureReason.SubtitlesNotFound => (StatusCodes.Status404NotFound, "Subtítulos no encontrados", "subtitles-not-found"),
            TranscriptFailureReason.LanguageNotAvailable => (StatusCodes.Status404NotFound, "Idioma no disponible", "language-not-available"),
            TranscriptFailureReason.ProviderError => (StatusCodes.Status502BadGateway, "Error del proveedor de subtítulos", "provider-error"),
            TranscriptFailureReason.Timeout => (StatusCodes.Status504GatewayTimeout, "Tiempo de espera agotado", "timeout"),
            TranscriptFailureReason.UnexpectedError => (StatusCodes.Status500InternalServerError, "Error inesperado", "unexpected-error"),
            _ => (StatusCodes.Status500InternalServerError, "Error inesperado", "unexpected-error"),
        };

        return new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Type = $"https://youtubetranscriptmanager.dev/errors/{typeSlug}",
            Extensions = { ["failureReason"] = reason.ToString() },
        };
    }
}
