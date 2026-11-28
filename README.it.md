[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | **Italiano** | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  Una piccola utility moderna per Windows che <b>forza</b> l'arresto, il riavvio, la disconnessione o la sospensione — a un'ora stabilita o dopo un certo tempo.<br>Finestra del conto alla rovescia, azioni periodiche, disconnessione per inattività, riga di comando, 10 lingue e un salvaschermo «pioggia digitale».
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ Scarica</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">Tutte le versioni</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 Guida (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## Funzionalità

- **Azione:** arresto, riavvio, disconnessione o sospensione.
- **Modalità:**
  - *A un'ora*: un orario preciso. Se oggi è già passato, l'azione avviene domani.
  - *Dopo un tempo*: ore e minuti (fino a 99 h 59 min).
- **Scelta rapida:** 15 min, 30 min, 1 h, 2 h.
- **Finestra del conto alla rovescia:** una piccola finestra sempre in primo piano nell'angolo in basso a destra. Mostra il tempo rimanente e una barra di avanzamento, e diventa rossa nell'ultimo minuto. Si può trascinare. Alt+F4 non la chiude; si può annullare solo con *Annulla* e una conferma.
- **Salvaschermo «pioggia digitale»:** durante il conto alla rovescia, un effetto a schermo intero di caratteri che cadono, con il tempo rimanente al centro. Si avvia con il pulsante schermo nella finestra del conto alla rovescia o automaticamente dopo N minuti di inattività, se l'opzione è attiva nella finestra principale. Il pulsante ✕ nel riquadro o il tasto Esc riporta al desktop (muovere il mouse mostra solo il puntatore); il conto alla rovescia continua. Con N = 0 parte subito all'avvio del conto alla rovescia.
- **10 lingue:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Tema scuro, angoli arrotondati (Windows 11) e supporto per schermi ad alta risoluzione (DPI).

> ⚠️ Arresto, riavvio e disconnessione chiudono le app aperte **senza salvare** (`/f`). La sospensione le lascia aperte.

## Screenshot

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="Sospensione dopo un certo tempo"><br><sub>Sospensione dopo un certo tempo</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="Automazione"><br><sub>Automazione</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="Conto alla rovescia"><br><sub>Conto alla rovescia</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="Ultimo minuto"><br><sub>Ultimo minuto</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="Salvaschermo «pioggia digitale»"><br><sub>Salvaschermo «pioggia digitale»</sub></td>
  </tr>
</table>

## Lingua

Per impostazione predefinita l'app usa la lingua di visualizzazione di Windows (l'inglese se non è supportata). Con il pulsante 🌐 in alto a destra si sceglie una lingua dall'elenco. La scelta viene salvata in `HKCU\Software\WinClose` (valore `Language`). *Lingua di sistema* la rimuove.

Per un singolo avvio si può anche forzare la lingua da riga di comando:

```sh
WinClose.exe --lang it
```

## Automazione

Il pulsante **Automazione** in fondo alla finestra principale (o `WinClose.exe --automation`) apre una finestra con:

- **Azioni periodiche** – arresto, riavvio, disconnessione o sospensione a un orario fisso nei giorni scelti, con conto alla rovescia di avviso 1–60 minuti prima (ancora annullabile per quel giorno).
- **Disconnetti se inattivo** – dopo N minuti senza mouse né tastiera compare un conto alla rovescia; qualsiasi attività lo annulla automaticamente.

Con l'automazione attiva, WinClose è nell'area di notifica e si avvia con Windows (`HKCU\...\Run`, senza diritti di amministratore). Disattivando tutto, icona e avvio automatico vengono rimossi. Un'azione periodica persa (computer spento, nessun utente connesso) viene saltata per quel giorno.

## Riga di comando

```sh
WinClose.exe [action] [time] [options]
```

