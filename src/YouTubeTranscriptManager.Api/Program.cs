using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using YouTubeTranscriptManager.Api.Configuration;
using YouTubeTranscriptManager.Api.ErrorHandling;
using YouTubeTranscriptManager.Application.UseCases;
using YouTubeTranscriptManager.Infrastructure.Configuration;
using YouTubeTranscriptManager.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<GetTranscriptUseCase>();
builder.Services.AddScoped<GetAvailableSubtitlesUseCase>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.Configure<CorsSettings>(builder.Configuration.GetSection(CorsSettings.SectionName));
var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
builder.Services.AddCors(options => options.AddPolicy(
    "Frontend",
    policy => policy.WithOrigins(corsSettings.AllowedOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter(RateLimiterPolicies.Transcripts, limiterOptions =>
    {
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.PermitLimit = 20;
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
});

var app = builder.Build();

// Fail fast: an unusable yt-dlp configuration must stop the app at startup, not surface
// as a confusing error on a user's first request (see docs/architecture-decisions.md, ADR-008).
_ = app.Services.GetRequiredService<IOptions<YtDlpOptions>>().Value;

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// The container only receives traffic through Lightsail's own load balancer, which
// terminates TLS and forwards plain HTTP: without this, UseHttpsRedirection below sees
// every request as HTTP and redirects it right back to itself. KnownNetworks/KnownProxies
// are cleared because that load balancer's address isn't known ahead of time and isn't
// reachable directly from the internet otherwise.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    KnownIPNetworks = { },
    KnownProxies = { },
});

app.MapGet("/health", () => Results.Ok()).ExcludeFromDescription();

// CORS must come first: when both the "http" and "https" launch profiles are active,
// UseHttpsRedirection below issues a 307 to the https port for any plain-http request;
// if that redirect response is generated before UseCors runs, it carries no
// Access-Control-Allow-Origin header, so the browser reports a CORS failure (visible
// as net::ERR_FAILED) even though nothing is actually wrong with the allowed origins.
// Running CORS first also keeps its headers on error responses from UseExceptionHandler.
app.UseCors("Frontend");
app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
