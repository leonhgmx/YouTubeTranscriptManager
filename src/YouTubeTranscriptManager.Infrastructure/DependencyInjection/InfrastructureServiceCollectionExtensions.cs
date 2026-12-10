using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Infrastructure.Configuration;
using YouTubeTranscriptManager.Infrastructure.Processes;
using YouTubeTranscriptManager.Infrastructure.Subtitles;

namespace YouTubeTranscriptManager.Infrastructure.DependencyInjection;

/// <summary>
/// Wires every Application port to its yt-dlp-backed implementation. The Api project
/// (Fase 4) calls <see cref="AddInfrastructure"/> once from <c>Program.cs</c> and never
/// needs to reference anything under this project's internal namespaces directly.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<YtDlpOptions>()
            .Bind(configuration.GetSection(YtDlpOptions.SectionName));
        services.AddSingleton<IValidateOptions<YtDlpOptions>, YtDlpOptionsValidator>();

        services.AddSingleton<YtDlpProcessRunner>();
        services.AddScoped<YtDlpVideoCatalog>();
        services.AddScoped<IVideoMetadataProvider, YtDlpVideoMetadataProvider>();
        services.AddScoped<ISubtitleProvider, YtDlpSubtitleProvider>();
        services.AddSingleton<ISubtitleParser, VttSubtitleParser>();
        services.AddSingleton<ITranscriptNormalizer, TranscriptNormalizer>();

        return services;
    }
}
