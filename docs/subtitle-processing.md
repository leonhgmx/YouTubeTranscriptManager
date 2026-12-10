# Procesamiento de subtítulos

## Domain (implementado, Fase 2)

- **`SubtitleTrackSelectionPolicy.Select`**: dado el listado de pistas disponibles y el
  idioma solicitado, devuelve la pista manual en ese idioma si existe; si no, la
  automática en ese idioma; si el idioma no está en ninguna pista, falla con
  `LanguageNotAvailable`; si no hay pistas en absoluto, falla con `NoTracksAvailable`.
- **`TranscriptContent.Create`**: construye el texto final y calcula `WordCount`
  dividiendo por espacios en blanco; rechaza texto vacío o solo-whitespace como regla
  de invariante (nunca una "transcripción exitosa" vacía).

## Infrastructure (implementado, Fase 3)

### `VttSubtitleParser : ISubtitleParser`

Convierte un archivo WEBVTT crudo en `IReadOnlyList<SubtitleCue>`:

- Ignora la cabecera `WEBVTT` y los bloques `NOTE`/`STYLE`/`REGION`.
- Reconoce tanto cues con identificador (línea antes de la marca de tiempo, numérica o
  no) como cues sin él.
- Parsea líneas de tiempo `[HH:]MM:SS.mmm --> [HH:]MM:SS.mmm` (las horas son
  opcionales, como en los VTT reales de YouTube).
- Elimina cualquier etiqueta `<...>` en línea — tanto las de formato (`<c>`, `<b>`)
  como las de temporización por palabra que usan los subtítulos automáticos
  (`<00:00:01.440>`) — con una única expresión regular, sin tratarlas como casos
  especiales distintos.
- Decodifica entidades HTML (`&amp;`, `&lt;`, etc.) vía `WebUtility.HtmlDecode`.
- Conserva acentos, signos de puntuación y palabras repetidas legítimas; probado con
  el fixture `unicode.vtt`.

Probado contra fixtures reales en `tests/.../Fixtures/*.vtt` (manual simple, con
etiquetas de formato, vacío, Unicode) — ver `VttSubtitleParserTests`.

### `TranscriptNormalizer : ITranscriptNormalizer`

Los subtítulos automáticos de YouTube repiten palabras en cues consecutivos que se
solapan en el tiempo, pero **no solo** mediante el patrón simple de "el cue crece
conteniendo por completo al anterior" (cue N = "hola", cue N+1 = "hola como estas").
Al probar contra un video real (ver `docs/testing-strategy.md`, sección de
verificación manual) apareció el patrón que de hecho usa YouTube: una ventana
deslizante de líneas, donde el cue siguiente repite solo la *cola* del anterior como
su propio inicio, no el cue anterior completo — por ejemplo, cue N termina en "...un
poco macro y ya vamos aterrizando." y cue N+1 empieza con "poco macro y ya vamos
aterrizando. Mi background...". Un algoritmo que solo buscara "¿el actual empieza con
el anterior completo?" no detecta este solapamiento parcial y deja el texto
duplicado — como ocurrió en la primera versión de este componente.

`ExtractNewPart` resuelve ambos casos con un único algoritmo: tokeniza el cue anterior
y el actual en palabras, busca la **mayor** cantidad de palabras `k` tal que las
últimas `k` palabras del anterior coincidan con las primeras `k` del actual (probando
de mayor a menor para no quedarse con una coincidencia corta y casual), y conserva
solo las palabras del cue actual que quedan después de ese solapamiento. Casos
particulares que ya quedan cubiertos por esta misma regla, sin código especial:
duplicado exacto (`k` = longitud total → nada nuevo), cue que se "encogió" a un
subconjunto ya emitido (`k` = longitud del actual → nada nuevo), y el patrón de
crecimiento simple original. Cuando `k = 0` (sin solapamiento), el texto se trata como
genuinamente nuevo — esto es lo que preserva palabras o frases legítimamente repetidas
que no son resultado de este efecto de scroll (regla de la especificación: "no
eliminar palabras repetidas legítimas").

Los fragmentos resultantes se unen con un espacio, salvo que el salto de tiempo entre
el fin de un cue y el inicio del siguiente supere `ParagraphGapThreshold` (2 segundos),
en cuyo caso se inserta un salto de párrafo (`\n\n`). El resultado final pasa siempre
por `TranscriptContent.Create` (Domain), que es quien impone la regla de "nunca vacío".

**Limitación conocida, documentada en vez de ocultada**: el algoritmo detecta
solapamiento por coincidencia de palabras consecutivas (sufijo del anterior = prefijo
del actual), no un diff genérico de secuencias con reordenamiento. Una duplicación con
palabras reordenadas no se detectaría. No se ha encontrado ese caso en la práctica — ni
en el patrón de crecimiento simple ni en el de ventana deslizante real de YouTube — y
añadir un algoritmo de diff completo sin un caso real que lo justifique sería
ingeniería especulativa (YAGNI).

Probado en `TranscriptNormalizerTests`: unión simple, deduplicación de captions que
crecen, el solapamiento real de ventana deslizante (reproduce el fragmento exacto que
falló contra el video real), duplicado exacto, conservación de palabras repetidas
legítimas en cues distintos, salto de párrafo por pausa larga, y los dos casos de fallo (sin cues / cues
en blanco → `Result` fallido, nunca un `TranscriptContent` vacío).

### Obtención del contenido real (`YtDlpSubtitleProvider`)

No se usa la URL de descarga que `yt-dlp --dump-json` incluye en su JSON (eso
implicaría que el backend hable HTTP directamente con los servidores de subtítulos de
YouTube, reimplementando algo que yt-dlp ya resuelve de forma fiable). En su lugar,
`GetTrackContentAsync` invoca a `yt-dlp` una segunda vez con
`--write-sub`/`--write-auto-sub --sub-langs {idioma} --sub-format vtt --skip-download`
apuntando a un directorio temporal único por solicitud (`Guid.NewGuid()`), lee el
archivo `.vtt` producido, y borra ese directorio en un `finally` — incluso si algo
falla a mitad de camino.

### `YtDlpOutputMapper` (puro, sin proceso ni I/O)

Interpreta el JSON de `yt-dlp --dump-json` en los tipos de Application/Domain. Las
claves de idioma que no superan la validación estricta de `LanguageCode` (por ejemplo
`live_chat` o `en-orig`, que yt-dlp reporta junto a los idiomas reales) se descartan
automáticamente, sin necesidad de una lista de exclusión explícita — es el mismo VO de
Domain haciendo su trabajo de validación, reutilizado aquí. Probado con un JSON
realista en `YtDlpOutputMapperTests`.
