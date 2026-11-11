[English](README.md) | [Polski](README.pl.md) | **Deutsch** | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

Eine kleine Windows-Forms-App, die Windows zu einer festgelegten Uhrzeit oder nach einer Wartezeit **erzwungen** herunterfährt, neu startet oder abmeldet.

## Funktionen

- **Aktion:** Herunterfahren, Neustart, Abmelden oder Energie sparen.
- **Zeitmodus:**
  - *Um Uhrzeit*: eine bestimmte Uhrzeit. Ist sie heute schon vorbei, wird die Aktion morgen ausgeführt.
  - *Nach Dauer*: Stunden und Minuten (bis 99 Std. 59 Min.).
- **Schnellauswahl:** 15 Min., 30 Min., 1 Std., 2 Std.
- **Countdown-Fenster:** ein kleines, immer sichtbares Fenster unten rechts. Es zeigt die Restzeit und einen Fortschrittsbalken und wird in der letzten Minute rot. Es lässt sich verschieben. Alt+F4 schließt es nicht; abbrechen kann man nur mit *Abbrechen* und einer Bestätigung.
- **Bildschirmschoner „Code-Regen“:** während des Countdowns ein Vollbild-Effekt aus fallenden Zeichen mit der Restzeit in der Mitte. Start über die Bildschirm-Schaltfläche im Countdown-Fenster oder automatisch nach N Minuten Inaktivität, wenn die Option im Hauptfenster eingeschaltet ist. ✕ im Zeitfeld oder Esc kehrt zum Desktop zurück (Mausbewegung zeigt nur den Zeiger); der Countdown läuft weiter. Mit N = 0 startet er sofort mit dem Countdown.
- **10 Sprachen:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Dunkles Design, abgerundete Ecken (Windows 11) und Unterstützung für hohe DPI.

> ⚠️ Offene Apps werden **ohne Speichern** geschlossen (`/f`).

## Sprache

Standardmäßig verwendet die App die Anzeigesprache von Windows (Englisch, falls sie nicht unterstützt wird). Über die Schaltfläche 🌐 oben rechts lässt sich eine Sprache aus der Liste wählen. Die Auswahl wird in `HKCU\Software\WinClose` (Wert `Language`) gespeichert. *Systemsprache* entfernt sie wieder.

Für einen einzelnen Start kann die Sprache auch per Befehlszeile erzwungen werden:

```sh
WinClose.exe --lang de
```

## Automatisierung

Die Schaltfläche **Automatisierung** unten im Hauptfenster (oder `WinClose.exe --automation`) öffnet ein Fenster mit:

- **Wiederkehrende Aktionen** – Herunterfahren, Neustart, Abmelden oder Energie sparen zu einer festen Uhrzeit an ausgewählten Wochentagen, mit Countdown 1–60 Minuten vorher (für diesen Tag noch abbrechbar).
- **Bei Inaktivität abmelden** – nach N Minuten ohne Maus-/Tastatureingabe erscheint ein Countdown; jede Eingabe bricht ihn automatisch ab.

Solange die Automatisierung aktiv ist, läuft WinClose im Infobereich und startet mit Windows (`HKCU\...\Run`, keine Administratorrechte nötig). Wird alles ausgeschaltet, verschwinden Symbol und Autostart-Eintrag. Eine verpasste wiederkehrende Aktion (Computer aus, niemand angemeldet) wird für diesen Tag übersprungen.

## Befehlszeile

```sh
WinClose.exe [action] [time] [options]
```

| Parameter | Beschreibung |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Aktion |
| `--at HH:mm` | Um eine Uhrzeit (morgen, falls schon vorbei) |
| `--in <duration>` | Nach einer Dauer: `90` (Minuten), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | Die Zeit kann auch ohne Option angegeben werden: ein Wert mit `:` ist eine Uhrzeit, alles andere eine Dauer |
| `--no-window` | Planen und ohne Countdown-Fenster beenden (nur Herunterfahren / Neustart) |
| `--cancel` \| `-a` | Geplantes Herunterfahren / Neustart abbrechen |
| `--lang <code>` | Sprache für diesen Start: `en pl de fr es it pt ru zh ja` |
| `--automation` | Automatisierungsfenster öffnen |
| `--background` | Automatisierungs-Agent im Infobereich starten (wird automatisch in den Autostart eingetragen) |
| `--help` \| `-h` \| `/?` | Hilfe anzeigen |

