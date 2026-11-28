[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | **中文** | [日本語](README.ja.md)

<p align="center">
  <img src="docs/help/images/app-icon.png" width="96" height="96" alt="WinClose">
</p>

<h1 align="center">WinClose</h1>

<p align="center">
  一个小巧现代的 Windows 工具，可在指定时间或一段时间后<b>强制</b>关机、重启、注销或睡眠。<br>倒计时窗口、定期操作、空闲时注销、命令行、10 种语言以及“数字雨”屏幕保护。
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/actions/workflows/release.yml"><img src="https://github.com/askowron/WinClose/actions/workflows/release.yml/badge.svg" alt="Release build"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/languages-10-2ea44f" alt="10 languages">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-6c84ff" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/askowron/WinClose/releases/latest"><b>⬇️ 下载</b></a> &nbsp;·&nbsp;
  <a href="https://github.com/askowron/WinClose/releases">所有版本</a> &nbsp;·&nbsp;
  <a href="docs/WinClose.chm">📖 帮助 (CHM)</a>
</p>

<p align="center">
  <img src="docs/help/images/main-window.png" width="300" alt="WinClose">
</p>

## 功能

- **操作：**关机、重启、注销或睡眠。
- **时间模式：**
  - *指定时间*：具体的时刻。如果今天已经过了，则在明天执行。
  - *倒计时*：小时和分钟（最长 99 小时 59 分钟）。
- **快速选择：**15 分钟、30 分钟、1 小时、2 小时。
- **倒计时窗口：**右下角始终置顶的小窗口，显示剩余时间和进度条，最后一分钟变为红色。可以拖动。Alt+F4 无法关闭它，只能点击*取消*并确认。
- **“数字雨”屏幕保护：** 倒计时期间显示全屏下落字符效果，屏幕中央显示剩余时间。可通过倒计时窗口中的屏幕按钮启动；在主窗口中开启该选项后，无操作 N 分钟会自动启动。点击时间框中的 ✕ 或按 Esc 返回桌面（移动鼠标只会显示指针），倒计时继续进行。N 为 0 时，倒计时一开始即启动。
- **10 种语言：**English、Polski、Deutsch、Français、Español、Italiano、Português、Русский、中文、日本語。
- 深色主题、圆角（Windows 11）以及高 DPI 支持。

> ⚠️ 关机、重启和注销会关闭打开的应用且**不保存**（`/f`）。睡眠时应用保持打开。

## 屏幕截图

<table>
  <tr>
    <td align="center"><img src="docs/help/images/main-sleep.png" width="260" alt="延迟后睡眠"><br><sub>延迟后睡眠</sub></td>
    <td align="center"><img src="docs/help/images/automation.png" width="300" alt="自动化"><br><sub>自动化</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/help/images/countdown.png" width="300" alt="倒计时"><br><sub>倒计时</sub></td>
    <td align="center"><img src="docs/help/images/countdown-urgent.png" width="300" alt="最后一分钟"><br><sub>最后一分钟</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/help/images/screensaver.png" width="640" alt="“数字雨”屏幕保护"><br><sub>“数字雨”屏幕保护</sub></td>
  </tr>
</table>

## 语言

默认情况下，应用使用 Windows 的显示语言（如不支持则使用英语）。点击右上角的 🌐 按钮可从列表中选择语言。所选语言保存在 `HKCU\Software\WinClose`（值 `Language`）中，选择*跟随系统*会将其删除。

也可以通过命令行为单次运行指定语言：

```sh
WinClose.exe --lang zh
```

## 自动化

主窗口底部的 **自动化** 按钮（或 `WinClose.exe --automation`）会打开一个窗口，包含：

- **定期操作** – 在所选的星期几于固定时间关机、重启、注销或睡眠，并提前 1–60 分钟显示倒计时（当天仍可取消）。
- **空闲时注销** – 鼠标和键盘无操作 N 分钟后显示倒计时；任何操作都会自动取消。

启用自动化后，WinClose 会在通知区域运行并随 Windows 启动（`HKCU\...\Run`，无需管理员权限）。全部关闭后，图标和自启动项会被移除。错过的定期操作（电脑关机或无人登录）当天会被跳过。

## 命令行

```sh
WinClose.exe [action] [time] [options]
```

| 参数 | 说明 |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | 操作 |
| `--at HH:mm` | 在指定时刻（如已过则为明天） |
| `--in <duration>` | 延迟一段时间：`90`（分钟）、`45m`、`1h30m`、`2h`、`1d2h`、`90s`、`1:30` |
| `HH:mm` / `<duration>` | 时间也可不带选项直接给出：含 `:` 的值为时刻，其余为延迟 |
| `--no-window` | 计划后直接退出，不显示倒计时窗口（仅限关机 / 重启） |
| `--cancel` \| `-a` | 取消已计划的关机 / 重启 |
| `--lang <code>` | 本次运行的语言：`en pl de fr es it pt ru zh ja` |
| `--automation` | 打开自动化窗口 |
| `--background` | 在通知区域运行自动化代理（自动加入自启动） |
| `--help` \| `-h` \| `/?` | 显示帮助 |

同时给出操作和时间时，倒计时立即开始；只给出其中之一时，会打开已预填的设置窗口。从 `cmd` / PowerShell 运行时，消息输出到控制台，否则显示在消息框中。退出代码：`0` 成功，`1` `shutdown.exe` 错误，`2` 参数无效。帮助和控制台消息为英文。

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## 工作原理

应用使用 Windows 自带的 `shutdown.exe`：

| 操作 | 命令                               | 执行者                   |
|------|------------------------------------|--------------------------|
| 关机 | `shutdown /s /f /t <秒> /d p:0:0`  | Windows（立即计划）      |
| 重启 | `shutdown /r /f /t <秒> /d p:0:0`  | Windows（立即计划）      |
| 注销 | `shutdown /l /f`                   | WinClose，在时间到达时   |
| 睡眠 | `SetSuspendState` (powrprof.dll)   | WinClose，在时间到达时   |
| 取消 | `shutdown /a`                      | —                        |

- 关机和重启由 Windows 本身计划，因此即使关闭 WinClose 也会执行。如果到时 15 秒后系统仍在运行，应用会再次强制执行。
- `shutdown /l` 不支持延迟，因此注销由 WinClose 自己执行。WinClose 必须一直运行到倒计时结束。
- 睡眠同样由 WinClose 自己执行（`shutdown.exe` 无法让计算机睡眠）。已打开的应用保持打开；唤醒后 WinClose 返回主窗口。

## 下载

可在 [Releases](https://github.com/askowron/WinClose/releases/latest) 页面下载现成版本：`WinClose-…-win-x64.zip` 需要 .NET 10 Desktop Runtime，`…-self-contained.zip` 无需安装 .NET。每次推送到 `master` 时，GitHub Actions 会自动创建新版本（1.0.N）。

## 系统要求

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## 构建与运行

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

或直接运行：

```sh
dotnet run --project src/WinClose -c Release
```

## 项目结构

| 文件                 | 内容                                                  |
|----------------------|-------------------------------------------------------|
| `src/WinClose/Program.cs`         | 入口点，语言选择                                      |
| `src/WinClose/MainForm.cs`        | 设置窗口：操作、模式、时间、摘要、语言菜单            |
| `src/WinClose/CountdownForm.cs`   | 屏幕角落的倒计时窗口                                  |
| `src/WinClose/DigitalRain.cs`     | 全屏“数字雨”屏幕保护 |
| `src/WinClose/ShutdownService.cs` | `PowerAction` 及 `shutdown.exe` 封装                  |
| `src/WinClose/Strings.cs`         | 所有语言的界面文本                                    |
| `src/WinClose/Settings.cs`        | 保存的设置（注册表）                                  |
| `src/WinClose/CommandLine.cs`     | 命令行参数 |
| `src/WinClose/Automation.cs`      | 自动化设置、自启动、空闲检测 |
| `src/WinClose/Agent.cs`           | 后台代理：托盘图标、定期操作、空闲注销 |
| `src/WinClose/AutomationForm.cs`  | 自动化窗口 |
| `src/WinClose/ModernControls.cs`  | 自定义控件：按钮、分段开关、数字框、深色菜单          |
| `src/WinClose/Theme.cs`           | 颜色、字体、图标（Segoe Fluent Icons / MDL2）、DWM    |
| `docs/help/`         | CHM 帮助（英文）：源文件、截图、`build.ps1` → `docs/WinClose.chm`（应用中按 F1） |
| `tests/WinClose.Tests/` | 单元测试（xUnit），运行 `dotnet test` |

## 许可证

[MIT](LICENSE) © 2026 Adam Skowroński
