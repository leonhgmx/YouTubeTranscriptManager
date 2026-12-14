# Handoff: puerto a versión de escritorio

Este documento es para otra sesión de Claude Code, en otra carpeta, que va a crear
una **versión de escritorio** de este proyecto. Resume todo lo relevante de la sesión
anterior (desarrollo del MVP web + intentos de despliegue en AWS) para no tener que
redescubrirlo. No es documentación de usuario final, es contexto de ingeniería.

## Qué es este proyecto

YouTube Transcript Manager: pegás una URL de YouTube, elegís idioma, obtenés la
transcripción en texto plano. Monorepo con backend en .NET 10 (Clean Architecture) y
frontend en Angular 20 (SPA). Repo original:
`https://github.com/leonhgmx/YouTubeTranscriptManager` (rama `main`).

## Por qué pasar a escritorio (motivación clave)

**El backend funciona perfecto en local, pero no se puede desplegar en la nube tal
cual.** YouTube bloquea las peticiones de `yt-dlp` que vienen de IPs de datacenter
(AWS, etc.) con el error `Sign in to confirm you're not a bot`. Se probó en producción
real (AWS Lightsail, contenedor Docker) y el bloqueo es 100% reproducible — todo lo
demás (deploy, health checks, CORS, networking) funcionó bien, solo yt-dlp quedó
bloqueado por YouTube.

**Una app de escritorio resuelve esto de raíz**: corre con la IP residencial del
usuario, exactamente el escenario que YouTube no bloquea (así es como funciona hoy en
`dotnet run` local). No hace falta resolver el tema de cookies/proxy que quedó
pendiente para la versión cloud — para escritorio ese problema no existe.

## Arquitectura actual (a portar o reimplementar)

Clean Architecture, 5 proyectos .NET bajo `src/`:

```
YouTubeTranscriptManager.Domain          — Value Objects, reglas de negocio puras
YouTubeTranscriptManager.Application     — Use Cases, puertos (interfaces), Result<T>
YouTubeTranscriptManager.Infrastructure  — implementación yt-dlp, Options Pattern
YouTubeTranscriptManager.Contracts       — DTOs puros
YouTubeTranscriptManager.Api             — ASP.NET Core Web API, controllers
```

Frontend Angular en `frontend/youtube-transcript-manager-ui/`, standalone components,
signals, Reactive Forms. Flujo de UI: input de URL → debounce 400ms → `GET
/api/v1/transcripts/available-subtitles` → selector de idioma (español por defecto,
checkbox "ver otros idiomas") → submit → `POST /api/v1/transcripts` → resultado con
botón de copiar.

## Especificaciones técnicas del backend

- **.NET 10.0** (`Directory.Build.props` en la raíz). SDK 11.0.x instalado compila y
  ejecuta net10.0 sin instalar nada adicional (ver ADR-001 en
  `docs/architecture-decisions.md`).
- **Sin base de datos. Totalmente stateless.** No hay EF Core, Npgsql, SqlServer,
  nada. Todo el estado vive en el request.
- **Dependencia externa: `yt-dlp` como proceso hijo.** Invocado vía
  `System.Diagnostics.Process` con `ProcessStartInfo.ArgumentList` (nunca shell, nunca
  concatenación de strings — ver `docs/security.md`). Argumentos reales usados:
  `--skip-download --write-sub|--write-auto-sub --sub-langs <lang> --sub-format vtt
  --no-playlist -o <template> <url>`. Con estos argumentos **no hace falta ffmpeg**
  (confirmado: solo pide el formato nativo vtt, nunca convierte ni descarga video).
- **Binario yt-dlp es específico de plataforma.** Hoy en Windows (dev) apunta a
  `C:\Temp\SUBS\yt-dlp.exe` vía config (`YtDlp:ExecutablePath`, nunca hardcodeado en
  código — Options Pattern, `YouTubeTranscriptManager.Infrastructure.Configuration.YtDlpOptions`).
  Para Linux (se probó en el contenedor Docker) se usa el binario `yt-dlp_linux` de
  `https://github.com/yt-dlp/yt-dlp/releases`. **Para un instalador de escritorio
  multiplataforma hay que resolver esto de forma portable**: hoy es un path absoluto
  fijo en `appsettings.Development.json`, que no sirve para un instalador — probablemente
  haya que embeber el binario correcto junto con la app y resolver su ruta en runtime
  relativa al directorio de instalación, no vía config estático.
