[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | **Русский** | [中文](README.zh.md) | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  Небольшая современная утилита для Windows, которая <b>принудительно</b> выключает, перезагружает компьютер, выполняет выход из системы или переводит его в сон — в заданное время или через указанный промежуток.<br>Окно обратного отсчёта, периодические действия, выход при бездействии, командная строка, 10 языков и заставка «цифровой дождь».
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ Скачать</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">Все версии</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 Справка (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## Возможности

- **Действие:** выключение, перезагрузка, выход из системы или спящий режим.
- **Режим:**
  - *В указанное время*: конкретное время. Если сегодня оно уже прошло, действие выполнится завтра.
  - *Через время*: часы и минуты (до 99 ч 59 мин).
- **Быстрый выбор:** 15 мин, 30 мин, 1 ч, 2 ч.
- **Окно обратного отсчёта:** небольшое окно поверх всех окон в правом нижнем углу. Показывает оставшееся время и полосу прогресса, а в последнюю минуту становится красным. Его можно перетаскивать. Alt+F4 его не закрывает; отменить можно только кнопкой *Отмена* с подтверждением.
- **Заставка «цифровой дождь»:** во время отсчёта — полноэкранный эффект падающих символов с оставшимся временем в центре. Запускается кнопкой экрана в окне отсчёта или автоматически после N минут бездействия, если опция включена в главном окне. Кнопка ✕ в рамке или клавиша Esc возвращает на рабочий стол (движение мыши лишь показывает указатель); отсчёт продолжается. При N = 0 запускается сразу с началом отсчёта.
- **10 языков:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Тёмная тема, скруглённые углы (Windows 11) и поддержка высокого DPI.

> ⚠️ Выключение, перезагрузка и выход закрывают открытые приложения **без сохранения** (`/f`). В спящем режиме они остаются открытыми.

## Скриншоты

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="Сон через заданное время"><br><sub>Сон через заданное время</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="Автоматизация"><br><sub>Автоматизация</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="Обратный отсчёт"><br><sub>Обратный отсчёт</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="Последняя минута"><br><sub>Последняя минута</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="Заставка «цифровой дождь»"><br><sub>Заставка «цифровой дождь»</sub></td>
  </tr>
</table>

## Язык

По умолчанию приложение использует язык интерфейса Windows (английский, если он не поддерживается). Кнопкой 🌐 в правом верхнем углу можно выбрать язык из списка. Выбор сохраняется в `HKCU\Software\WinClose` (значение `Language`). Пункт *Как в системе* его удаляет.

Для одного запуска язык можно задать и из командной строки:

```sh
WinClose.exe --lang ru
```

## Автоматизация

Кнопка **Автоматизация** внизу главного окна (или `WinClose.exe --automation`) открывает окно с двумя функциями:

- **Периодические действия** — выключение, перезагрузка, выход или спящий режим в заданное время в выбранные дни недели, с обратным отсчётом за 1–60 минут (в этот день его ещё можно отменить).
- **Выход при бездействии** — после N минут без мыши и клавиатуры появляется отсчёт; любое действие пользователя отменяет его автоматически.

Пока автоматизация включена, WinClose работает в области уведомлений и запускается вместе с Windows (`HKCU\...\Run`, права администратора не нужны). Если всё выключить, значок и запись автозапуска удаляются. Пропущенное периодическое действие (компьютер выключен, никто не вошёл) в этот день не выполняется.

## Командная строка

```sh
WinClose.exe [action] [time] [options]
```

| Параметр | Описание |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Действие |
| `--at HH:mm` | В указанное время (завтра, если оно уже прошло) |
| `--in <duration>` | Через время: `90` (минуты), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | Время можно указать и без опции: значение с `:` — это время суток, любое другое — задержка |
| `--no-window` | Запланировать и выйти без окна отсчёта (только выключение / перезагрузка) |
| `--cancel` \| `-a` | Отменить запланированное выключение / перезагрузку |
| `--lang <code>` | Язык для этого запуска: `en pl de fr es it pt ru zh ja` |
| `--automation` | Открыть окно автоматизации |
| `--background` | Запустить агент автоматизации в области уведомлений (добавляется в автозапуск автоматически) |
| `--help` \| `-h` \| `/?` | Показать справку |

Если указаны действие и время, отсчёт начинается сразу. Если только одно из них — открывается окно настроек с заполненными значениями. При запуске из `cmd` / PowerShell сообщения выводятся в консоль, иначе — в окне сообщения. Коды выхода: `0` OK, `1` ошибка `shutdown.exe`, `2` неверные параметры. Справка и сообщения консоли — на английском.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Как это работает

Приложение использует встроенный `shutdown.exe`:

| Действие      | Команда                            | Кто выполняет                  |
|---------------|------------------------------------|--------------------------------|
| Выключение    | `shutdown /s /f /t <сек> /d p:0:0` | Windows (планируется сразу)    |
| Перезагрузка  | `shutdown /r /f /t <сек> /d p:0:0` | Windows (планируется сразу)    |
| Выход         | `shutdown /l /f`                   | WinClose, по истечении времени |
| Сон           | `SetSuspendState` (powrprof.dll)   | WinClose, по истечении времени |
| Отмена        | `shutdown /a`                      | —                              |

- Выключение и перезагрузку планирует сама Windows, поэтому они произойдут, даже если закрыть WinClose. Если через 15 с после срока система всё ещё работает, приложение повторно принудительно выполняет действие.
- `shutdown /l` не поддерживает задержку, поэтому выход из системы выполняет сам WinClose. WinClose должен работать до конца отсчёта.
- Спящий режим тоже включает сам WinClose (`shutdown.exe` не умеет переводить компьютер в сон). Приложения остаются открытыми; после пробуждения WinClose возвращается в главное окно.

## Загрузка

Готовые сборки — на странице [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` требует .NET 10 Desktop Runtime, `…-self-contained.zip` работает без установки .NET. Новый выпуск (версия 1.0.N) автоматически создаётся GitHub Actions при каждом push в `master`.

## Требования

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Сборка и запуск

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

или сразу:

```sh
dotnet run --project src/WinClose -c Release
```

## Структура проекта

| Файл                 | Содержимое                                                        |
|----------------------|-------------------------------------------------------------------|
| `src/WinClose/Program.cs`         | Точка входа, выбор языка                                          |
| `src/WinClose/MainForm.cs`        | Окно настроек: действие, режим, время, сводка, меню языка         |
| `src/WinClose/CountdownForm.cs`   | Окно обратного отсчёта в углу экрана                              |
| `src/WinClose/DigitalRain.cs`     | Полноэкранная заставка «цифровой дождь» |
| `src/WinClose/ShutdownService.cs` | `PowerAction` и обёртка над `shutdown.exe`                        |
| `src/WinClose/Strings.cs`         | Тексты интерфейса на всех языках                                  |
| `src/WinClose/Settings.cs`        | Сохранённые настройки (реестр)                                    |
| `src/WinClose/CommandLine.cs`     | Параметры командной строки |
| `src/WinClose/Automation.cs`      | Настройки автоматизации, автозапуск, определение бездействия |
| `src/WinClose/Agent.cs`           | Фоновый агент: значок, периодические действия, выход при бездействии |
| `src/WinClose/AutomationForm.cs`  | Окно автоматизации |
| `src/WinClose/ModernControls.cs`  | Собственные элементы: кнопка, переключатель, счётчик, тёмное меню |
| `src/WinClose/Theme.cs`           | Цвета, шрифты, значки (Segoe Fluent Icons / MDL2), DWM            |
| `docs/help/`         | Справка CHM (на английском): исходники, скриншоты, `build.ps1` → `docs/WinClose.chm` (F1 в приложении) |
| `tests/WinClose.Tests/` | Модульные тесты (xUnit), запуск: `dotnet test` |

## Лицензия

[MIT](LICENSE) © 2026 Adam Skowroński
