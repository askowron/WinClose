[English](README.md) | **Polski** | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

Mała aplikacja Windows Forms do planowania **wymuszonego** wyłączenia, ponownego uruchomienia lub wylogowania z Windows o zadanej godzinie albo po określonym czasie.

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

> ⚠️ Otwarte aplikacje są zamykane **bez zapisywania** (`/f`).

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
dotnet run -c Release
```

## Struktura

| Plik                 | Zawartość                                                        |
|----------------------|------------------------------------------------------------------|
| `Program.cs`         | Punkt wejścia, wybór języka                                      |
| `MainForm.cs`        | Okno ustawień: akcja, tryb, czas, podsumowanie, menu języka      |
| `CountdownForm.cs`   | Okno odliczania w rogu ekranu                                    |
| `DigitalRain.cs`     | Pełnoekranowy wygaszacz „cyfrowy deszcz” |
| `ShutdownService.cs` | `PowerAction` i wrapper na `shutdown.exe`                        |
| `Strings.cs`         | Teksty interfejsu we wszystkich językach                         |
| `Settings.cs`        | Zapisywane ustawienia (rejestr)                                  |
| `CommandLine.cs`     | Parametry wiersza poleceń |
| `Automation.cs`      | Ustawienia automatyzacji, autostart, wykrywanie bezczynności |
| `Agent.cs`           | Agent w tle: ikona w zasobniku, akcje cykliczne, wylogowanie po bezczynności |
| `AutomationForm.cs`  | Okno automatyzacji |
| `ModernControls.cs`  | Własne kontrolki: przycisk, przełącznik, pokrętło, ciemne menu   |
| `Theme.cs`           | Kolory, czcionki, ikony (Segoe Fluent Icons / MDL2), DWM         |
| `docs/help/`         | Pomoc CHM (po angielsku): źródła, zrzuty, `build.ps1` → `docs/WinClose.chm` (F1 w aplikacji) |