- **Endpoints** (prefijo `api/v1/transcripts`):
  - `POST /api/v1/transcripts` — body `{videoUrl, language}` → transcripción completa
  - `GET /api/v1/transcripts/available-subtitles?videoUrl=...` — idiomas disponibles
  - `GET /health` — agregado en el último commit, pensado para health checks de
    load balancer; no hace falta en desktop pero no estorba.
- **Config relevante** (`YtDlp` section): `ExecutablePath`, `TemporaryDirectory`
  (default `%TEMP%/YouTubeTranscriptManager`, se limpia después de cada request),
  `TimeoutSeconds` (60), `MaxConcurrentProcesses` (2), `DefaultLanguage`.
- **Rate limiting es GLOBAL, no por IP** — `AddFixedWindowLimiter` sin partición por
  cliente, 20 req/min compartidos entre *todos* los que usan la API. Si el backend se
  embebe en una app de escritorio de un solo usuario esto probablemente ya no tiene
  sentido tal cual (es un control pensado para un servidor multi-usuario) — evaluar si
  conviene sacarlo o dejarlo con un límite más laxo.
- **CORS explícito** (`Cors:AllowedOrigins`, nunca `*`) — si el backend sigue siendo un
  proceso HTTP separado dentro de la app de escritorio (p. ej. sidecar de un Electron),
  esto sigue siendo necesario. Si se embebe todo en un solo proceso sin HTTP de por
  medio, deja de aplicar.
- **Fail-fast de configuración**: `Program.cs` fuerza la resolución de
  `IOptions<YtDlpOptions>` antes de aceptar tráfico — si el ejecutable no existe, la
  app no arranca (ver ADR-008). Mantener este patrón: mejor fallar al abrir la app de
  escritorio que en el primer click del usuario.

## Especificaciones técnicas del frontend

- **Angular 20** (pinneado explícitamente, ver ADR-002 — la CLI global instalada es
  más nueva, se generó con `npx -p @angular/cli@20`).
- Build output: `dist/youtube-transcript-manager-ui/browser/` (ojo, Angular mete un
  subdirectorio `/browser` que no siempre es obvio en logs/herramientas).
- `environment.ts` / `environment.development.ts` definen `apiBaseUrl` — en dev
  apunta a `http://localhost:5083/api/v1` (puerto fijado en
  `Properties/launchSettings.json` del proyecto Api), en producción a `/api/v1`
  (mismo origen, asumía reverse proxy — **para desktop esto hay que revisarlo** según
  cómo termine comunicándose el frontend con el backend embebido).
- Si la versión de escritorio es un Electron/Tauri envolviendo este mismo Angular +
  un backend .NET como proceso sidecar, este `apiBaseUrl` necesita apuntar a
  `http://localhost:<puerto-local>/api/v1` con el puerto elegido para el sidecar.

## Decisiones de arquitectura ya tomadas (resumen, ver `docs/architecture-decisions.md` completo)

- `Result<T>` en vez de excepciones para outcomes de negocio esperados (sin
  subtítulos, idioma no disponible). Excepciones solo para lo verdaderamente
  excepcional (proceso externo falla, timeout).
- Sin colas/Redis/jobs async en v1 — todo es síncrono porque una transcripción tarda
  segundos, no minutos (ver ADR-006; revisar si sigue aplicando en desktop).
- Puerto para transcripción por voz (Whisper) definido (`ISpeechTranscriptionEngine`)
  pero **no implementado** — si desktop lo necesita, el punto de extensión ya existe.
- `YtDlpVideoCatalog` memoiza una sola llamada a `yt-dlp --dump-json` por `VideoId`,
  compartida entre metadata y subtítulos disponibles (evita invocar yt-dlp dos veces
  por request) — mantener este patrón si se reimplementa.

## Seguridad — controles a preservar al portar (ver `docs/security.md` completo)

- **Allowlist estricta de host** en `YouTubeUrl.Parse`: comparación exacta contra
  `{youtube.com, www.youtube.com, m.youtube.com, youtu.be}`, nunca `Contains`. Es la
  defensa contra SSRF (yt-dlp es una herramienta general que habla con decenas de
  sitios).
