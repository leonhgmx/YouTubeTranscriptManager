# Progreso

## Fase actual

**Fase 5 (Angular) en curso.** El scaffold completo del frontend (servicios, store,
componentes, validador de URL) ya existía de una pasada anterior; en esta pasada se
añadió la cobertura de pruebas que faltaba y se re-verificó el flujo real contra el
backend. Fases 1 (diseño), 2 (Domain + Application), 3 (Infrastructure) y 4 (Api)
completadas en pasadas anteriores — ver más abajo para su resumen.

## Tareas completadas (Fase 5, esta pasada)

- `frontend/youtube-transcript-manager-ui`: el scaffold (Angular 20, Standalone
  Components, Signals) ya estaba hecho — `core/services/transcript-api.service.ts`
  (único punto con `HttpClient`), `core/models/transcript.models.ts` (espejo de los
  DTOs de `Contracts`), `features/transcript/state/transcript-store.ts` (estado como
  Signals, provisto en la página para que arranque limpio en cada visita),
  `features/transcript/utilities/youtube-url.validator.ts` (espejo cliente de
  `YouTubeUrl.Parse`, solo para UX inmediata — el backend sigue siendo la fuente de
  verdad), y los componentes `transcript-form`/`transcript-result`/`transcript-status`
  más `transcript-page` como contenedor.
- Añadidas las pruebas que `docs/testing-strategy.md` dejaba pendientes: 53 pruebas
  Karma/Jasmine (`ng test --watch=false --browsers=ChromeHeadless`, 0 fallos) sobre
  `youtube-url.validator`, `transcript-api.service` (con `HttpTestingController`,
  nunca red real), `api-error.util`, `transcript-store` (con el servicio mockeado vía
  `jasmine.createSpyObj`), `transcript-form`, `transcript-result` y
  `transcript-status`. Detalle de qué cubre cada archivo en
  `docs/testing-strategy.md`.
- `ng build` (producción) y `ng test` verificados en verde en esta misma pasada.

## Cambio de comportamiento: idioma por defecto (esta pasada)

A pedido explícito: `transcript-form` ya no ofrece todas las pistas de una vez.

- Si español (`es`) está entre los idiomas disponibles, se selecciona
  automáticamente y es el único que se pide — el resto de idiomas queda oculto
  detrás de un checkbox "Ver opciones en otros idiomas" (desmarcado por defecto).
- Al marcar ese checkbox aparece un selector con el resto de idiomas, con inglés
  (`en`) primero si está disponible, seguido del resto en el orden que reportó la
  Api.
- Si español no está disponible para ese video, no hay nada que colapsar: se
  muestra directamente ese mismo selector (inglés primero).
- El checkbox vuelve a desmarcarse (y el idioma vuelve a español) cada vez que
  llega una lista de pistas nueva, es decir, cada vez que el usuario pega una URL
  distinta.
- La lista de idiomas mostrada ahora es de códigos únicos (sin distinguir
  manual/automático): esa prioridad ya la resuelve `SubtitleTrackSelectionPolicy`
  en el backend por idioma solicitado, el frontend no decide entre manual y
  automático por su cuenta.
- `transcript-form.ts` expone `defaultLanguage`, `otherLanguages`,
  `showLanguageSelect` y `showOtherLanguages`/`onToggleOtherLanguages`;
  `transcript-form.spec.ts` actualizado con los nuevos casos.

## Verificación en vivo repetida en esta pasada (backend real + frontend real)

Con el `yt-dlp.exe` real de `C:\Temp\SUBS`, se levantó `dotnet run` (puerto 5083) y
`ng serve` (puerto 4200) simultáneamente y se repitió la verificación manual de la
Fase 4 para confirmar que nada se rompió al tocar el frontend:

- `GET .../available-subtitles?videoUrl=...v=pWi0b9w7-VY` → 200, título real, listado
  completo de pistas.
- `POST /api/v1/transcripts` con ese video, `language=es` → 200, `wordCount: 10477`,
  transcripción legible y sin duplicación.
- `GET .../available-subtitles?videoUrl=...v=zzzzzzzzzzz` (inexistente) → 404
  `VideoUnavailable`.
- `GET .../available-subtitles?videoUrl=not-a-url` → 400 `InvalidUrl`.
- `POST /api/v1/transcripts` con body `{}` → 400 con errores de validación por campo.
- Preflight CORS (`OPTIONS` con `Origin: http://localhost:4200`) → 204 con
  `Access-Control-Allow-Origin: http://localhost:4200`, confirmando que el frontend
  real (puerto 4200) puede llamar a la Api sin que el navegador lo bloquee.
- `curl http://localhost:4200/` → sirve `index.html` con `<app-root>` y los bundles de
  Angular, `environment.apiBaseUrl` apuntando al mismo puerto 5083 verificado arriba.

