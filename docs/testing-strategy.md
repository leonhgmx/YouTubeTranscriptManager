# Estrategia de pruebas

## Principios

- Ninguna prueba unitaria depende de Internet ni de un video real de YouTube.
- Los procesos externos (`yt-dlp`) se prueban con fixtures locales (archivos `.vtt` de
  ejemplo) en Infrastructure.Tests, nunca invocando el ejecutable real desde una prueba
  unitaria. Una prueba de integración opcional contra el `yt-dlp.exe` real de
  `C:\Temp\SUBS` puede añadirse en Fase 3 como prueba manual/`[Trait("Category","Manual")]`,
  explícitamente excluida de la ejecución automática.
- Los puertos de `Application` se mockean con Moq; nunca se instancia una
  implementación real de Infrastructure en `Application.Tests`.

## Cobertura actual (111 pruebas: Domain 55, Application 14, Infrastructure 33, Api 9)

| Proyecto | Qué cubre |
|---|---|
| `Domain.Tests` | Todas las variantes de URL válidas/inválidas de la sección 3.1, extracción de `VideoId`, normalización de `LanguageCode`, invariante de `TranscriptContent` (vacío rechazado, conteo de palabras, repeticiones legítimas conservadas), prioridad manual/automático y fallbacks de `SubtitleTrackSelectionPolicy`. |
| `Application.Tests` | Camino feliz (manual y fallback automático) de `GetTranscriptUseCase` y `GetAvailableSubtitlesUseCase`, los siete `TranscriptFailureReason`, que el mensaje de error nunca incluye el detalle de la excepción interna, y que `OperationCanceledException` se propaga sin convertirse en un resultado fallido. |
| `Infrastructure.Tests` | `VttSubtitleParser` contra fixtures `.vtt` reales (manual simple, etiquetas de formato/temporización por palabra, vacío, Unicode); `TranscriptNormalizer` (deduplicación de captions que crecen, duplicado exacto, el solapamiento real de ventana deslizante encontrado al probar contra un video real — ver más abajo, palabras repetidas legítimas, salto de párrafo, los dos casos de fallo); `YtDlpOutputMapper` contra un JSON realista de `yt-dlp --dump-json` (distingue manual/automático, filtra `live_chat`/`en-orig`); `YtDlpErrorMapper` (mensajes de "video no disponible" conocidos, incluyendo la redacción real de yt-dlp, vs. error genérico); `YtDlpOptionsValidator` (ejecutable inexistente, timeout/concurrencia inválidos, idioma por defecto malformado); `YtDlpProcessRunner` contra `cmd.exe` real (captura de stdout, exit code no cero, timeout que mata el proceso, cancelación del caller distinguida de un timeout); y que `AddInfrastructure` resuelve una implementación para cada puerto de `Application`. |
| `Api.Tests` | `WebApplicationFactory` con el host real completo, mockeando solo `IVideoMetadataProvider`/`ISubtitleProvider` — el `VttSubtitleParser`/`TranscriptNormalizer` reales siguen en la ruta de ejecución. Cubre: validación de contrato (400 por campos faltantes), el mapeo de los siete `TranscriptFailureReason` a su código HTTP, que el cuerpo de error nunca contiene el detalle de una excepción interna, el camino feliz completo (POST → VTT real → transcripción), el listado de subtítulos disponibles, y CORS (origen permitido recibe el header, uno no permitido no lo recibe). |

Los cuatro proyectos se ejecutan con `dotnet test` y están en verde (ver `progress.md`
para el resultado real de la última ejecución, no inventado). Ninguna prueba invoca al
`yt-dlp.exe` real de `C:\Temp\SUBS` ni toca la red — `YtDlpProcessRunnerTests` usa
`cmd.exe` (siempre presente en Windows) para probar el manejo genérico de procesos, no
nada específico de yt-dlp.

### Verificación manual contra YouTube real (no automatizada, hecha una vez en esta fase)

