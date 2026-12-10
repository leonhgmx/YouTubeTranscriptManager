# Diseño de la API (implementado, Fase 4)

Implementado en `YouTubeTranscriptManager.Api` (controladores) y
`YouTubeTranscriptManager.Contracts` (DTOs). Swagger/OpenAPI disponible en
`/swagger` en Development (Swashbuckle.AspNetCore).

## Versionado

Prefijo `/api/v1/...`. Un cambio incompatible en el contrato implicaría `/api/v2`,
nunca una ruptura silenciosa de `v1`.

## `POST /api/v1/transcripts`

Request (`Contracts.TranscriptRequest`):

```json
{
  "videoUrl": "https://www.youtube.com/watch?v=pWi0b9w7-VY",
  "language": "es"
}
```

`videoUrl` y `language` son obligatorios a nivel de contrato (400 inmediato si
faltan); el *formato* de la URL y del idioma lo valida Domain más adentro, vía
`TranscriptFailureReason.InvalidUrl`.

Response 200 (`Contracts.TranscriptResponse`):

```json
{
  "videoId": "pWi0b9w7-VY",
  "title": "Título del video",
  "language": "es",
  "subtitleType": "Automatic",
  "wordCount": 1500,
  "transcript": "Contenido completo de la transcripción..."
}
```

## `GET /api/v1/transcripts/available-subtitles?videoUrl=...`

Response 200 (`Contracts.AvailableSubtitlesResponse`):

```json
{
  "videoId": "pWi0b9w7-VY",
  "title": "Título del video",
  "availableTracks": [
    { "language": "es", "type": "Manual" },
    { "language": "en", "type": "Automatic" }
  ]
}
```

Alimenta el selector de idioma del frontend antes de que el usuario dispare la
descarga de la transcripción completa. Sigue siendo un recurso independiente bajo
`transcripts` (se decidió no fusionarlo con el POST): son dos operaciones con cuerpos
de respuesta y semántica distintos (listar vs. obtener contenido), y la Fase 5 puede
llamar a este endpoint de forma mucho más barata que al POST para poblar el selector.

**Nota de comportamiento real, verificada manualmente contra un video real**: el
`automatic_captions` que reporta yt-dlp incluye, además del idioma realmente detectado
por reconocimiento de voz, todos los idiomas a los que YouTube puede *traducir*
automáticamente esos subtítulos — en la práctica, más de 100 entradas "Automatic" para
casi cualquier video. Esto no es un error: cada uno de esos idiomas efectivamente
produce una transcripción funcional al solicitarse. Se documenta aquí porque afecta la
longitud de la lista que verá el usuario en el selector de idioma (Fase 5), no porque
sea algo que haya que "arreglar".

## Mapeo `TranscriptFailureReason` → HTTP

Implementado en `Api.ErrorHandling.TranscriptFailureReasonMapper` — el único lugar que
decide esta tabla; ningún controlador la duplica.

| `TranscriptFailureReason` | HTTP | `type` (slug) |
|---|---|---|
| `InvalidUrl` | 400 Bad Request | `invalid-url` |
| `VideoUnavailable` | 404 Not Found | `video-unavailable` |
| `SubtitlesNotFound` | 404 Not Found | `subtitles-not-found` |
| `LanguageNotAvailable` | 404 Not Found | `language-not-available` |
| `ProviderError` | 502 Bad Gateway | `provider-error` |
| `Timeout` | 504 Gateway Timeout | `timeout` |
| `UnexpectedError` | 500 Internal Server Error | `unexpected-error` |

El cuerpo es un `ProblemDetails` (RFC 9110) con un campo adicional `failureReason`
(el nombre del enum, p. ej. `"InvalidUrl"`) en `Extensions`, para que Angular pueda
ramificar sobre ese valor sin parsear la URI de `type`. Probado en
`Api.Tests.TranscriptsControllerTests` para cada rama, incluyendo que el mensaje nunca
contiene el detalle de una excepción interna (p. ej. una ruta local).

Cualquier excepción que escape sin pasar por un `UseCaseResult` (es decir, un bug, no
un resultado de negocio esperado) la atrapa `GlobalExceptionHandler` y responde 500
genérico, sin exponer el mensaje real de la excepción (ver `docs/security.md`).

## Otras decisiones cerradas en esta fase

- **Rate limiting**: `FixedWindowLimiter` (20 solicitudes/minuto) aplicado a todo
  `TranscriptsController` vía `[EnableRateLimiting]`, 429 en exceso.
- **CORS**: lista explícita de orígenes desde configuración (`Cors:AllowedOrigins`),
  nunca `*`. Probado en `Api.Tests.CorsTests`.
- **Validación de `YtDlpOptions` al arrancar**: `Program.cs` resuelve
  `IOptions<YtDlpOptions>.Value` explícitamente antes de levantar el servidor
  (ADR-008) — un ejecutable mal configurado detiene el arranque, no la primera
  solicitud de un usuario.
