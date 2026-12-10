using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace YouTubeTranscriptManager.Api.ErrorHandling;

/// <summary>
/// Last-resort safety net for anything that escapes a controller unhandled — which,
/// in the normal case, should be nothing: use cases already convert every expected
/// failure into a <see cref="YouTubeTranscriptManager.Application.Common.UseCaseResult{T}"/>.
/// This exists so a genuine bug still returns a generic 500 instead of leaking an
/// exception message, a stack trace, or a local file path to the client (see
/// docs/security.md) — the real exception is only ever written to the server log.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Excepción no controlada al procesar {Path}", httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Error inesperado",
                Detail = "Ocurrió un error inesperado al procesar la solicitud.",
                Type = "https://youtubetranscriptmanager.dev/errors/unexpected-error",
            },
            cancellationToken);

        return true;
    }
}
