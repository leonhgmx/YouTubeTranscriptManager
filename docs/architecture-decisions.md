# Decisiones de arquitectura (ADR)

Formato: Contexto → Decisión → Consecuencias. Solo se registran decisiones con
alternativas reales; no se documentan elecciones triviales.

---

## ADR-001: `TargetFramework=net10.0` con el SDK 11.0 (RC) instalado

**Contexto.** El entorno de desarrollo solo tiene instalado el SDK de .NET
`11.0.100-rc.3`; no hay un SDK de .NET 10 standalone. Sin embargo, los runtimes
`Microsoft.NETCore.App 10.0.14` y `Microsoft.AspNetCore.App 10.0.14` sí están
instalados. La especificación del proyecto exige .NET 10.

**Decisión.** Fijar `net10.0` como TFM de todos los proyectos. El SDK 11 (RC) es capaz
de restaurar los targeting packs de `net10.0` vía NuGet y compilar contra ellos; al
ejecutar, el runtime 10.0.14 ya presente en la máquina es el que efectivamente carga.
No se instala nada adicional ni se pide al usuario que lo haga.

**Consecuencias.** El build muestra el mensaje informativo `NETSDK1057` (SDK en
preview) en cada compilación; es inofensivo y no afecta al TFM de salida. Si más
adelante se instala el SDK de .NET 10 GA, no hace falta ningún cambio de código: basta
con que ese SDK (o uno posterior) esté presente. No se añadió `global.json` para no
atar el repositorio a una versión de SDK en RC.

---

## ADR-002: Angular 20 pinneado vía `npx`, no vía la CLI global

**Contexto.** La CLI global instalada es Angular 21.2.12, pero la especificación exige
Angular 20 explícitamente como parte del ejercicio.

**Decisión.** Al llegar a la Fase 5 (frontend), el proyecto se genera con
`npx -p @angular/cli@20 ng new ...`, ignorando la versión global instalada.

**Consecuencias.** El `package.json` resultante queda fijado a la familia de paquetes
`@angular/*@20.x`, reproducible en cualquier máquina sin depender de qué CLI global
tenga instalada.

---

## ADR-003: `Result<T>` en vez de excepciones para outcomes de negocio esperados

**Contexto.** "Sin subtítulos" o "idioma no disponible" son resultados normales del
dominio del problema, no errores de programación. Modelarlos como excepciones
obligaría a quien llama a usar `try/catch` para flujo de control normal, además de
tener coste de rendimiento innecesario y de acoplar el control de flujo a la pila de
llamadas.

**Decisión.** Dos niveles de `Result`, con responsabilidades distintas:

- `Domain.Common.Result<T>`: para parsing/validación de Value Objects
  (`VideoId.Create`, `YouTubeUrl.Parse`, `LanguageCode.Create`, `TranscriptContent.Create`).
  Error = `string` libre, porque en este nivel el único consumidor es quien construyó
  el VO y solo necesita un mensaje.
- `Application.Common.UseCaseResult<T>`: para el resultado de un caso de uso completo.
  Error = `TranscriptFailureReason` (enum cerrado) + mensaje seguro para el usuario,
  porque aquí el consumidor (la futura Api) necesita *discriminar* el motivo para
  elegir un código HTTP, no solo mostrar un texto.

Las excepciones se reservan para lo que de verdad es excepcional: que el proceso
externo falle, que se agote el tiempo, o un bug. Esas excepciones (`VideoUnavailableException`,
`ExternalProviderException`, `ExternalProviderTimeoutException`) se definen en
Application porque son parte del contrato de los puertos (qué puede lanzar una
implementación de `IVideoMetadataProvider`/`ISubtitleProvider`), y el caso de uso las
atrapa y las traduce a un `UseCaseResult` fallido — nunca se propagan sin traducir
hacia la Api. `OperationCanceledException` es la única excepción que se deja propagar
intacta: cancelar una request no es un "resultado de negocio fallido", es la request
dejando de existir.

**Consecuencias.** Ningún `try/catch` disperso por la capa Api para decidir el código
HTTP: `TranscriptFailureReason` se mapea 1:1. Las pruebas de los casos de uso no
necesitan `Assert.Throws` para los caminos de negocio, solo para cancelación.

---

## ADR-004: `SubtitleTrackSelectionPolicy` como Domain Service estático, sin interfaz

**Contexto.** La prioridad "manual > automático" y el fallback de idioma son reglas de
negocio puras: mismas entradas, misma salida, sin I/O. No hay ningún motivo por el que
esta lógica necesitara sustituirse por otra implementación en tiempo de ejecución.

**Decisión.** Implementarla como clase estática en `Domain.Subtitles`, sin interfaz.
Introducir una interfaz (`ISubtitleTrackSelectionPolicy`) solo para poder "mockearla"
en los tests de `GetTranscriptUseCase` sería una abstracción sin valor: es más simple y
más rápido probarla directamente con objetos en memoria (que es justo lo que hacen sus
propios tests) y dejar que el caso de uso la llame igual que llamaría a `Math.Max`.

**Consecuencias.** Un acoplamiento estático entre `Application` y este método de
`Domain`, aceptable porque Application ya depende de Domain por regla de arquitectura,
y porque no hay un segundo algoritmo de selección previsto.

---

## ADR-005: Puerto para transcripción por voz (Whisper) definido pero no implementado

**Contexto.** La especificación pide dejar preparada la extensión futura a un motor de
reconocimiento de voz para videos sin subtítulos recuperables, pero prohíbe
implementarlo en la v1.

