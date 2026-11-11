[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | **Español** | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

Una pequeña aplicación de Windows Forms para programar el apagado, el reinicio o el cierre de sesión **forzados** de Windows a una hora fija o tras un tiempo.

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

> ⚠️ Las aplicaciones abiertas se cierran **sin guardar** (`/f`).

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
dotnet run -c Release
```

## Estructura del proyecto

| Archivo              | Contenido                                                          |
|----------------------|--------------------------------------------------------------------|
| `Program.cs`         | Punto de entrada, elección del idioma                              |
| `MainForm.cs`        | Ventana de ajustes: acción, modo, hora, resumen, menú de idioma    |
| `CountdownForm.cs`   | Ventana de cuenta atrás en la esquina de la pantalla               |
| `DigitalRain.cs`     | Salvapantallas a pantalla completa «lluvia digital» |
| `ShutdownService.cs` | `PowerAction` y contenedor de `shutdown.exe`                       |
| `Strings.cs`         | Textos de la interfaz en todos los idiomas                         |
| `Settings.cs`        | Ajustes guardados (registro)                                       |
| `CommandLine.cs`     | Parámetros de línea de comandos |
| `Automation.cs`      | Ajustes de automatización, inicio automático, detección de inactividad |
| `Agent.cs`           | Agente en segundo plano: icono, acciones periódicas, cierre por inactividad |
| `AutomationForm.cs`  | Ventana de automatización |
| `ModernControls.cs`  | Controles propios: botón, selector, contador, menú oscuro          |
| `Theme.cs`           | Colores, fuentes, iconos (Segoe Fluent Icons / MDL2), DWM          |
| `docs/help/`         | Ayuda CHM (inglés): fuentes, capturas, `build.ps1` → `docs/WinClose.chm` (F1 en la app) |
