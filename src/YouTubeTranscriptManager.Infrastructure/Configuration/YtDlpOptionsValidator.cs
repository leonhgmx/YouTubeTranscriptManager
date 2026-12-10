using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Domain.ValueObjects;

namespace YouTubeTranscriptManager.Infrastructure.Configuration;

/// <summary>
/// Validates <see cref="YtDlpOptions"/> as early as possible (startup, not the first
/// request) so a missing executable or a nonsensical timeout fails loudly instead of
/// surfacing as a confusing runtime error from deep inside a use case.
/// </summary>
public sealed class YtDlpOptionsValidator : IValidateOptions<YtDlpOptions>
{
    public ValidateOptionsResult Validate(string? name, YtDlpOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ExecutablePath))
        {
            failures.Add($"{YtDlpOptions.SectionName}:ExecutablePath es obligatorio.");
        }
        else if (!File.Exists(options.ExecutablePath))
        {
            failures.Add($"{YtDlpOptions.SectionName}:ExecutablePath ('{options.ExecutablePath}') no existe.");
        }

        if (options.TimeoutSeconds <= 0)
        {
            failures.Add($"{YtDlpOptions.SectionName}:TimeoutSeconds debe ser mayor que cero.");
        }

        if (options.MaxConcurrentProcesses <= 0)
        {
            failures.Add($"{YtDlpOptions.SectionName}:MaxConcurrentProcesses debe ser mayor que cero.");
        }

        if (!LanguageCode.Create(options.DefaultLanguage).IsSuccess)
        {
            failures.Add($"{YtDlpOptions.SectionName}:DefaultLanguage ('{options.DefaultLanguage}') no es un código de idioma válido.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
