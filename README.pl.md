[English](README.md) | **Polski** | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  Mała, nowoczesna aplikacja dla Windows, która <b>wymusza</b> wyłączenie, restart, wylogowanie albo uśpienie — o zadanej godzinie lub po określonym czasie.<br>Okno odliczania, akcje cykliczne, wylogowanie po bezczynności, wiersz poleceń, 10 języków i wygaszacz „cyfrowy deszcz”.
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ Pobierz</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">Wszystkie wydania</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 Pomoc (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## Funkcje

- **Akcja:** wyłączenie, restart, wylogowanie albo uśpienie.
- **Tryb czasu:**
  - *O godzinie*: konkretna godzina. Jeśli już minęła, akcja wykona się jutro.
  - *Za określony czas*: opóźnienie w godzinach i minutach (do 99 godz. 59 min).
- **Szybki wybór:** 15 min, 30 min, 1 godz., 2 godz.
- **Okno odliczania:** małe okno zawsze na wierzchu w prawym dolnym rogu. Pokazuje pozostały czas i pasek postępu, a w ostatniej minucie zmienia kolor na czerwony. Można je przeciągać. Alt+F4 go nie zamyka, a anulować można tylko przyciskiem *Anuluj* z potwierdzeniem.
- **Wygaszacz „cyfrowy deszcz”:** w trakcie odliczania pełnoekranowy efekt spadających znaków z pozostałym czasem na środku. Uruchamia go przycisk ekranu w oknie odliczania albo — po włączeniu opcji *Wygaszacz „cyfrowy deszcz”* w oknie głównym — automatycznie po N minutach bezczynności. Do pulpitu wraca się przyciskiem ✕ w ramce z czasem albo klawiszem Esc (ruch myszy tylko pokazuje kursor); odliczanie trwa dalej. Przy N = 0 włącza się od razu po rozpoczęciu odliczania.
- **10 języków:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Ciemny motyw, zaokrąglone rogi (Windows 11) i obsługa wysokiego DPI.

> ⚠️ Wyłączenie, restart i wylogowanie zamykają otwarte aplikacje **bez zapisywania** (`/f`). Uśpienie pozostawia je otwarte.

## Zrzuty ekranu

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="Uśpienie po określonym czasie"><br><sub>Uśpienie po określonym czasie</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="Automatyzacja"><br><sub>Automatyzacja</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="Odliczanie"><br><sub>Odliczanie</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="Ostatnia minuta"><br><sub>Ostatnia minuta</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="Wygaszacz „cyfrowy deszcz”"><br><sub>Wygaszacz „cyfrowy deszcz”</sub></td>
  </tr>
</table>

## Język

Domyślnie aplikacja używa języka wyświetlania Windows (gdy nie jest obsługiwany, angielskiego). Przyciskiem 🌐 w prawym górnym rogu można wybrać język z listy. Wybór zapisuje się w `HKCU\Software\WinClose` (wartość `Language`). Pozycja *Systemowy* go usuwa.

Na jedno uruchomienie język można też wymusić z wiersza poleceń:

```sh
WinClose.exe --lang de
```

## Automatyzacja

Przycisk **Automatyzacja** na dole głównego okna (albo `WinClose.exe --automation`) otwiera okno z dwiema funkcjami:

- **Akcje cykliczne** – wyłączenie, restart, wylogowanie albo uśpienie o zadanej godzinie w wybrane dni tygodnia. Na 1–60 minut przed akcją pojawia się odliczanie, które pozwala ją anulować na dany dzień.
- **Wyloguj po bezczynności** – po N minutach bez użycia myszy i klawiatury pojawia się odliczanie. Każdy ruch myszy albo naciśnięcie klawisza przerywa je automatycznie.

Gdy automatyzacja jest włączona, WinClose działa w obszarze powiadomień i uruchamia się razem z Windows (`HKCU\...\Run`, bez uprawnień administratora). Wyłączenie wszystkich opcji usuwa ikonę i wpis autostartu. Akcja cykliczna, którą przegapiono (komputer wyłączony albo nikt nie był zalogowany), jest pomijana na dany dzień.

