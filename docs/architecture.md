# Arquitectura

## Objetivo

El proyecto existe para practicar Clean Architecture, DDD táctico y buenas prácticas de
testing en un caso de uso real pero acotado: obtener la transcripción de un video de
YouTube a partir de su URL. El objetivo no es la forma más corta de resolverlo, sino la
separación de responsabilidades correcta.

## Capas y regla de dependencia

```
Api  ──depende de──▶  Application  ──depende de──▶  Domain
 │                         ▲
 └────depende de───▶ Infrastructure ───implementa───┘
                            │
                      (yt-dlp, parsers, etc.)

Contracts: sin dependencias, consumido por Api (y opcionalmente por Infrastructure
           para mapear resultados de proveedores externos si algún día lo necesitara).
```

Regla de dependencia (de afuera hacia adentro):

- **Domain**: no referencia ningún otro proyecto. Sin ASP.NET Core, sin yt-dlp, sin
  Infrastructure. Solo tipos de C# puro.
- **Application**: referencia únicamente Domain. Define los *puertos* (interfaces) que
  Infrastructure deberá implementar — Application nunca referencia Infrastructure.
- **Infrastructure**: referencia Application (para implementar sus interfaces) y Domain.
  Aquí vive todo lo que habla con el mundo exterior (ejecutar `yt-dlp`, leer archivos
  temporales, parsear VTT real).
- **Api**: referencia Application, Infrastructure (solo para componer la Inyección de
  Dependencias en `Program.cs`) y Contracts. Los controladores no contienen lógica de
  negocio; solo traducen HTTP ↔ casos de uso.
- **Contracts**: DTOs HTTP puros, sin dependencias de las demás capas.

Esta regla es la que hace posible, por ejemplo, sustituir `yt-dlp` por otra herramienta
sin tocar un solo archivo de `Application` o `Domain`: solo se escribiría una nueva
implementación de `ISubtitleProvider`.

## Flujo completo (sección 3 de la especificación)

```
URL de YouTube
   │
   ▼  (Angular: YouTubeUrlValidator client-side, UX only)
Angular → POST /api/v1/transcripts { videoUrl, language }
   │
   ▼
Api.Controller            — valida forma del contrato, invoca el caso de uso
   │
   ▼
Application.GetTranscriptUseCase
   │  1. YouTubeUrl.Parse(videoUrl)         (Domain — revalida, SSRF-safe allowlist)
   │  2. IVideoMetadataProvider.GetMetadataAsync
   │  3. ISubtitleProvider.GetAvailableTracksAsync
   │  4. SubtitleTrackSelectionPolicy.Select (Domain — manual > automático)
   │  5. ISubtitleProvider.GetTrackContentAsync
   │  6. ISubtitleParser.Parse               (VTT → cues)
   │  7. ITranscriptNormalizer.Normalize     (cues → TranscriptContent, Domain)
   ▼
UseCaseResult<TranscriptResult>
   │
   ▼
Api.Controller → mapea a TranscriptResponse / ProblemDetails
   │
   ▼
Angular → muestra texto, cuenta de palabras, botón "Copiar"
```

El mismo flujo, sin los pasos 5-7, es el que usa `GetAvailableSubtitlesUseCase` para
alimentar el selector de idioma del frontend.

## Por qué Domain Service en vez de lógica en el caso de uso

`SubtitleTrackSelectionPolicy` (prioridad manual > automático, fallback de idioma) es
una regla de negocio pura: no necesita red, reloj ni aleatoriedad, y sus entradas y
salidas son objetos de Domain. Colocarla en Domain como método estático permite
probarla con listas en memoria, sin mocks, y reutilizarla igual desde
`GetTranscriptUseCase` como desde `GetAvailableSubtitlesUseCase` si hiciera falta.

## Estado de la implementación

Ver `progress.md` para lo que existe hoy (Domain + Application, con tests) frente a lo
que está diseñado pero pendiente de construir (Infrastructure, Api, Angular).