| Parametro | Descrizione |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Azione |
| `--at HH:mm` | A un'ora precisa (domani se è già passata) |
| `--in <duration>` | Dopo un tempo: `90` (minuti), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | L'ora si può indicare anche senza opzione: un valore con `:` è un orario, qualsiasi altro è un ritardo |
| `--no-window` | Pianifica ed esci senza la finestra del conto alla rovescia (solo arresto / riavvio) |
| `--cancel` \| `-a` | Annulla un arresto / riavvio pianificato |
| `--lang <code>` | Lingua per questo avvio: `en pl de fr es it pt ru zh ja` |
| `--automation` | Apri la finestra Automazione |
| `--background` | Avvia l'agente di automazione nell'area di notifica (aggiunto all'avvio automaticamente) |
| `--help` \| `-h` \| `/?` | Mostra l'aiuto |

Con un'azione e un orario il conto alla rovescia parte subito. Con uno solo dei due si apre la finestra delle impostazioni già compilata. Avviata da `cmd` / PowerShell, i messaggi compaiono nella console, altrimenti in una finestra di messaggio. Codici di uscita: `0` OK, `1` errore di `shutdown.exe`, `2` parametri non validi. L'aiuto e i messaggi della console sono in inglese.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Come funziona

L'app usa lo strumento `shutdown.exe` incluso in Windows:

| Azione          | Comando                            | Chi la esegue                   |
|-----------------|------------------------------------|---------------------------------|
| Arresto         | `shutdown /s /f /t <sec> /d p:0:0` | Windows (pianificato subito)    |
| Riavvio         | `shutdown /r /f /t <sec> /d p:0:0` | Windows (pianificato subito)    |
| Disconnessione  | `shutdown /l /f`                   | WinClose, allo scadere del tempo |
| Sospensione     | `SetSuspendState` (powrprof.dll)   | WinClose, allo scadere del tempo |
| Annullamento    | `shutdown /a`                      | —                               |

- Arresto e riavvio vengono pianificati da Windows stesso, quindi avvengono anche se WinClose viene chiuso. Se il sistema è ancora acceso 15 s dopo la scadenza, l'app forza di nuovo l'azione.
- `shutdown /l` non supporta il ritardo, quindi la disconnessione la esegue WinClose. WinClose deve restare aperto fino alla fine del conto alla rovescia.
- Anche la sospensione la esegue WinClose (`shutdown.exe` non può sospendere il computer). Le app restano aperte; al risveglio WinClose torna alla finestra principale.

## Download

Le build pronte sono nella pagina [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` richiede .NET 10 Desktop Runtime, `…-self-contained.zip` funziona senza installare .NET. GitHub Actions crea automaticamente una nuova release (versione 1.0.N) a ogni push su `master`.

## Requisiti

- Windows 10 / 11
- [SDK .NET 10](https://dotnet.microsoft.com/download)

## Compilazione e avvio

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

oppure direttamente:

```sh
dotnet run --project src/WinClose -c Release
```

## Struttura del progetto

| File                 | Contenuto                                                          |
|----------------------|--------------------------------------------------------------------|
| `src/WinClose/Program.cs`         | Punto di ingresso, scelta della lingua                             |
| `src/WinClose/MainForm.cs`        | Finestra delle impostazioni: azione, modalità, ora, riepilogo, menu lingua |
| `src/WinClose/CountdownForm.cs`   | Finestra del conto alla rovescia nell'angolo dello schermo         |
| `src/WinClose/DigitalRain.cs`     | Salvaschermo a schermo intero «pioggia digitale» |
| `src/WinClose/ShutdownService.cs` | `PowerAction` e wrapper di `shutdown.exe`                          |
| `src/WinClose/Strings.cs`         | Testi dell'interfaccia in tutte le lingue                          |
| `src/WinClose/Settings.cs`        | Impostazioni salvate (registro)                                    |
| `src/WinClose/CommandLine.cs`     | Parametri della riga di comando |
| `src/WinClose/Automation.cs`      | Impostazioni di automazione, avvio automatico, rilevamento inattività |
| `src/WinClose/Agent.cs`           | Agente in background: icona, azioni periodiche, disconnessione per inattività |
| `src/WinClose/AutomationForm.cs`  | Finestra Automazione |
| `src/WinClose/ModernControls.cs`  | Controlli personalizzati: pulsante, selettore, contatore, menu     |
| `src/WinClose/Theme.cs`           | Colori, caratteri, icone (Segoe Fluent Icons / MDL2), DWM          |
| `docs/help/`         | Guida CHM (inglese): sorgenti, screenshot, `build.ps1` → `docs/WinClose.chm` (F1 nell'app) |
| `tests/WinClose.Tests/` | Test unitari (xUnit), eseguiti con `dotnet test` |

## Licenza

[MIT](LICENSE) © 2026 Adam Skowroński
