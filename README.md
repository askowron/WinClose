**English** | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  A small, modern Windows utility that performs a <b>forced</b> shutdown, restart, sign-out or sleep — at a set time or after a delay.<br>Countdown window, recurring automation, idle sign-out, command line, 10 languages and a digital rain screen saver.
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ Download</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">All releases</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 Help (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## Features

- **Action:** shut down, restart, sign out or sleep.
- **Time mode:**
  - *At a time*: a specific clock time. If it has already passed today, the action runs tomorrow.
  - *After a delay*: hours and minutes (up to 99 h 59 min).
- **Quick picks:** 15 min, 30 min, 1 h, 2 h.
- **Countdown window:** a small always-on-top window in the bottom-right corner. It shows the remaining time and a progress bar, and turns red in the last minute. You can drag it. Alt+F4 does not close it; you can only cancel with *Cancel* and a confirmation.
- **Digital rain screen saver:** while the countdown runs, a full-screen falling-characters effect with the remaining time in the middle. Start it with the screen button in the countdown window, or turn on *Digital rain screen saver* in the main window to start it after N minutes of inactivity. Click ✕ in the time box or press Esc to return to the desktop (moving the mouse only shows the pointer); the countdown keeps running. With N = 0 it starts as soon as the countdown begins.
- **10 languages:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Dark theme, rounded corners (Windows 11) and high-DPI support.

> ⚠️ Shutdown, restart and sign-out close open apps **without saving** (`/f`). Sleep keeps them open.

## Screenshots

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="Sleep after a delay"><br><sub>Sleep after a delay</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="Automation"><br><sub>Automation</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="Countdown"><br><sub>Countdown</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="Last minute"><br><sub>Last minute</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="Digital rain screen saver"><br><sub>Digital rain screen saver</sub></td>
  </tr>
</table>

## Language

By default the app uses the Windows display language (English if it is not supported). Use the 🌐 button in the top-right corner to pick a language from the list. The choice is saved in `HKCU\Software\WinClose` (`Language` value). Choosing *System default* removes it.

For a single run you can also force a language from the command line:

```sh
WinClose.exe --lang de
```

## Automation

The **Automation** button at the bottom of the main window (or `WinClose.exe --automation`) opens a window with:

- **Recurring actions** – shut down, restart, sign out or sleep at a set time on selected days of the week, with a countdown warning 1–60 minutes before (it can still be cancelled for that day).
- **Sign out when idle** – after N minutes without mouse/keyboard input a countdown appears; any input cancels it automatically.

While automation is on, WinClose runs in the notification area and starts with Windows (`HKCU\...\Run`, no administrator rights needed). Turning everything off removes the icon and the autostart entry. A recurring action that was missed (computer off, nobody signed in) is skipped for that day.

## Command line

```sh
WinClose.exe [action] [time] [options]
```

| Parameter | Description |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Action |
| `--at HH:mm` | At a clock time (tomorrow if already passed) |
| `--in <duration>` | After a delay: `90` (minutes), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | The time can also be given without an option: a value with `:` is a clock time, anything else is a delay |
| `--no-window` | Schedule and exit without the countdown window (shutdown / restart only) |
| `--cancel` \| `-a` | Cancel a scheduled shutdown / restart |
| `--lang <code>` | Language for this run: `en pl de fr es it pt ru zh ja` |
| `--automation` | Open the Automation window |
| `--background` | Run the automation agent in the notification area (added to autostart automatically) |
| `--install-service` / `--uninstall-service` / `--start-service` / `--stop-service` | Install, remove, start or stop the WinCloseRemote Windows service (administrator; UAC prompt when run from the GUI) |
| `--remote-service` | Run the remote-control host as a service (service entry point) |
| `--remote-host` | Run the remote-control host in the foreground (testing without installing the service) |
| `--pairing-code` | Print the QR pairing payload (JSON) for WinCloseRemote |
| `--rotate-token` | Generate a new pairing token (invalidates previously scanned codes) |
| `--relay <projectId> <apiKey>` / `--relay-off` | Enable/disable the Firebase/Firestore cloud relay (administrator) |
| `--help` \| `-h` \| `/?` | Show help |

With both an action and a time the countdown starts immediately. With only one of them the settings window opens pre-filled. When run from `cmd` / PowerShell, messages are printed to the console; otherwise they appear in a message box. Exit codes: `0` OK, `1` `shutdown.exe` error, `2` invalid arguments.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## How it works

The app uses the built-in `shutdown.exe`:

| Action    | Command                            | Who runs it                    |
|-----------|------------------------------------|--------------------------------|
| Shutdown  | `shutdown /s /f /t <sec> /d p:0:0` | Windows (scheduled right away) |
| Restart   | `shutdown /r /f /t <sec> /d p:0:0` | Windows (scheduled right away) |
| Sign out  | `shutdown /l /f`                   | WinClose, when time is up      |
| Sleep     | `SetSuspendState` (powrprof.dll)   | WinClose, when time is up      |
| Cancel    | `shutdown /a`                      | —                              |