**Pendiente de esta verificación:** el recorrido real por la UI en un navegador
(pegar la URL, ver el selector de idioma poblarse, pulsar "Obtener transcripción",
ver el resultado, copiar al portapapeles) no se hizo en esta pasada porque la
extensión Claude in Chrome no estaba conectada en esta sesión. Lo verificado en su
lugar fue el contrato HTTP completo que el frontend consume, con ambos servidores
reales corriendo a la vez y los puertos/orígenes exactos que usa el frontend. Falta
el clic a clic real en un navegador para cerrar la Fase 5 del todo.

## Tareas completadas (Fase 4)

- Proyectos `src/YouTubeTranscriptManager.Contracts` (DTOs HTTP puros, sin
  dependencias de otras capas) y `src/YouTubeTranscriptManager.Api` (ASP.NET Core Web
  API con controladores), más `tests/YouTubeTranscriptManager.Api.Tests`, añadidos a
  la solución.
- `Contracts`: `TranscriptRequest` (con `[Required]` para una validación de forma
  inmediata, antes de llegar a Domain), `TranscriptResponse`,
  `AvailableSubtitlesResponse`, `SubtitleTrackDto` — exactamente el contrato de
  `docs/api-design.md`.
- `TranscriptsController`: delgado, sin lógica de negocio — `POST /api/v1/transcripts`
  y `GET /api/v1/transcripts/available-subtitles`, ambos solo traducen HTTP ↔ casos de
  uso vía `Mapping/TranscriptMappingExtensions`.
- `ErrorHandling/TranscriptFailureReasonMapper`: único lugar que mapea los siete
  `TranscriptFailureReason` a código HTTP + `ProblemDetails` (con `failureReason` en
  `Extensions`), según la tabla de `docs/api-design.md`.
- `ErrorHandling/GlobalExceptionHandler : IExceptionHandler`: red de seguridad para
  cualquier excepción que no haya pasado por un `UseCaseResult`; responde 500 genérico
  y solo registra el detalle real en el log.
- CORS explícito (`Configuration/CorsSettings`, sección `Cors:AllowedOrigins`), nunca
  `*`.
- Rate limiting (`FixedWindowLimiter`, 20/min, 429 en exceso) sobre
  `TranscriptsController`.
- Swagger/OpenAPI vía Swashbuckle.AspNetCore (ADR-009), disponible en `/swagger` en
  Development.
- `Program.cs` fuerza la resolución de `IOptions<YtDlpOptions>` antes de `app.Run()`
  (ADR-008) para fallar rápido si el ejecutable configurado no existe.
- `appsettings.json`/`appsettings.Development.json` con las secciones `YtDlp` y
  `Cors` (esta última apuntando a `http://localhost:4200` en desarrollo).
- `Api.Tests`: `WebApplicationFactory` real con solo los dos puertos de yt-dlp
  mockeados (`TranscriptsApiFactory`), de forma que el `VttSubtitleParser`/
  `TranscriptNormalizer` reales siguen en la ruta de ejecución de las pruebas.
- Documentación cerrada: `docs/api-design.md` (ya no es borrador), `docs/security.md`
  y `docs/testing-strategy.md` actualizados, ADR-009 nuevo.

## Dos bugs reales encontrados al verificar manualmente contra YouTube (y corregidos)

Antes de cerrar la fase se levantó la Api real contra el `yt-dlp.exe` real de
`C:\Temp\SUBS` y se probó contra el video de ejemplo de la propia especificación
(`pWi0b9w7-VY`) y contra un ID inexistente. Esto encontró dos problemas que las
pruebas unitarias con datos inventados por mí mismo no podían detectar, porque el
dato inventado no reproducía la forma real del problema:

1. **`TranscriptNormalizer` no deduplicaba correctamente los subtítulos automáticos
   reales.** Mi algoritmo original asumía que un cue "crece" conteniendo por completo
   al anterior como prefijo. Los subtítulos automáticos reales de YouTube usan una
   ventana deslizante de líneas: el cue siguiente repite solo la *cola* del anterior,
   no su totalidad. Resultado observado: una transcripción real con ~20.900 palabras
   contadas, de las cuales la mitad eran duplicación. Corregido con un algoritmo
   general de solapamiento por sufijo/prefijo de palabras (ver ADR implícito en
   `docs/subtitle-processing.md`); tras la corrección, la misma transcripción pasó a
   ~10.500 palabras y el texto es legible de principio a fin sin repeticiones. Prueba
   de regresión añadida: `Normalize_RemovesDuplication_FromRealYouTubeSlidingWindowOverlap`.