**Decisión.** Se define `ISpeechTranscriptionEngine` en `Application.Abstractions` sin
ninguna clase que la implemente ni la registre en DI. Ningún caso de uso la invoca
todavía.

**Consecuencias.** El punto de extensión queda documentado en el código y no en una
nota aparte que pueda desactualizarse. No hay métodos vacíos ni TODOs: la interfaz en
sí es la "implementación" de este ADR, y no se declara terminada ninguna funcionalidad
que dependa de ella.

---

## ADR-006: Sin colas, Redis ni jobs asíncronos en la v1

**Contexto.** La sección 6.1 de la especificación pide evaluar, no asumir, si conviene
procesamiento asíncrono.

**Decisión.** La operación completa (metadata + selección + descarga de un archivo de
subtítulos + normalización de texto) toma, en la práctica, segundos — no hay descarga
de video ni transcodificación. Un único endpoint síncrono (`POST /api/v1/transcripts`)
es la solución más simple que cumple la experiencia de usuario pedida ("pegar URL,
iniciar, recibir transcripción").

**Consecuencias.** Si en el futuro aparecen videos cuyo procesamiento tarde minutos (por
ejemplo, al añadir el motor de Whisper del ADR-005, que sí implica transcodificar y
transcribir audio), esta decisión debe revisarse: en ese punto, un patrón
Pending/Processing/Completed/Failed con un identificador de trabajo sería la
alternativa correcta. No se introduce preventivamente porque hoy no hay un problema de
latencia que resolver, y añadirlo sin esa necesidad sería infraestructura especulativa
(YAGNI).

---

## ADR-007: Un único `YtDlpVideoCatalog` compartido entre `IVideoMetadataProvider` e `ISubtitleProvider`

**Contexto.** `yt-dlp --dump-json` devuelve en una sola llamada tanto el título del
video como el listado completo de subtítulos manuales y automáticos. `Application`
expone esa información a través de dos puertos distintos (`IVideoMetadataProvider` e
`ISubtitleProvider.GetAvailableTracksAsync`), y `GetTranscriptUseCase` llama a ambos en
cada solicitud. Implementarlos de forma totalmente independiente invocaría `yt-dlp`
dos veces por cada transcripción solicitada — el doble de procesos externos, que son
el recurso más caro y más limitado (vía `MaxConcurrentProcesses`) de todo el sistema.

**Decisión.** `YtDlpVideoCatalog` memoiza, por `VideoId`, la `Task` de la única
llamada a `yt-dlp --dump-json`; `YtDlpVideoMetadataProvider` y `YtDlpSubtitleProvider`
reciben este catálogo por constructor y lo consultan en vez de invocar al runner
directamente. Se registra `Scoped` (una solicitud HTTP = una caché), nunca
`Singleton`, para no retener en memoria resultados de videos de solicitudes previas.

**Consecuencias.** `Application` no sabe ni le importa que ambos puertos comparten una
sola llamada subyacente — sigue viendo dos interfaces independientes, tal como las
definió. Si en el futuro alguna implementación alternativa (no yt-dlp) no pudiera
compartir ese trabajo, podría simplemente no hacerlo: nada en los puertos obliga a
este compartimiento, es un detalle de esta implementación concreta.

---

## ADR-008: Validación de Options al resolverse, no mediante `ValidateOnStart()`

**Contexto.** El patrón habitual para "fallar rápido" con Options Pattern en ASP.NET
Core es `services.AddOptions<T>().ValidateOnStart()`, pero ese método requiere que el
host dispare la validación como parte de un `IHostedService` (vía el paquete
`Microsoft.Extensions.Hosting`), una dependencia que `Infrastructure` no necesita para
nada más.

**Decisión.** `Infrastructure` solo registra `IValidateOptions<YtDlpOptions>`; la
validación ocurre automáticamente la primera vez que algo resuelve
`IOptions<YtDlpOptions>.Value` (lanza `OptionsValidationException` si falla). La
Fase 4 (Api) es responsable de forzar esa primera resolución explícitamente en
`Program.cs` antes de aceptar tráfico
(`app.Services.GetRequiredService<IOptions<YtDlpOptions>>().Value`), para que un
ejecutable de `yt-dlp` mal configurado falle al iniciar la aplicación y no en la
primera solicitud de un usuario real.

**Consecuencias.** `Infrastructure` no gana una dependencia de
`Microsoft.Extensions.Hosting` que no usaría para nada más. El costo es que la Fase 4
debe acordarse de hacer esa resolución explícita — queda documentado aquí y en
`progress.md` como pendiente de esa fase, no como algo ya garantizado por el framework.

---

## ADR-009: Swashbuckle.AspNetCore en vez del `AddOpenApi()` nativo

**Contexto.** La plantilla `dotnet new webapi` de este SDK ya trae el soporte nativo
de .NET (`Microsoft.AspNetCore.OpenApi`, `AddOpenApi()`/`MapOpenApi()`), que genera el
documento OpenAPI pero no una interfaz interactiva. La especificación pide
explícitamente "Swagger / OpenAPI", y Swagger UI es lo que la mayoría de quien lea esa
frase espera poder abrir en el navegador.

**Decisión.** Se reemplazó el paquete nativo por `Swashbuckle.AspNetCore`
(`AddSwaggerGen`/`UseSwagger`/`UseSwaggerUI`), que sí expone una UI navegable en
`/swagger` en Development.

**Consecuencias.** Una dependencia de NuGet más (justificada: es la que da la
experiencia que pide la especificación), en vez de solo lo que ya trae el SDK. El
documento OpenAPI subyacente es equivalente en ambos casos.
