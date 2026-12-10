# YouTube Transcript Manager

Aplicación web para obtener la transcripción de un video de YouTube a partir de su URL.

## Objetivo

Este proyecto existe para practicar Clean Architecture, DDD táctico, SOLID y testing
automatizado sobre un caso de uso real pero acotado — no para resolverlo de la forma
más rápida posible. Cada decisión de diseño está justificada en
`docs/architecture-decisions.md`.

## Arquitectura

Clean Architecture en el backend (.NET), SPA en Angular. Ver `docs/architecture.md`
para el diagrama de capas y el flujo completo, y `docs/architecture-decisions.md` para
el porqué de cada decisión no trivial.

```
src/YouTubeTranscriptManager.Domain          — Value Objects, reglas de negocio puras
src/YouTubeTranscriptManager.Application     — casos de uso, puertos (interfaces)
src/YouTubeTranscriptManager.Infrastructure  — yt-dlp real, parsing VTT, normalización
src/YouTubeTranscriptManager.Api             — controladores ASP.NET Core, Swagger, CORS, rate limiting
src/YouTubeTranscriptManager.Contracts       — DTOs HTTP
frontend/youtube-transcript-manager-ui       — SPA Angular                       (Fase 5, pendiente)
tests/...                                    — un proyecto de test por capa de src/
```

## Tecnologías

- **Backend**: C#, .NET 10 (TFM `net10.0`), ASP.NET Core Web API, xUnit, Moq.
- **Motor de extracción de subtítulos**: [yt-dlp](https://github.com/yt-dlp/yt-dlp),
  ejecutado desde el backend, nunca desde Angular.
- **Frontend**: Angular 20, Standalone Components, Signals, Reactive Forms, SCSS.

## Estado actual

**Fase 4 completada** (Domain + Application + Infrastructure + Api, con tests: 111
pruebas en verde, y verificación manual exitosa contra un video real de YouTube). Ver
`progress.md` para el detalle exacto de qué existe, qué falta, y los resultados reales
de la última ejecución de `dotnet test`.

## Requisitos

Ver `docs/setup-windows.md` para las versiones exactas verificadas en este entorno.

## Compilar y probar

```powershell
dotnet build YouTubeTranscriptManager.sln
dotnet test
```

## Ejecutar el backend localmente

```powershell
cd src/YouTubeTranscriptManager.Api
dotnet run
```

Requiere `appsettings.Development.json` con `YtDlp:ExecutablePath` apuntando a un
`yt-dlp.exe` real (ver `docs/setup-windows.md`). Con `ASPNETCORE_ENVIRONMENT=Development`,
Swagger queda disponible en `/swagger`.

El frontend Angular todavía no existe (Fase 5); este README se actualizará con sus
propios comandos de instalación/ejecución cuando se cree.

## Documentación

- `docs/architecture.md` — capas, regla de dependencia, diagrama de flujo.
- `docs/architecture-decisions.md` — ADRs.
- `docs/api-design.md` — contrato REST, implementado.
- `docs/subtitle-processing.md` — normalización de VTT, implementado (incluye el
  algoritmo de deduplicación real, corregido tras probar contra un video real).
- `docs/security.md` — controles de seguridad, implementados y previstos.
- `docs/testing-strategy.md` — qué se prueba, cómo y con qué.
- `docs/setup-windows.md` — entorno verificado y configuración local.
- `progress.md` — bitácora de avance, decisiones y pendientes.
