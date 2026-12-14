FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/YouTubeTranscriptManager.Api/YouTubeTranscriptManager.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Pinned so builds are reproducible; bump deliberately, not via "latest".
ADD https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp_linux /usr/local/bin/yt-dlp
RUN chmod a+rx /usr/local/bin/yt-dlp

COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080 \
    YtDlp__ExecutablePath=/usr/local/bin/yt-dlp \
    YtDlp__TemporaryDirectory=/tmp/YouTubeTranscriptManager

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "YouTubeTranscriptManager.Api.dll"]