## Linia poleceń

```sh
WinClose.exe [action] [time] [options]
```

| Parametr | Opis |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Akcja |
| `--at HH:mm` | O godzinie (jutro, jeśli już minęła) |
| `--in <duration>` | Po czasie: `90` (minuty), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | Czas można też podać bez opcji: wartość z `:` to godzina, każda inna to opóźnienie |
| `--no-window` | Zaplanuj i zakończ bez okna odliczania (tylko wyłączenie / restart) |
| `--cancel` \| `-a` | Anuluj zaplanowane wyłączenie / restart |
| `--lang <code>` | Język na to uruchomienie: `en pl de fr es it pt ru zh ja` |
| `--automation` | Otwórz okno automatyzacji |
| `--background` | Uruchom agenta automatyzacji w obszarze powiadomień (dodawany do autostartu automatycznie) |
| `--install-service` / `--uninstall-service` / `--start-service` / `--stop-service` | Zainstaluj, usuń, uruchom lub zatrzymaj usługę Windows WinCloseRemote (administrator; przy uruchomieniu z GUI – monit UAC) |
| `--remote-service` | Uruchom hosta zdalnego sterowania jako usługę (punkt wejścia usługi) |
| `--remote-host` | Uruchom hosta zdalnego sterowania w pierwszym planie (testy bez instalacji usługi) |
| `--pairing-code` | Wypisz ładunek kodu QR (JSON) dla WinCloseRemote |
| `--rotate-token` | Wygeneruj nowy token parowania (unieważnia wcześniej zeskanowane kody) |
| `--relay <projectId> <apiKey>` / `--relay-off` | Włącz/wyłącz relay w chmurze Firebase/Firestore (administrator) |
| `--help` \| `-h` \| `/?` | Pokaż pomoc |

Gdy podasz akcję i czas, odliczanie startuje od razu. Gdy podasz tylko jedno z nich, otworzy się okno ustawień z wypełnionymi wartościami. Uruchomiony z `cmd` / PowerShell program wypisuje komunikaty w konsoli, w innym przypadku pokazuje je w okienku. Kody wyjścia: `0` OK, `1` błąd `shutdown.exe`, `2` błędne parametry. Pomoc (`--help`) i komunikaty konsoli są po angielsku.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Jak to działa

Aplikacja korzysta z systemowego `shutdown.exe`:

| Akcja        | Polecenie                          | Kto wykonuje                    |
|--------------|------------------------------------|---------------------------------|
| Wyłączenie   | `shutdown /s /f /t <sek> /d p:0:0` | Windows (zaplanowane od razu)   |
| Restart      | `shutdown /r /f /t <sek> /d p:0:0` | Windows (zaplanowane od razu)   |
| Wylogowanie  | `shutdown /l /f`                   | WinClose, w chwili upływu czasu |
| Uśpienie     | `SetSuspendState` (powrprof.dll)   | WinClose, w chwili upływu czasu |
| Anulowanie   | `shutdown /a`                      | —                               |

- Wyłączenie i restart planuje sam Windows, więc wykonają się nawet wtedy, gdy WinClose zostanie zamknięty. Jeśli 15 s po czasie system nadal działa, aplikacja wymusza akcję jeszcze raz.
- `shutdown /l` nie obsługuje opóźnienia, więc wylogowanie wykonuje sam WinClose. Musi on więc działać aż do końca odliczania.
- Uśpienie również wykonuje sam WinClose (`shutdown.exe` nie potrafi uśpić komputera). Otwarte aplikacje pozostają otwarte; po wybudzeniu WinClose wraca do okna głównego.

## Zdalne sterowanie (usługa Windows + WinCloseRemote)

