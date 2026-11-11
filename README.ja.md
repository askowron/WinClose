[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | **日本語**

# WinClose

指定した時刻、または一定時間後に Windows を**強制的に**シャットダウン・再起動・サインアウトする小さな Windows Forms アプリです。

## 機能

- **操作:** シャットダウン、再起動、サインアウト、スリープ。
- **時間モード:**
  - *時刻を指定*: 特定の時刻。今日すでに過ぎている場合は翌日に実行します。
  - *時間を指定*: 時間と分（最大 99 時間 59 分）。
- **クイック選択:** 15 分、30 分、1 時間、2 時間。
- **カウントダウン ウィンドウ:** 画面右下に常に最前面で表示される小さなウィンドウ。残り時間と進行状況バーを表示し、最後の 1 分で赤色に変わります。ドラッグで移動できます。Alt+F4 では閉じられず、*キャンセル* と確認でのみ取り消せます。
- **デジタルレイン画面：** カウントダウン中、落ちてくる文字の全画面エフェクトと中央に残り時間を表示します。カウントダウン ウィンドウの画面ボタンで起動するか、メイン ウィンドウでオプションをオンにすると N 分間操作がないときに自動で起動します。時間枠の ✕ をクリックするか Esc キーでデスクトップに戻り（マウスを動かすとポインターが表示されるだけです）、カウントダウンは続きます。N を 0 にするとカウントダウン開始と同時に起動します。
- **10 言語:** English、Polski、Deutsch、Français、Español、Italiano、Português、Русский、中文、日本語。
- ダーク テーマ、角丸（Windows 11）、高 DPI 対応。

> ⚠️ 開いているアプリは**保存されずに**閉じられます（`/f`）。

## 言語

既定では Windows の表示言語を使用します（未対応の場合は英語）。右上の 🌐 ボタンから一覧で言語を選べます。選択は `HKCU\Software\WinClose`（値 `Language`）に保存され、*システムの言語* を選ぶと削除されます。

1 回の起動だけ、コマンド ラインで言語を指定することもできます:

```sh
WinClose.exe --lang ja
```

## 自動化

メイン ウィンドウ下部の **自動化** ボタン（または `WinClose.exe --automation`）で、次の機能を持つウィンドウが開きます:

- **定期的な操作** – 選んだ曜日の決まった時刻にシャットダウン・再起動・サインアウト・スリープ。1～60 分前にカウントダウンが表示され、その日の分は取り消せます。
- **操作がない場合にサインアウト** – マウスやキーボードの操作が N 分ないとカウントダウンが表示され、何か操作すると自動的に取り消されます。

自動化が有効な間、WinClose は通知領域で動作し、Windows と一緒に起動します（`HKCU\...\Run`、管理者権限は不要）。すべてオフにするとアイコンとスタートアップ登録が削除されます。実行できなかった定期操作（電源オフ、未サインイン）はその日はスキップされます。

## コマンド ライン

```sh
WinClose.exe [action] [time] [options]
```

| パラメーター | 説明 |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | 操作 |
| `--at HH:mm` | 指定した時刻（過ぎている場合は翌日） |
| `--in <duration>` | 一定時間後: `90`（分）、`45m`、`1h30m`、`2h`、`1d2h`、`90s`、`1:30` |
| `HH:mm` / `<duration>` | 時間はオプションなしでも指定できます: `:` を含む値は時刻、それ以外は待ち時間 |
| `--no-window` | 予約してカウントダウン ウィンドウなしで終了（シャットダウン / 再起動のみ） |
| `--cancel` \| `-a` | 予約済みのシャットダウン / 再起動を取り消す |
| `--lang <code>` | この起動での言語: `en pl de fr es it pt ru zh ja` |
| `--automation` | 自動化ウィンドウを開く |
| `--background` | 通知領域で自動化エージェントを実行（スタートアップに自動登録） |
| `--help` \| `-h` \| `/?` | ヘルプを表示 |

操作と時間の両方を指定すると、すぐにカウントダウンが始まります。どちらか一方だけの場合は、値が入力された設定ウィンドウが開きます。`cmd` / PowerShell から実行するとメッセージはコンソールに、それ以外ではメッセージ ボックスに表示されます。終了コード: `0` 成功、`1` `shutdown.exe` のエラー、`2` 不正なパラメーター。ヘルプとコンソール メッセージは英語です。

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## 仕組み

アプリは Windows 標準の `shutdown.exe` を使用します:

| 操作           | コマンド                           | 実行するもの               |
|----------------|------------------------------------|----------------------------|
| シャットダウン | `shutdown /s /f /t <秒> /d p:0:0`  | Windows（すぐに予約）      |
| 再起動         | `shutdown /r /f /t <秒> /d p:0:0`  | Windows（すぐに予約）      |
| サインアウト   | `shutdown /l /f`                   | WinClose（時間になった時） |
| スリープ     | `SetSuspendState` (powrprof.dll)   | WinClose（時間になった時） |
| キャンセル     | `shutdown /a`                      | —                          |

- シャットダウンと再起動は Windows 自身が予約するため、WinClose を閉じても実行されます。予定時刻の 15 秒後もシステムが動作している場合、アプリが再度強制実行します。
- `shutdown /l` は遅延に対応していないため、サインアウトは WinClose 自身が行います。カウントダウンが終わるまで WinClose を起動しておく必要があります。
- スリープも WinClose 自身が実行します（`shutdown.exe` ではスリープできません）。開いているアプリはそのまま残り、復帰後 WinClose はメイン ウィンドウに戻ります。

## ダウンロード

ビルド済みファイルは [Releases](https://github.com/askowron/WinClose/releases/latest) ページにあります。`WinClose-…-win-x64.zip` には .NET 10 Desktop Runtime が必要で、`…-self-contained.zip` は .NET をインストールせずに動作します。`master` へ push するたびに GitHub Actions が新しいリリース（バージョン 1.0.N）を自動作成します。

## 必要環境

- Windows 10 / 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## ビルドと実行

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

または直接:

```sh
dotnet run -c Release
```

## プロジェクト構成

| ファイル             | 内容                                                       |
|----------------------|------------------------------------------------------------|
| `Program.cs`         | エントリ ポイント、言語の選択                              |
| `MainForm.cs`        | 設定ウィンドウ: 操作、モード、時間、概要、言語メニュー     |
| `CountdownForm.cs`   | 画面隅のカウントダウン ウィンドウ                          |
| `DigitalRain.cs`     | 全画面のデジタルレイン スクリーンセーバー |
| `ShutdownService.cs` | `PowerAction` と `shutdown.exe` のラッパー                 |
| `Strings.cs`         | 全言語の UI テキスト                                       |
| `Settings.cs`        | 保存された設定（レジストリ）                               |
| `CommandLine.cs`     | コマンド ライン パラメーター |
| `Automation.cs`      | 自動化の設定、スタートアップ、無操作の検出 |
| `Agent.cs`           | バックグラウンド エージェント: トレイ アイコン、定期操作、無操作時のサインアウト |
| `AutomationForm.cs`  | 自動化ウィンドウ |
| `ModernControls.cs`  | 独自コントロール: ボタン、セグメント スイッチ、スピナー、ダーク メニュー |
| `Theme.cs`           | 色、フォント、アイコン（Segoe Fluent Icons / MDL2）、DWM   |
| `docs/help/`         | CHM ヘルプ（英語）: ソース、スクリーンショット、`build.ps1` → `docs/WinClose.chm`（アプリで F1） |