Mit Aktion und Zeit startet der Countdown sofort. Mit nur einer der beiden Angaben öffnet sich das Einstellungsfenster vorausgefüllt. Aus `cmd` / PowerShell gestartet, erscheinen Meldungen in der Konsole, sonst in einem Meldungsfenster. Exitcodes: `0` OK, `1` Fehler von `shutdown.exe`, `2` ungültige Parameter. Hilfe und Konsolenmeldungen sind auf Englisch.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Funktionsweise

Die App verwendet das in Windows enthaltene `shutdown.exe`:

| Aktion          | Befehl                             | Ausgeführt von                 |
|-----------------|------------------------------------|--------------------------------|
| Herunterfahren  | `shutdown /s /f /t <Sek> /d p:0:0` | Windows (sofort geplant)       |
| Neustart        | `shutdown /r /f /t <Sek> /d p:0:0` | Windows (sofort geplant)       |
| Abmelden        | `shutdown /l /f`                   | WinClose, wenn die Zeit abläuft |
| Energie sparen  | `SetSuspendState` (powrprof.dll)   | WinClose, wenn die Zeit abläuft |
| Abbrechen       | `shutdown /a`                      | —                              |

- Herunterfahren und Neustart plant Windows selbst, sie finden also auch statt, wenn WinClose beendet wird. Läuft das System 15 s nach Ablauf noch, erzwingt die App die Aktion erneut.
- `shutdown /l` unterstützt keine Verzögerung, deshalb führt WinClose die Abmeldung selbst aus. WinClose muss bis zum Ende des Countdowns laufen.
- Auch den Energiesparmodus führt WinClose selbst aus (`shutdown.exe` kann den Computer nicht in den Energiesparmodus versetzen). Offene Apps bleiben geöffnet; nach dem Aufwachen kehrt WinClose zum Hauptfenster zurück.

## Download

Fertige Builds gibt es unter [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` benötigt die .NET 10 Desktop Runtime, `…-self-contained.zip` läuft ohne .NET-Installation. Bei jedem Push auf `master` erstellt GitHub Actions automatisch ein neues Release (Version 1.0.N).

## Voraussetzungen

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Erstellen und starten

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

oder direkt:

```sh
dotnet run -c Release
```

## Projektstruktur

| Datei                | Inhalt                                                           |
|----------------------|------------------------------------------------------------------|
| `Program.cs`         | Einstiegspunkt, Sprachauswahl                                    |
| `MainForm.cs`        | Einstellungsfenster: Aktion, Modus, Zeit, Übersicht, Sprachmenü  |
| `CountdownForm.cs`   | Countdown-Fenster in der Bildschirmecke                          |
| `DigitalRain.cs`     | Vollbild-Bildschirmschoner „Code-Regen“ |
| `ShutdownService.cs` | `PowerAction` und Wrapper für `shutdown.exe`                     |
| `Strings.cs`         | Oberflächentexte in allen Sprachen                               |
| `Settings.cs`        | Gespeicherte Einstellungen (Registry)                            |
| `CommandLine.cs`     | Befehlszeilenparameter |
| `Automation.cs`      | Automatisierungseinstellungen, Autostart, Inaktivitätserkennung |
| `Agent.cs`           | Hintergrund-Agent: Tray-Symbol, wiederkehrende Aktionen, Abmeldung bei Inaktivität |
| `AutomationForm.cs`  | Automatisierungsfenster |
| `ModernControls.cs`  | Eigene Steuerelemente: Schaltfläche, Umschalter, Drehfeld, Menü  |
| `Theme.cs`           | Farben, Schriften, Symbole (Segoe Fluent Icons / MDL2), DWM      |
| `docs/help/`         | CHM-Hilfe (Englisch): Quellen, Screenshots, `build.ps1` → `docs/WinClose.chm` (F1 in der App) |
