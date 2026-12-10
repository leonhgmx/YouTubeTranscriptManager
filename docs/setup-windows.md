# Configuración en Windows 11

## Requisitos verificados en este entorno

| Herramienta | Versión detectada | Nota |
|---|---|---|
| .NET SDK | `11.0.100-rc.3.26522.148` | Ver ADR-001: compila y ejecuta `net10.0` sin instalar nada adicional porque el runtime 10.0.14 ya está presente. |
| Node.js | `24.15.0` | |
| npm | `11.12.1` | |
| Angular CLI (global) | `21.2.12` | No se usa directamente para generar el proyecto — ver ADR-002. |
| Git | `2.53.0` | |
| yt-dlp | `2026.12.06`, en `C:\Temp\SUBS\yt-dlp.exe` | Ruta usada como ejemplo por la propia especificación del proyecto. |

## Compilar y probar lo que existe hoy (Domain + Application)

Desde la raíz del repositorio:

```powershell
dotnet build YouTubeTranscriptManager.sln
dotnet test
```

Ambos deben terminar en verde (0 errores, 0 fallos). Si `dotnet test` no encuentra el
SDK, confirmar con `dotnet --list-sdks` que sigue apareciendo al menos un SDK capaz de
compilar `net10.0` (cualquier SDK de .NET 10 u 11 instalado sirve).

## yt-dlp

La ruta del ejecutable se lee desde configuración (sección `YtDlp`) mediante Options
Pattern (`YouTubeTranscriptManager.Infrastructure.Configuration.YtDlpOptions`, ver
`docs/architecture-decisions.md` ADR-008 y la sección 5 de la especificación), nunca
desde el código fuente. La Fase 4 (Api) añadirá un `appsettings.Development.json` con
la sección `YtDlp`; en este entorno, el valor a usar en desarrollo es:

```json
{
  "YtDlp": {
    "ExecutablePath": "C:\\Temp\\SUBS\\yt-dlp.exe"
  }
}
```

`appsettings.Development.json` no se versiona con rutas de otras máquinas; cada
desarrollador ajusta su propia copia local.

## Pendiente de documentar (cuando existan esas fases)

- Ejecución del backend (`dotnet run` sobre `Api`).
- Ejecución del frontend (`npm start` en `frontend/youtube-transcript-manager-ui`).
- Scripts de `scripts/` para automatizar build + test + run.
