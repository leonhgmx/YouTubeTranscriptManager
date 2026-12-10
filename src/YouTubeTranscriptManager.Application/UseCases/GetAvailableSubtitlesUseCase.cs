using Microsoft.Extensions.Logging;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Application.Common;
using YouTubeTranscriptManager.Application.Models;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Application.UseCases;

/// <summary>
/// Lists the subtitle languages/types available for a video, without downloading any
/// subtitle content. Backs the frontend's language selector so the user can see what
/// is actually available before committing to a transcript request.
/// </summary>
public sealed class GetAvailableSubtitlesUseCase
{
    private readonly IVideoMetadataProvider _metadataProvider;
    private readonly ISubtitleProvider _subtitleProvider;
    private readonly ILogger<GetAvailableSubtitlesUseCase> _logger;

    public GetAvailableSubtitlesUseCase(
        IVideoMetadataProvider metadataProvider,
        ISubtitleProvider subtitleProvider,
        ILogger<GetAvailableSubtitlesUseCase> logger)
    {
        _metadataProvider = metadataProvider;
        _subtitleProvider = subtitleProvider;
        _logger = logger;
    }

    public async Task<UseCaseResult<AvailableSubtitlesResult>> ExecuteAsync(string? rawUrl, CancellationToken cancellationToken)
    {
        var urlResult = YouTubeUrl.Parse(rawUrl);
        if (!urlResult.IsSuccess)
        {
            return UseCaseResult<AvailableSubtitlesResult>.Failure(TranscriptFailureReason.InvalidUrl, urlResult.Error!);
        }

        var videoId = urlResult.Value.VideoId;

        try
        {
            var metadata = await _metadataProvider.GetMetadataAsync(videoId, cancellationToken);
            var availableTracks = await _subtitleProvider.GetAvailableTracksAsync(videoId, cancellationToken);

            if (availableTracks.Count == 0)
            {
                return UseCaseResult<AvailableSubtitlesResult>.Failure(
                    TranscriptFailureReason.SubtitlesNotFound, "El video no tiene subtítulos disponibles.");
            }

            var result = new AvailableSubtitlesResult(videoId, metadata.Title, availableTracks);
            return UseCaseResult<AvailableSubtitlesResult>.Success(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (VideoUnavailableException)
        {
            return UseCaseResult<AvailableSubtitlesResult>.Failure(TranscriptFailureReason.VideoUnavailable, "El video no está disponible.");
        }
        catch (ExternalProviderTimeoutException ex)
        {
            _logger.LogWarning(ex, "Timeout del proveedor externo al listar subtítulos de {VideoId}", videoId);
            return UseCaseResult<AvailableSubtitlesResult>.Failure(TranscriptFailureReason.Timeout, "La operación superó el tiempo máximo permitido.");
        }
        catch (ExternalProviderException ex)
        {
            _logger.LogError(ex, "Error del proveedor externo al listar subtítulos de {VideoId}", videoId);
            return UseCaseResult<AvailableSubtitlesResult>.Failure(TranscriptFailureReason.ProviderError, "Ocurrió un error al listar los subtítulos disponibles.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al listar subtítulos de {VideoId}", videoId);
            return UseCaseResult<AvailableSubtitlesResult>.Failure(TranscriptFailureReason.UnexpectedError, "Ocurrió un error inesperado.");
        }
    }
}
