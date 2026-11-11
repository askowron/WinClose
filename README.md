**English** | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

[![Release](https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg)](https://github.com/askowron/WinClose/actions/workflows/release.yml) [![Latest release](https://img.shields.io/github/v/release/askowron/WinClose)](https://github.com/askowron/WinClose/releases/latest)

A small Windows Forms app for scheduling a **forced** shutdown, restart or sign-out of Windows at a set time or after a delay.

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

> ⚠️ Open apps are closed **without saving** (`/f`).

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
dotnet run -c Release
```

## Project layout

| File                 | Contents                                                        |
|----------------------|-----------------------------------------------------------------|
| `Program.cs`         | Entry point, language selection                                 |
| `MainForm.cs`        | Settings window: action, mode, time, summary, language menu     |
| `CountdownForm.cs`   | Countdown window in the screen corner                           |
| `DigitalRain.cs`     | Full-screen “digital rain” screen saver |
| `ShutdownService.cs` | `PowerAction` and the `shutdown.exe` wrapper                    |
| `Strings.cs`         | UI texts for all languages                                      |
| `Settings.cs`        | Saved settings (registry)                                       |
| `CommandLine.cs`     | Command-line parameters |
| `Automation.cs`      | Automation settings, autostart, idle detection |
| `Agent.cs`           | Background agent: tray icon, recurring actions, idle sign-out |
| `AutomationForm.cs`  | Automation window |
| `ModernControls.cs`  | Custom controls: button, segmented switch, spinner, dark menu   |
| `Theme.cs`           | Colors, fonts, icons (Segoe Fluent Icons / MDL2), DWM           |
| `docs/help/`         | CHM help (English): sources, screenshots, `build.ps1` → `docs/WinClose.chm` (F1 in the app) |