2. **`YtDlpErrorMapper` no reconocía la redacción real de "video no disponible".**
   Un ID de video inexistente devolvía 502 (`ProviderError`) en vez de 404
   (`VideoUnavailable`), porque yt-dlp imprime "This video is unavailable" y el
   marcador que yo había puesto era "Video unavailable" (sin "is"), que no es
   subcadena del mensaje real. Corregido añadiendo la frase real a la lista de
   marcadores; verificado de nuevo en vivo tras el fix (ahora responde 404 correcto) y
   con una prueba unitaria added a `YtDlpErrorMapperTests`.

Ambos quedaron como pruebas automatizadas permanentes, no solo como una verificación
manual puntual.

## Resultados reales de ejecución (no inventados)

```
dotnet build YouTubeTranscriptManager.sln
  Build succeeded. 0 Warning(s). 0 Error(s).

dotnet test YouTubeTranscriptManager.sln
  YouTubeTranscriptManager.Domain.Tests.dll (net10.0):         Passed - 55/55
  YouTubeTranscriptManager.Application.Tests.dll (net10.0):    Passed - 14/14
  YouTubeTranscriptManager.Infrastructure.Tests.dll (net10.0): Passed - 33/33
  YouTubeTranscriptManager.Api.Tests.dll (net10.0):            Passed -  9/9
  Total: 111/111
```

Verificación manual en vivo (no automatizada, registrada aquí porque es lo que
encontró los dos bugs anteriores):

- `GET .../available-subtitles?videoUrl=https://www.youtube.com/watch?v=pWi0b9w7-VY`
  → 200, título real del video, listado de pistas (ver nota de comportamiento en
  `docs/api-design.md` sobre `automatic_captions` y traducciones).
- `POST /api/v1/transcripts` con ese mismo video, `language=es` → 200, transcripción
  completa, legible, sin duplicación, tras el fix del normalizador.
- `GET .../available-subtitles?videoUrl=...v=zzzzzzzzzzz` (ID inexistente) → 404
  `VideoUnavailable`, tras el fix de `YtDlpErrorMapper`.
- `POST /api/v1/transcripts` con body vacío → 400 con los errores de validación de
  `[Required]` por campo.
- `GET .../available-subtitles?videoUrl=not-a-url` → 400 `InvalidUrl`.

## Decisiones tomadas en esta fase

1. Swashbuckle.AspNetCore en vez del `AddOpenApi()` nativo del SDK, para tener una UI
   de Swagger navegable, no solo el documento OpenAPI crudo (ADR-009).
2. `GetAvailableSubtitlesUseCase` se expone como `GET` independiente bajo el mismo
   recurso `transcripts`, no fusionado con el `POST` — son operaciones con semántica y
   cuerpo de respuesta distintos.
3. El `failureReason` del `ProblemDetails` va en `Extensions` como string plano del
   enum, para que el frontend (Fase 5) pueda ramificar sin parsear la URI de `type`.

## Problemas encontrados

- Ver la sección de bugs reales arriba (normalizador y mapeo de errores).
- Herramientas, no código: al reconstruir con un `dotnet run` previo todavía en
  ejecución, MSBuild falló repetidamente copiando `Infrastructure.dll` porque el
  proceso anterior la tenía bloqueada (`MSB3027`). Hubo que localizar el PID real
  (`netstat`/el PID que imprime el error) y terminarlo con `taskkill` antes de
  reconstruir — `pkill` por nombre de archivo no encontraba el proceso en este
  entorno Windows vía Git Bash.

## Pruebas ejecutadas

`dotnet build` y `dotnet test` sobre toda la solución, 111/111 pruebas en verde, más
la verificación manual en vivo descrita arriba contra YouTube real (no parte del
conjunto automatizado, por diseño — ver `docs/testing-strategy.md`).

## Próximos pasos (para cerrar la Fase 5)

Lo descrito originalmente aquí (scaffold, `core/services`, `features/transcript`,
pruebas de componente/servicio) ya está hecho — ver la sección "Fase 5" al principio
de este archivo. Solo falta:

- El recorrido real en un navegador real (pegar URL → ver idiomas → pedir
  transcripción → ver resultado → copiar) con `dotnet run` y `ng serve` corriendo a
  la vez. No se hizo en la última pasada por no tener la extensión Claude in Chrome
  conectada en esa sesión; lo verificado en su lugar fue el contrato HTTP completo
  (ver sección de verificación en vivo arriba). Queda pendiente repetirlo con acceso
  a un navegador, o que el usuario lo confirme manualmente.
- Fase 6 (E2E con Playwright/Cypress) sigue sin empezar, como estaba previsto.

No se considera cerrada la Fase 5 hasta que ese recorrido real en un navegador se
haga al menos una vez.
