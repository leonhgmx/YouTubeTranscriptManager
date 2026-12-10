# Seguridad

## Controles ya implementados (Domain)

- **Allowlist estricta de host**: `YouTubeUrl.Parse` compara `uri.Host` por igualdad
  exacta contra `{youtube.com, www.youtube.com, m.youtube.com, youtu.be}` — no por
  `Contains("youtube")`. `https://evil.com/youtube.com/...` y
  `https://www.youtube.com.evil.com/...` se rechazan (ver
  `YouTubeUrlTests.Parse_RejectsInvalidOrDisallowedUrls`). Esto es la defensa contra
  que el backend acabe invocando `yt-dlp` (que sabe hablar con decenas de sitios,
  siendo una herramienta general de descarga) contra un objetivo arbitrario —
  el vector SSRF-ish relevante en este proyecto.
- **Validación de esquema**: solo `http`/`https`; se rechaza `ftp://`, `javascript:`,
  etc.
- **Validación del identificador de video**: `VideoId` exige exactamente 11 caracteres
  del alfabeto `[A-Za-z0-9_-]`, igual que YouTube genera sus IDs. Un ID con espacios,
  barras o secuencias de escape de shell nunca pasa de aquí.

## Controles implementados en Infrastructure (Fase 3)

- **Nunca usar un shell para invocar `yt-dlp`**: `YtDlpProcessRunner` usa
  `ProcessStartInfo.ArgumentList` con `UseShellExecute = false` (nunca concatenación de
  strings), de forma que un `VideoId` o `LanguageCode` ya validados por Domain sean los
  únicos valores dinámicos que llegan al proceso, cada uno como un argumento separado
  — sin posibilidad de inyección de argumentos adicionales. La URL que se le pasa a
  yt-dlp (`YouTubeWatchUrl.For`) se reconstruye siempre a partir de un `VideoId` ya
  validado, nunca a partir del texto crudo que escribió el usuario.
- **No se pasan parámetros de `yt-dlp` definidos por el usuario**: la lista completa de
  argumentos la construyen `YtDlpVideoCatalog`/`YtDlpSubtitleProvider`; no existe
  ninguna ruta por la que un valor llegado del frontend se convierta en un flag de
  yt-dlp.
- **Timeout configurable y terminación del árbol de procesos**:
  `YtDlpProcessRunner.ExecuteAsync` combina el `CancellationToken` del caller con un
  `CancellationTokenSource` de timeout (`YtDlpOptions.TimeoutSeconds`); cualquiera de
  los dos dispara `process.Kill(entireProcessTree: true)`. Probado en
  `YtDlpProcessRunnerTests` (timeout real con un proceso `cmd.exe` de larga duración, y
  cancelación del caller distinguida de un timeout).
- **Límite de procesos concurrentes**: `SemaphoreSlim(YtDlpOptions.MaxConcurrentProcesses)`
  envuelve toda la ejecución en `YtDlpProcessRunner.RunAsync`.
- **Nunca se descarga el video**: todas las invocaciones usan `--skip-download`; solo
  se piden metadatos (`--dump-json`) o subtítulos (`--write-sub`/`--write-auto-sub`).
- **Limpieza de archivos temporales**: `YtDlpSubtitleProvider.GetTrackContentAsync`
  crea un subdirectorio único (`Guid.NewGuid()`) por solicitud dentro de
  `YtDlpOptions.TemporaryDirectory` y lo borra en un `finally`, incluso si yt-dlp falla
  a mitad de camino.
- **Verificación de disponibilidad del ejecutable al iniciar la aplicación**:
  `YtDlpOptionsValidator` (registrado como `IValidateOptions<YtDlpOptions>`) comprueba
  que `ExecutablePath` exista; ver ADR-008 para por qué esto se dispara al resolver
  `IOptions<YtDlpOptions>` y qué debe hacer la Fase 4 para que ocurra en el arranque y
  no en la primera solicitud.

## Controles implementados en la Api (Fase 4)

- **CORS explícito**: `Cors:AllowedOrigins` en configuración, nunca `*`. Probado en
  `CorsTests` (origen permitido recibe el header, uno no permitido no lo recibe).
- **Manejo global de excepciones** (`GlobalExceptionHandler : IExceptionHandler`): todo
  lo que escape sin pasar por un `UseCaseResult` responde 500 genérico; el mensaje real
  de la excepción solo va al log (`ILogger`), nunca a la respuesta. Los fallos de
  negocio esperados (`TranscriptFailureReason`) ya llegan aquí como mensajes seguros
  construidos por Application (ADR-003) — este middleware es la red de seguridad para
  lo inesperado, no la vía principal de manejo de errores.
- **Rate limiting**: `FixedWindowLimiter` (20 solicitudes/minuto, 429 en exceso) sobre
  `TranscriptsController`, dado que cada solicitud puede disparar hasta dos procesos
  externos (metadata + contenido de subtítulos).
- **Verificación de configuración al arrancar**: `Program.cs` fuerza la resolución de
  `IOptions<YtDlpOptions>` antes de `app.Run()` (ADR-008), deteniendo el arranque si el
  ejecutable configurado no existe.

## Pendiente (no implementado; evaluar si se vuelve necesario)

- **Límite explícito de tamaño de respuesta** para transcripciones extremadamente
  largas. No se ha añadido en la v1 porque ningún video probado hasta ahora ha
  producido una respuesta de tamaño problemático; se documenta aquí para no olvidarlo
  si aparece un caso real.

## Explícitamente fuera de alcance

- No se intenta eludir restricciones de acceso, autenticación o DRM de YouTube.
- No se descarga ni procesa audio/video sin que el usuario lo autorice explícitamente
  (relevante si en el futuro se activa el motor Whisper del ADR-005).
- No se registran (`ILogger`) transcripciones completas; los logs de los casos de uso
  solo incluyen el `VideoId` y la naturaleza del error, nunca el contenido del
  subtítulo.
