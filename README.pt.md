[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | [Français](README.fr.md) | [Español](README.es.md) | [Italiano](README.it.md) | **Português** | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

Um pequeno aplicativo Windows Forms para agendar o desligamento, a reinicialização ou o encerramento de sessão **forçados** do Windows em um horário definido ou após um tempo.

## Recursos

- **Ação:** desligar, reiniciar, sair ou suspender.
- **Modo:**
  - *Em um horário*: um horário específico. Se hoje ele já passou, a ação acontece amanhã.
  - *Após um tempo*: horas e minutos (até 99 h 59 min).
- **Escolha rápida:** 15 min, 30 min, 1 h, 2 h.
- **Janela de contagem regressiva:** uma pequena janela sempre visível no canto inferior direito. Ela mostra o tempo restante e uma barra de progresso, e fica vermelha no último minuto. Dá para arrastá-la. Alt+F4 não a fecha; só é possível cancelar com *Cancelar* e uma confirmação.
- **Proteção de tela “chuva digital”:** durante a contagem regressiva, um efeito em tela cheia de caracteres caindo, com o tempo restante no centro. Inicia pelo botão de tela na janela de contagem ou automaticamente após N minutos de inatividade, se a opção estiver ativada na janela principal. O botão ✕ no quadro ou a tecla Esc volta à área de trabalho (mover o mouse só mostra o ponteiro); a contagem continua. Com N = 0 inicia assim que a contagem começa.
- **10 idiomas:** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Tema escuro, cantos arredondados (Windows 11) e suporte a telas de alta resolução (DPI).

> ⚠️ Os aplicativos abertos são fechados **sem salvar** (`/f`).

## Idioma

Por padrão, o aplicativo usa o idioma de exibição do Windows (inglês, se não for compatível). O botão 🌐 no canto superior direito permite escolher um idioma na lista. A escolha é salva em `HKCU\Software\WinClose` (valor `Language`). *Idioma do sistema* a remove.

Para uma única execução, também é possível forçar o idioma pela linha de comando:

```sh
WinClose.exe --lang pt
```

## Automação

O botão **Automação** na parte de baixo da janela principal (ou `WinClose.exe --automation`) abre uma janela com:

- **Ações recorrentes** – desligar, reiniciar, sair ou suspender em um horário fixo nos dias escolhidos, com contagem de aviso 1–60 minutos antes (ainda dá para cancelar naquele dia).
- **Sair por inatividade** – após N minutos sem mouse ou teclado aparece uma contagem; qualquer atividade a cancela automaticamente.

Com a automação ativa, o WinClose fica na área de notificação e inicia com o Windows (`HKCU\...\Run`, sem direitos de administrador). Desativando tudo, o ícone e a entrada de inicialização são removidos. Uma ação recorrente perdida (computador desligado, ninguém conectado) é ignorada naquele dia.

## Linha de comando

```sh
WinClose.exe [action] [time] [options]
```

| Parâmetro | Descrição |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Ação |
| `--at HH:mm` | Em um horário (amanhã, se já passou) |
| `--in <duration>` | Após um tempo: `90` (minutos), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | O horário também pode ser informado sem opção: um valor com `:` é um horário, qualquer outro é um atraso |
| `--no-window` | Agendar e sair sem a janela de contagem (só desligamento / reinicialização) |
| `--cancel` \| `-a` | Cancelar um desligamento / reinicialização agendado |
| `--lang <code>` | Idioma para esta execução: `en pl de fr es it pt ru zh ja` |
| `--automation` | Abrir a janela de automação |
| `--background` | Executar o agente de automação na área de notificação (adicionado à inicialização automaticamente) |
| `--help` \| `-h` \| `/?` | Mostrar a ajuda |

Com uma ação e um horário, a contagem começa na hora. Com apenas um dos dois, a janela de configurações abre já preenchida. Executado pelo `cmd` / PowerShell, as mensagens aparecem no console; caso contrário, em uma caixa de mensagem. Códigos de saída: `0` OK, `1` erro do `shutdown.exe`, `2` parâmetros inválidos. A ajuda e as mensagens do console estão em inglês.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Como funciona

O aplicativo usa a ferramenta `shutdown.exe` do Windows:

| Ação              | Comando                            | Quem executa                   |
|-------------------|------------------------------------|--------------------------------|
| Desligamento      | `shutdown /s /f /t <seg> /d p:0:0` | Windows (agendado na hora)     |
| Reinicialização   | `shutdown /r /f /t <seg> /d p:0:0` | Windows (agendado na hora)     |
| Sair              | `shutdown /l /f`                   | WinClose, quando o tempo acaba |
| Suspender         | `SetSuspendState` (powrprof.dll)   | WinClose, quando o tempo acaba |
| Cancelamento      | `shutdown /a`                      | —                              |

- O desligamento e a reinicialização são agendados pelo próprio Windows, então acontecem mesmo que o WinClose seja fechado. Se o sistema ainda estiver ligado 15 s após o prazo, o aplicativo força a ação de novo.
- `shutdown /l` não aceita atraso, por isso o próprio WinClose encerra a sessão. O WinClose precisa ficar aberto até o fim da contagem.
- A suspensão também é feita pelo próprio WinClose (`shutdown.exe` não consegue suspender o computador). Os aplicativos continuam abertos; ao retomar, o WinClose volta à janela principal.

## Download

As versões prontas estão em [Releases](https://github.com/askowron/WinClose/releases/latest): `WinClose-…-win-x64.zip` requer o .NET 10 Desktop Runtime, `…-self-contained.zip` funciona sem instalar o .NET. O GitHub Actions cria automaticamente uma nova versão (1.0.N) a cada push para `master`.

## Requisitos

- Windows 10 / 11
- [SDK do .NET 10](https://dotnet.microsoft.com/download)

## Compilar e executar

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

ou diretamente:

```sh
dotnet run -c Release
```

## Estrutura do projeto

| Arquivo              | Conteúdo                                                           |
|----------------------|--------------------------------------------------------------------|
| `Program.cs`         | Ponto de entrada, escolha do idioma                                |
| `MainForm.cs`        | Janela de configurações: ação, modo, horário, resumo, menu de idioma |
| `CountdownForm.cs`   | Janela de contagem regressiva no canto da tela                     |
| `DigitalRain.cs`     | Proteção de tela em tela cheia “chuva digital” |
| `ShutdownService.cs` | `PowerAction` e wrapper do `shutdown.exe`                          |
| `Strings.cs`         | Textos da interface em todos os idiomas                            |
| `Settings.cs`        | Configurações salvas (registro)                                    |
| `CommandLine.cs`     | Parâmetros de linha de comando |
| `Automation.cs`      | Configurações de automação, inicialização, detecção de inatividade |
| `Agent.cs`           | Agente em segundo plano: ícone, ações recorrentes, saída por inatividade |
| `AutomationForm.cs`  | Janela de automação |
| `ModernControls.cs`  | Controles próprios: botão, seletor, contador, menu escuro          |
| `Theme.cs`           | Cores, fontes, ícones (Segoe Fluent Icons / MDL2), DWM             |
| `docs/help/`         | Ajuda CHM (inglês): fontes, capturas, `build.ps1` → `docs/WinClose.chm` (F1 no app) |
