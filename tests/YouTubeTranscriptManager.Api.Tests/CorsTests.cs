namespace YouTubeTranscriptManager.Api.Tests;

/// <summary>Verifies CORS is wired to the explicit allowlist, not left open (docs/security.md).</summary>
public class CorsTests : IClassFixture<TranscriptsApiFactory>
{
    private readonly HttpClient _client;

    public CorsTests(TranscriptsApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AllowedOrigin_ReceivesAccessControlAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/transcripts/available-subtitles?videoUrl=not-a-url");
        request.Headers.Add("Origin", "http://localhost:4200");

        var response = await _client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Contains("http://localhost:4200", values!);
    }

    [Fact]
    public async Task DisallowedOrigin_DoesNotReceiveAccessControlAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/transcripts/available-subtitles?videoUrl=not-a-url");
        request.Headers.Add("Origin", "http://evil.example.com");

        var response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