- **Nunca invocar yt-dlp vía shell** — siempre `ArgumentList`, nunca concatenación de
  strings.
- **Nunca pasar parámetros de yt-dlp definidos por el usuario** — la lista de
  argumentos la arma el código, no hay ruta donde un valor del frontend se convierta
  en un flag de yt-dlp.
- **Nunca se descarga video/audio** — siempre `--skip-download`.
- **No se loguean transcripciones completas** — solo `VideoId` y tipo de error.

## Qué se intentó para la nube (contexto, no bloqueante para desktop)

- **Frontend**: desplegado con éxito en **AWS Amplify Gen 3** (no confundir con Gen 2
  — son CLIs distintas). App existente en la cuenta AWS: `youtubetranscriptmanager`,
  conectada a GitHub, rama `main`, deploy automático en push. URLs:
  producción `https://youtubetranscriptmanager.amplify.app`, preview
  `https://preview-4psf--youtubetranscriptmanager.amplify.app`. Esto sigue activo y
  no se tocó — si la versión web se mantiene en paralelo a la de escritorio, ya está
  funcionando.
- **Backend**: se armó un `Dockerfile` (multi-stage, `.NET 10`, binario `yt-dlp_linux`
  pinneado) y se probó end-to-end en un **AWS Lightsail Container Service**. Funcionó
  en todos los aspectos de infraestructura (deploy, health check, CORS) pero
  **yt-dlp quedó bloqueado por YouTube** (IP de datacenter). El servicio de Lightsail
  se borró para no seguir pagando ($7/mes). El `Dockerfile`/`.dockerignore` quedaron
  commiteados en el repo por si se retoma el intento cloud en paralelo, pero **no son
  relevantes para el puerto a escritorio** (ahí no hay contenedor ni load balancer).
- Importante: **Amplify Gen 3 NO sirve para alojar el backend .NET** — su "backend"
  gestionado es solo Postgres + auth, no cómputo genérico. Esto ya se investigó a
  fondo, no hace falta volver a evaluarlo.

## Entorno de desarrollo local (lo que ya funciona hoy)

```powershell
# Backend (desde la raíz del repo)
cd src/YouTubeTranscriptManager.Api
dotnet run --launch-profile http
# Escucha en http://localhost:5083

# Frontend (en otra terminal)
cd frontend/youtube-transcript-manager-ui
npm install
npm start
# ng serve en http://localhost:4200
```

Prerrequisitos verificados en esta máquina (Windows 11): .NET SDK 11.0.x, Node 24.x,
npm 11.x, yt-dlp.exe en `C:\Temp\SUBS\yt-dlp.exe` (configurado en
`appsettings.Development.json`, no versionado con rutas de otra máquina — cada quien
ajusta su copia local).

## Decisión abierta: qué tecnología de escritorio usar

No se definió todavía. Dado que ya existe Angular 20 + .NET 10 Web API funcionando,
las opciones más directas (sin reescribir desde cero) son:

- **Electron** envolviendo el Angular ya compilado, con el `.NET Api` como proceso
  sidecar local (publicado self-contained, sin requerir que el usuario instale el
  runtime de .NET). Reutiliza el 100% del código actual tal cual.
- **.NET MAUI / WPF + WebView2**: hospedar el Angular compilado en un WebView2 dentro
  de una app .NET nativa, con el backend corriendo in-process (sin HTTP de por medio,
  o con HTTP a localhost). Mantiene todo en el ecosistema .NET.
- **Tauri**: similar a Electron pero con un shell nativo en Rust más liviano; el
  sidecar .NET sigue siendo necesario igual.

Esta decisión queda para la nueva sesión — este documento da el contexto para
tomarla informada, no la prejuzga.

## Qué NO hace falta rehacer

- La lógica de dominio, casos de uso, y la integración con yt-dlp ya están
  resueltas y probadas (hay tests — ver `docs/testing-strategy.md`). Reutilizar, no
  reescribir, salvo que el cambio de plataforma lo obligue (p. ej. resolución de la
  ruta del binario yt-dlp, mencionado arriba).
- La UI de Angular ya cubre el flujo completo y fue probada end-to-end con Playwright
  en esta sesión (URL → idiomas → transcripción → copiar). Reutilizable casi sin
  cambios, salvo el `apiBaseUrl` según cómo se comunique con el backend embebido.
