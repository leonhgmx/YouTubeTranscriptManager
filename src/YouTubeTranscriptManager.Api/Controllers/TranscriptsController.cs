using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using YouTubeTranscriptManager.Api.ErrorHandling;
using YouTubeTranscriptManager.Api.Mapping;
using YouTubeTranscriptManager.Application.UseCases;
using YouTubeTranscriptManager.Contracts;

namespace YouTubeTranscriptManager.Api.Controllers;

/// <summary>
/// Thin HTTP adapter over <see cref="GetTranscriptUseCase"/> and
/// <see cref="GetAvailableSubtitlesUseCase"/>: no business logic lives here, only
/// request/response translation (section 4.4 of the spec).
/// </summary>
[ApiController]
[Route("api/v1/transcripts")]
[EnableRateLimiting(RateLimiterPolicies.Transcripts)]
public sealed class TranscriptsController : ControllerBase
{
    private readonly GetTranscriptUseCase _getTranscript;
    private readonly GetAvailableSubtitlesUseCase _getAvailableSubtitles;

    public TranscriptsController(GetTranscriptUseCase getTranscript, GetAvailableSubtitlesUseCase getAvailableSubtitles)
    {
        _getTranscript = getTranscript;
        _getAvailableSubtitles = getAvailableSubtitles;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TranscriptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTranscript(TranscriptRequest request, CancellationToken cancellationToken)
    {
        var result = await _getTranscript.ExecuteAsync(request.VideoUrl, request.Language, cancellationToken);

        if (!result.IsSuccess)
        {
            var problem = TranscriptFailureReasonMapper.ToProblemDetails(result.FailureReason!.Value, result.ErrorMessage!);
            return StatusCode(problem.Status!.Value, problem);
        }

        return Ok(result.Value!.ToResponse());
    }

    [HttpGet("available-subtitles")]
    [ProducesResponseType(typeof(AvailableSubtitlesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableSubtitles([FromQuery] string videoUrl, CancellationToken cancellationToken)
    {
        var result = await _getAvailableSubtitles.ExecuteAsync(videoUrl, cancellationToken);

        if (!result.IsSuccess)
        {
            var problem = TranscriptFailureReasonMapper.ToProblemDetails(result.FailureReason!.Value, result.ErrorMessage!);
            return StatusCode(problem.Status!.Value, problem);
        }

        return Ok(result.Value!.ToResponse());
    }
}