- Shutdown and restart are scheduled by Windows itself, so they happen even if WinClose is closed. If the system is still running 15 s after the deadline, the app forces the action again.
- `shutdown /l` does not support a delay, so sign-out is performed by WinClose itself. WinClose must keep running until the countdown ends.
- Sleep is also performed by WinClose itself (`shutdown.exe` cannot put the computer to sleep). Open apps stay open; after waking, WinClose returns to the main window.

## Remote control (Windows service + WinCloseRemote)

The **Remote control** button in the main window opens a dialog with the service status,
install/start/stop buttons (administrator UAC) and a **QR pairing code**. The companion phone
app [WinCloseRemote](../WinCloseRemote) (React Native/Expo, separate repository) scans the code
and adds this computer (name, LAN address, token) to its list, with **Sleep / Hibernate /
Sign out / Shut down** buttons.

- **LAN:** the service listens on port 8765 (`POST /api/power`, `X-WinClose-Token` header).
  Execution is immediate in the same network; no cloud needed.
- **Cloud relay (on by default, no keys to enter):** the shipped build contains the AppIT
  Firebase project identifiers (`RemoteConfig.BuiltInRelay*`); the service generates its own
  `RelayComputerId` on first start and stores it in `HKLM\Software\WinCloseRemote`. The phone
  writes commands to Firestore, the service polls them every second and executes them right
  away, and a Cloud Function sends an **FCM** confirmation to the phone. FCM itself cannot
  deliver messages to a Windows desktop app (there is no FCM client on Windows), so the
  command path is phone → Firestore → service, with FCM used for the phone confirmation.
  Only maintainers who want their own backend use `WinClose.exe --relay <projectId> <apiKey>`
  (administrator) to override the built-in project, or `--relay-off` to disable the relay.
  See `WinCloseRemote/README.md` for the Firebase setup.
- The pairing token is stored in `HKLM\Software\WinCloseRemote\Token` when the service is
  installed; anyone holding the QR code can control the PC on your network.

Testing without the service: `WinClose.exe --remote-host` (foreground host, Ctrl+C stops).
The QR payload is also printed by `WinClose.exe --pairing-code`.

## Download

Ready-to-run builds are on the [Releases](https://github.com/askowron/WinClose/releases/latest) page: `WinClose-…-win-x64.zip` needs the .NET 10 Desktop Runtime, `…-self-contained.zip` runs without installing .NET. A new release (version 1.0.N) is created automatically by GitHub Actions on every push to `master`.

## Requirements

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Build and run

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

or directly:

```sh
dotnet run --project src/WinClose -c Release
```

## Project layout

| File                 | Contents                                                        |
|----------------------|-----------------------------------------------------------------|
| `src/WinClose/Program.cs`         | Entry point, language selection                                 |
| `src/WinClose/MainForm.cs`        | Settings window: action, mode, time, summary, language menu     |
| `src/WinClose/CountdownForm.cs`   | Countdown window in the screen corner                           |
| `src/WinClose/DigitalRain.cs`     | Full-screen “digital rain” screen saver |
| `src/WinClose/ShutdownService.cs` | `PowerAction` and the `shutdown.exe` wrapper                    |
| `src/WinClose/Strings.cs`         | UI texts for all languages                                      |
| `src/WinClose/Settings.cs`        | Saved settings (registry)                                       |
| `src/WinClose/CommandLine.cs`     | Command-line parameters |
| `src/WinClose/Automation.cs`      | Automation settings, autostart, idle detection |
| `src/WinClose/Agent.cs`           | Background agent: tray icon, recurring actions, idle sign-out |
| `src/WinClose/AutomationForm.cs`  | Automation window |
| `src/WinClose/RemoteConfig.cs`    | Remote pairing token (HKLM/HKCU), LAN address, QR payload, relay config |
| `src/WinClose/RemoteHost.cs`      | Local HTTP host (`/api/power`) + Firebase/Firestore relay poller |
| `src/WinClose/RemoteService.cs`   | Windows service install via `sc.exe` and the SCM service host |
| `src/WinClose/RemoteForm.cs`      | Remote control window: service status, install/start/stop, QR code |
| `src/WinClose/ModernControls.cs`  | Custom controls: button, segmented switch, spinner, dark menu   |
| `src/WinClose/Theme.cs`           | Colors, fonts, icons (Segoe Fluent Icons / MDL2), DWM           |
| `docs/help/`         | CHM help (English): sources, screenshots, `build.ps1` → `docs/WinClose.chm` (F1 in the app) |
| `tests/WinClose.Tests/` | Unit tests (xUnit), run with `dotnet test` |

## License

[MIT](LICENSE) © 2026 Adam Skowroński