Antes de dar por cerrada la Fase 4 se levantó la Api real (con el `yt-dlp.exe` real de
`C:\Temp\SUBS`) y se probó contra un video real de la propia especificación
(`pWi0b9w7-VY`) y contra un ID inexistente. Esto no sustituye a las pruebas
automatizadas — las encontró útiles precisamente porque reveló dos problemas que
ningún test unitario con datos inventados por mí mismo podía haber encontrado, porque
el dato inventado no reproducía la forma real del problema:

1. **La deduplicación de `TranscriptNormalizer` no cubría el solapamiento real de
   YouTube.** Mis fixtures asumían que un cue "crece" conteniendo por completo al
   anterior como prefijo; los subtítulos automáticos reales de YouTube usan una
   ventana deslizante de líneas, donde el cue siguiente repite solo la *cola* del
   anterior, no su totalidad. El texto real tenía casi el doble de palabras de las que
   debía por esta duplicación. Corregido con un algoritmo de solapamiento por
   sufijo/prefijo de palabras (ver `docs/subtitle-processing.md`) y una prueba de
   regresión (`Normalize_RemovesDuplication_FromRealYouTubeSlidingWindowOverlap`) que
   reproduce exactamente el fragmento real que falló.
2. **`YtDlpErrorMapper` no reconocía la redacción real de "video no disponible".**
   Había asumido el texto "Video unavailable"; yt-dlp realmente imprime "This video is
   unavailable" para un ID inexistente, que no es una subcadena de lo que yo había
   escrito. Corregido añadiendo la frase real a la lista de marcadores, con su propia
   prueba (`YtDlpErrorMapperTests`).

Ambos hallazgos están reflejados permanentemente como pruebas automatizadas; la
verificación manual en sí no se repite en cada build.

## Cobertura Angular (Fase 5, 53 pruebas con Karma/Jasmine)

| Archivo | Qué cubre |
|---|---|
| `youtube-url.validator.spec.ts` | Espejo de los casos de `Domain`'s `YouTubeUrl.Parse`: hosts permitidos, `watch`/`shorts`/`youtu.be`, IDs de 11 caracteres, rechazo de hosts no permitidos (incluida la URL-en-query-string que intenta falsear `youtube.com` como host). |
| `transcript-api.service.spec.ts` | Único lugar con `HttpClient` real (vía `HttpTestingController`): verbo, URL y payload de las dos llamadas, y que el cuerpo `ProblemDetails` de un error HTTP llega intacto al caller. |
| `api-error.util.spec.ts` | Extracción de `ApiProblemDetails` desde un `HttpErrorResponse`, y los casos sin cuerpo útil. |
| `transcript-store.spec.ts` | Las dos máquinas de estado (`idle→loading→success/error`) con `TranscriptApiService` mockeado (`jasmine.createSpyObj`), incluido el fallback a mensaje genérico cuando el error no trae `ProblemDetails`, y los `reset*`. |
| `transcript-form.spec.ts` | Formulario reactivo: requerido, URL no-YouTube rechazada, validación debounced de `videoUrlValidated`; selección de idioma por defecto — español colapsado cuando está disponible, revelar "ver opciones en otros idiomas" con inglés primero, fallback directo al selector (inglés primero) cuando no hay español, reseteo del checkbox ante una lista de pistas nueva, preservación de la selección del usuario si sigue vigente; que `onSubmit` no emite si el formulario es inválido o `isSubmitting` es `true`. |
| `transcript-result.spec.ts` | Render de metadatos y transcripción, título por defecto sin `title`, y el flujo de `copyTranscript()` (éxito y fallo de `navigator.clipboard`, con el mensaje de feedback y su expiración a los 2.5s). |
| `transcript-status.spec.ts` | Los cuatro estados (`idle`/`success` sin render, `loading` con el indicador, `error` con el título mapeado por `TranscriptFailureReason` o el genérico). |

Se ejecutan con `ng test --watch=false --browsers=ChromeHeadless`; no dependen de
Internet ni de un backend real (el único `HttpClient` real va contra
`HttpTestingController`, nunca contra la red).

## E2E (Fase 6)

Se evaluará un flujo E2E mínimo (Playwright o Cypress) sobre el camino feliz una vez
exista el backend completo; no se implementa antes por no tener nada real que
atravesar.