Przycisk **Zdalne sterowanie** w oknie głównym otwiera okno ze stanem usługi,
przyciskami instalacji/startu/stopu (monit UAC administratora) oraz **kodem QR parowania**.
Towarzysząca aplikacja telefoniczna [WinCloseRemote](../WinCloseRemote)
(React Native/Expo, osobne repozytorium) skanuje kod i dodaje ten komputer
(nazwę, adres LAN, token) do swojej listy z przyciskami **Uśpij / Hibernuj / Wyloguj / Zamknij**.

- **LAN:** usługa nasłuchuje na porcie 8765 (`POST /api/power`, nagłówek `X-WinClose-Token`).
  W tej samej sieci wykonanie jest natychmiastowe; chmura nie jest potrzebna.
- **Relay w chmurze (opcjonalnie):** `WinClose.exe --relay <projectId> <apiKey>`
  (administrator) zapisuje konfigurację Firebase/Firestore w `HKLM\Software\WinCloseRemote`.
  Telefon zapisuje wtedy polecenia w Firestore, usługa odpytuje je co sekundę i wykonuje od razu,
  a Cloud Function wysyła na telefon potwierdzenie przez **FCM**. Sam FCM nie dostarcza wiadomości
  do aplikacji Windows (brak klienta FCM na Windows), dlatego ścieżka polecenia to
  telefon → Firestore → usługa, a FCM służy do potwierdzenia na telefonie.
  Konfigurację Firebase opisuje `WinCloseRemote/README.md`.
- Token parowania usługa przechowuje w `HKLM\Software\WinCloseRemote\Token`;
  każdy, kto ma kod QR, może sterować komputerem w sieci.

Testy bez usługi: `WinClose.exe --remote-host` (host w pierwszym planie, stop Ctrl+C).
Ładunek kodu QR wypisuje też `WinClose.exe --pairing-code`.

## Pobieranie

Gotowe wersje są na stronie [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` wymaga .NET 10 Desktop Runtime, `…-self-contained.zip` działa bez instalowania .NET. Nowe wydanie (wersja 1.0.N) tworzy automatycznie GitHub Actions po każdym wypchnięciu na `master`.

## Wymagania

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Budowanie i uruchamianie

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

albo bezpośrednio:

```sh
dotnet run --project src/WinClose -c Release
```

## Struktura

| Plik                 | Zawartość                                                        |
|----------------------|------------------------------------------------------------------|
| `src/WinClose/Program.cs`         | Punkt wejścia, wybór języka                                      |
| `src/WinClose/MainForm.cs`        | Okno ustawień: akcja, tryb, czas, podsumowanie, menu języka      |
| `src/WinClose/CountdownForm.cs`   | Okno odliczania w rogu ekranu                                    |
| `src/WinClose/DigitalRain.cs`     | Pełnoekranowy wygaszacz „cyfrowy deszcz” |
| `src/WinClose/ShutdownService.cs` | `PowerAction` i wrapper na `shutdown.exe`                        |
| `src/WinClose/Strings.cs`         | Teksty interfejsu we wszystkich językach                         |
| `src/WinClose/Settings.cs`        | Zapisywane ustawienia (rejestr)                                  |
| `src/WinClose/CommandLine.cs`     | Parametry wiersza poleceń |
| `src/WinClose/Automation.cs`      | Ustawienia automatyzacji, autostart, wykrywanie bezczynności |
| `src/WinClose/Agent.cs`           | Agent w tle: ikona w zasobniku, akcje cykliczne, wylogowanie po bezczynności |
| `src/WinClose/AutomationForm.cs`  | Okno automatyzacji |
| `src/WinClose/ModernControls.cs`  | Własne kontrolki: przycisk, przełącznik, pokrętło, ciemne menu   |
| `src/WinClose/Theme.cs`           | Kolory, czcionki, ikony (Segoe Fluent Icons / MDL2), DWM         |
| `docs/help/`         | Pomoc CHM (po angielsku): źródła, zrzuty, `build.ps1` → `docs/WinClose.chm` (F1 w aplikacji) |
| `tests/WinClose.Tests/` | Testy jednostkowe (xUnit), uruchamiane przez `dotnet test` |

## Licencja

[MIT](LICENSE) © 2026 Adam Skowroński
