[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | **Español** | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  Una pequeña utilidad moderna para Windows que <b>fuerza</b> el apagado, el reinicio, el cierre de sesión o la suspensión — a una hora fija o tras un tiempo.<br>Ventana de cuenta atrás, acciones periódicas, cierre de sesión por inactividad, línea de comandos, 10 idiomas y un salvapantallas «lluvia digital».
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ Descargar</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">Todas las versiones</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 Ayuda (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## Funciones

- **Acción:** apagar, reiniciar, cerrar sesión o suspender.
- **Modo:**
  - *A una hora*: una hora concreta. Si hoy ya ha pasado, la acción se ejecuta mañana.
  - *Tras un tiempo*: horas y minutos (hasta 99 h 59 min).
- **Selección rápida:** 15 min, 30 min, 1 h, 2 h.
- **Ventana de cuenta atrás:** una pequeña ventana siempre visible en la esquina inferior derecha. Muestra el tiempo restante y una barra de progreso, y se vuelve roja en el último minuto. Se puede arrastrar. Alt+F4 no la cierra; solo se puede cancelar con *Cancelar* y una confirmación.
- **Salvapantallas «lluvia digital»:** durante la cuenta atrás, un efecto a pantalla completa de caracteres que caen, con el tiempo restante en el centro. Se inicia con el botón de pantalla de la ventana de cuenta atrás o automáticamente tras N minutos de inactividad si la opción está activada en la ventana principal. El botón ✕ del recuadro o la tecla Esc vuelve al escritorio (mover el ratón solo muestra el puntero); la cuenta atrás continúa. Con N = 0 se inicia en cuanto empieza la cuenta atrás.
- **10 idiomas:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Tema oscuro, esquinas redondeadas (Windows 11) y compatibilidad con pantallas de alta resolución (DPI).

> ⚠️ Apagar, reiniciar y cerrar sesión cierran las aplicaciones **sin guardar** (`/f`). La suspensión las mantiene abiertas.

## Capturas de pantalla

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="Suspensión tras un tiempo"><br><sub>Suspensión tras un tiempo</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="Automatización"><br><sub>Automatización</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="Cuenta atrás"><br><sub>Cuenta atrás</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="Último minuto"><br><sub>Último minuto</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="Salvapantallas «lluvia digital»"><br><sub>Salvapantallas «lluvia digital»</sub></td>
  </tr>
</table>

## Idioma

De forma predeterminada, la aplicación usa el idioma de Windows (inglés si no es compatible). Con el botón 🌐 de la esquina superior derecha se puede elegir un idioma de la lista. La elección se guarda en `HKCU\Software\WinClose` (valor `Language`). *Idioma del sistema* la elimina.

Para una sola ejecución también se puede forzar el idioma desde la línea de comandos:

```sh
WinClose.exe --lang es
```

## Automatización

El botón **Automatización** en la parte inferior de la ventana principal (o `WinClose.exe --automation`) abre una ventana con:

- **Acciones periódicas** – apagar, reiniciar, cerrar sesión o suspender a una hora fija en los días elegidos, con una cuenta atrás de aviso 1–60 minutos antes (aún se puede cancelar ese día).
- **Cerrar sesión por inactividad** – tras N minutos sin ratón ni teclado aparece una cuenta atrás; cualquier actividad la cancela automáticamente.

Mientras la automatización está activa, WinClose se ejecuta en el área de notificación y se inicia con Windows (`HKCU\...\Run`, sin permisos de administrador). Al desactivarlo todo se quitan el icono y la entrada de inicio. Una acción periódica perdida (equipo apagado, nadie con sesión iniciada) se omite ese día.

## Línea de comandos

```sh
WinClose.exe [action] [time] [options]
```

| Parámetro | Descripción |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Acción |
| `--at HH:mm` | A una hora (mañana si ya ha pasado) |
| `--in <duration>` | Tras un tiempo: `90` (minutos), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | La hora también se puede indicar sin opción: un valor con `:` es una hora, cualquier otro es un retardo |
| `--no-window` | Programar y salir sin la ventana de cuenta atrás (solo apagado / reinicio) |
| `--cancel` \| `-a` | Cancelar un apagado / reinicio programado |
| `--lang <code>` | Idioma para esta ejecución: `en pl de fr es it pt ru zh ja` |
| `--automation` | Abrir la ventana de automatización |
| `--background` | Ejecutar el agente de automatización en el área de notificación (se añade al inicio automáticamente) |
| `--help` \| `-h` \| `/?` | Mostrar la ayuda |

Con una acción y una hora, la cuenta atrás empieza de inmediato. Con solo uno de los dos, se abre la ventana de ajustes ya rellenada. Si se ejecuta desde `cmd` / PowerShell, los mensajes aparecen en la consola; si no, en un cuadro de mensaje. Códigos de salida: `0` OK, `1` error de `shutdown.exe`, `2` parámetros no válidos. La ayuda y los mensajes de consola están en inglés.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Cómo funciona

La aplicación usa la herramienta `shutdown.exe` incluida en Windows:

| Acción            | Comando                            | Quién la ejecuta                 |
|-------------------|------------------------------------|----------------------------------|
| Apagado           | `shutdown /s /f /t <seg> /d p:0:0` | Windows (programado al instante) |
| Reinicio          | `shutdown /r /f /t <seg> /d p:0:0` | Windows (programado al instante) |
| Cierre de sesión  | `shutdown /l /f`                   | WinClose, al acabar el tiempo    |
| Suspensión        | `SetSuspendState` (powrprof.dll)   | WinClose, al acabar el tiempo    |
| Cancelación       | `shutdown /a`                      | —                                |

- El apagado y el reinicio los programa el propio Windows, así que se producen aunque WinClose se cierre. Si el sistema sigue funcionando 15 s después de la hora, la aplicación vuelve a forzar la acción.
- `shutdown /l` no admite retardo, por lo que el cierre de sesión lo realiza WinClose. WinClose debe seguir abierto hasta que termine la cuenta atrás.
- La suspensión también la realiza WinClose (`shutdown.exe` no puede suspender el equipo). Las aplicaciones siguen abiertas; al reanudar, WinClose vuelve a la ventana principal.

## Descarga

Las versiones listas para usar están en [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` requiere .NET 10 Desktop Runtime, `…-self-contained.zip` funciona sin instalar .NET. GitHub Actions crea automáticamente una nueva versión (1.0.N) con cada push a `master`.

## Requisitos

- Windows 10 / 11
- [SDK de .NET 10](https://dotnet.microsoft.com/download)

## Compilar y ejecutar

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

o directamente:

```sh
dotnet run --project src/WinClose -c Release
```

## Estructura del proyecto

| Archivo              | Contenido                                                          |
|----------------------|--------------------------------------------------------------------|
| `src/WinClose/Program.cs`         | Punto de entrada, elección del idioma                              |
| `src/WinClose/MainForm.cs`        | Ventana de ajustes: acción, modo, hora, resumen, menú de idioma    |
| `src/WinClose/CountdownForm.cs`   | Ventana de cuenta atrás en la esquina de la pantalla               |
| `src/WinClose/DigitalRain.cs`     | Salvapantallas a pantalla completa «lluvia digital» |
| `src/WinClose/ShutdownService.cs` | `PowerAction` y contenedor de `shutdown.exe`                       |
| `src/WinClose/Strings.cs`         | Textos de la interfaz en todos los idiomas                         |
| `src/WinClose/Settings.cs`        | Ajustes guardados (registro)                                       |
| `src/WinClose/CommandLine.cs`     | Parámetros de línea de comandos |
| `src/WinClose/Automation.cs`      | Ajustes de automatización, inicio automático, detección de inactividad |
| `src/WinClose/Agent.cs`           | Agente en segundo plano: icono, acciones periódicas, cierre por inactividad |
| `src/WinClose/AutomationForm.cs`  | Ventana de automatización |
| `src/WinClose/ModernControls.cs`  | Controles propios: botón, selector, contador, menú oscuro          |
| `src/WinClose/Theme.cs`           | Colores, fuentes, iconos (Segoe Fluent Icons / MDL2), DWM          |
| `docs/help/`         | Ayuda CHM (inglés): fuentes, capturas, `build.ps1` → `docs/WinClose.chm` (F1 en la app) |
| `tests/WinClose.Tests/` | Pruebas unitarias (xUnit), se ejecutan con `dotnet test` |

## Licencia

[MIT](LICENSE) © 2026 Adam Skowroński
