using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using YouTubeTranscriptManager.Application.Abstractions;
using YouTubeTranscriptManager.Infrastructure.DependencyInjection;

namespace YouTubeTranscriptManager.Infrastructure.Tests.DependencyInjection;

public class InfrastructureServiceCollectionExtensionsTests
{
    [Fact]
    public void AddInfrastructure_RegistersAnImplementationForEveryApplicationPort()
    {
        var existingFile = Path.GetTempFileName();
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["YtDlp:ExecutablePath"] = existingFile,
                })
                .Build();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructure(configuration);

            using var provider = services.BuildServiceProvider();

            Assert.NotNull(provider.GetRequiredService<IVideoMetadataProvider>());
            Assert.NotNull(provider.GetRequiredService<ISubtitleProvider>());
            Assert.NotNull(provider.GetRequiredService<ISubtitleParser>());
            Assert.NotNull(provider.GetRequiredService<ITranscriptNormalizer>());
        }
        finally
        {
            File.Delete(existingFile);
        }
    }
}
