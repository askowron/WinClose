[English](README.md) | [Polski](README.pl.md) | [Deutsch](README.de.md) | **Français** | [Español](README.es.md) | [Italiano](README.it.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [中文](README.zh.md) | [日本語](README.ja.md)

# WinClose

Une petite application Windows Forms pour planifier un arrêt, un redémarrage ou une déconnexion **forcés** de Windows à une heure donnée ou après un délai.

## Fonctionnalités

- **Action :** arrêt, redémarrage, déconnexion ou mise en veille.
- **Mode :**
  - *À une heure* : une heure précise. Si elle est déjà passée aujourd'hui, l'action a lieu demain.
  - *Après un délai* : heures et minutes (jusqu'à 99 h 59 min).
- **Choix rapide :** 15 min, 30 min, 1 h, 2 h.
- **Fenêtre de compte à rebours :** une petite fenêtre toujours au premier plan, en bas à droite. Elle affiche le temps restant et une barre de progression, et passe au rouge dans la dernière minute. On peut la déplacer. Alt+F4 ne la ferme pas ; on ne peut annuler qu'avec *Annuler* et une confirmation.
- **Écran de veille « pluie de code » :** pendant le compte à rebours, un effet plein écran de caractères qui tombent, avec le temps restant au centre. Lancement par le bouton écran de la fenêtre de compte à rebours, ou automatiquement après N minutes d'inactivité si l'option est activée dans la fenêtre principale. Le bouton ✕ du cadre ou la touche Échap ramène au bureau (bouger la souris affiche seulement le pointeur) ; le compte à rebours continue. Avec N = 0, il démarre dès le début du compte à rebours.
- **10 langues :** English, Polski, Deutsch, Français, Español, Italiano, Português, Русский, 中文, 日本語.
- Thème sombre, coins arrondis (Windows 11) et prise en charge des écrans haute résolution (DPI).

> ⚠️ Les applications ouvertes sont fermées **sans enregistrer** (`/f`).

## Langue

Par défaut, l'application utilise la langue d'affichage de Windows (l'anglais si elle n'est pas prise en charge). Le bouton 🌐 en haut à droite permet de choisir une langue dans la liste. Le choix est enregistré dans `HKCU\Software\WinClose` (valeur `Language`). *Langue du système* le supprime.

Pour un seul lancement, on peut aussi imposer la langue en ligne de commande :

```sh
WinClose.exe --lang fr
```

## Automatisation

Le bouton **Automatisation** en bas de la fenêtre principale (ou `WinClose.exe --automation`) ouvre une fenêtre avec :

- **Actions récurrentes** – arrêt, redémarrage, déconnexion ou mise en veille à une heure fixe certains jours de la semaine, avec un compte à rebours 1 à 60 minutes avant (encore annulable pour ce jour-là).
- **Déconnecter si inactif** – après N minutes sans souris ni clavier, un compte à rebours apparaît ; toute action l'annule automatiquement.

Tant que l'automatisation est active, WinClose tourne dans la zone de notification et démarre avec Windows (`HKCU\...\Run`, sans droits administrateur). Tout désactiver supprime l'icône et l'entrée de démarrage. Une action récurrente manquée (ordinateur éteint, personne connecté) est ignorée pour ce jour.

## Ligne de commande

```sh
WinClose.exe [action] [time] [options]
```

| Paramètre | Description |
|---|---|
| `shutdown` \| `s`, `restart` \| `r`, `logoff` \| `l`, `sleep` \| `z` | Action |
| `--at HH:mm` | À une heure précise (demain si elle est passée) |
| `--in <duration>` | Après un délai : `90` (minutes), `45m`, `1h30m`, `2h`, `1d2h`, `90s`, `1:30` |
| `HH:mm` / `<duration>` | L'heure peut aussi être donnée sans option : une valeur avec `:` est une heure, toute autre un délai |
| `--no-window` | Planifier et quitter sans fenêtre de compte à rebours (arrêt / redémarrage uniquement) |
| `--cancel` \| `-a` | Annuler un arrêt / redémarrage planifié |
| `--lang <code>` | Langue pour ce lancement : `en pl de fr es it pt ru zh ja` |
| `--automation` | Ouvrir la fenêtre d'automatisation |
| `--background` | Lancer l'agent d'automatisation dans la zone de notification (ajouté automatiquement au démarrage) |
| `--help` \| `-h` \| `/?` | Afficher l'aide |

Avec une action et une heure, le compte à rebours démarre aussitôt. Avec un seul des deux, la fenêtre de réglages s'ouvre pré-remplie. Lancé depuis `cmd` / PowerShell, les messages s'affichent dans la console, sinon dans une boîte de dialogue. Codes de sortie : `0` OK, `1` erreur de `shutdown.exe`, `2` paramètres invalides. L'aide et les messages de console sont en anglais.

```sh
WinClose.exe shutdown 22:30
WinClose.exe restart --in 45m
WinClose.exe logoff 1h30m --lang en
WinClose.exe s 2h --no-window
WinClose.exe --cancel
```

## Fonctionnement

L'application utilise l'outil `shutdown.exe` intégré à Windows :

| Action        | Commande                           | Exécutée par                    |
|---------------|------------------------------------|---------------------------------|
| Arrêt         | `shutdown /s /f /t <sec> /d p:0:0` | Windows (planifié aussitôt)     |
| Redémarrage   | `shutdown /r /f /t <sec> /d p:0:0` | Windows (planifié aussitôt)     |
| Déconnexion   | `shutdown /l /f`                   | WinClose, à l'échéance          |
| Mise en veille | `SetSuspendState` (powrprof.dll)   | WinClose, à l'échéance          |
| Annulation    | `shutdown /a`                      | —                               |

- L'arrêt et le redémarrage sont planifiés par Windows lui-même : ils ont lieu même si WinClose est fermé. Si le système tourne encore 15 s après l'échéance, l'application force à nouveau l'action.
- `shutdown /l` ne prend pas en charge de délai, donc WinClose effectue lui-même la déconnexion. WinClose doit rester ouvert jusqu'à la fin du compte à rebours.
- La mise en veille est aussi effectuée par WinClose lui-même (`shutdown.exe` ne sait pas mettre l'ordinateur en veille). Les applications restent ouvertes ; au réveil, WinClose revient à la fenêtre principale.

## Téléchargement

Les versions prêtes à l'emploi sont sur la page [Releases](https://github.com/askowron/WinClose/releases/latest) : `WinClose-…-win-x64.zip` nécessite le .NET 10 Desktop Runtime, `…-self-contained.zip` fonctionne sans installer .NET. Une nouvelle version (1.0.N) est créée automatiquement par GitHub Actions à chaque push sur `master`.

## Prérequis

- Windows 10 / 11
- [SDK .NET 10](https://dotnet.microsoft.com/download)

## Compilation et lancement

```sh
dotnet build -c Release
bin\Release\net10.0-windows\WinClose.exe
```

ou directement :

```sh
dotnet run -c Release
```

## Structure du projet

| Fichier              | Contenu                                                           |
|----------------------|-------------------------------------------------------------------|
| `Program.cs`         | Point d'entrée, choix de la langue                                |
| `MainForm.cs`        | Fenêtre de réglages : action, mode, heure, résumé, menu de langue |
| `CountdownForm.cs`   | Fenêtre de compte à rebours dans le coin de l'écran               |
| `DigitalRain.cs`     | Écran de veille plein écran « pluie de code » |
| `ShutdownService.cs` | `PowerAction` et wrapper de `shutdown.exe`                        |
| `Strings.cs`         | Textes de l'interface dans toutes les langues                     |
| `Settings.cs`        | Réglages enregistrés (registre)                                   |
| `CommandLine.cs`     | Paramètres de ligne de commande |
| `Automation.cs`      | Réglages d'automatisation, démarrage auto, détection d'inactivité |
| `Agent.cs`           | Agent en arrière-plan : icône, actions récurrentes, déconnexion si inactif |
| `AutomationForm.cs`  | Fenêtre d'automatisation |
| `ModernControls.cs`  | Contrôles personnalisés : bouton, sélecteur, compteur, menu       |
| `Theme.cs`           | Couleurs, polices, icônes (Segoe Fluent Icons / MDL2), DWM        |
| `docs/help/`         | Aide CHM (anglais) : sources, captures, `build.ps1` → `docs/WinClose.chm` (F1 dans l'appli) |
