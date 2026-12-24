<p align="center">
  <img src="docs/logo.png" alt="Clickwright" width="128" height="128">
</p>

<h1 align="center">Clickwright</h1>

<p align="center">
  Auto clicker and macro recorder for Windows.<br>
  Mouse and keyboard clicks, action and mouse movement recording, path editor.
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe"><img src="https://img.shields.io/badge/Download-Clickwright.exe-3b82f6?style=for-the-badge&logo=windows&logoColor=white" alt="Download"></a>
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml"><img src="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml/badge.svg" alt="CI"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest"><img src="https://img.shields.io/github/v/release/Lexxxxxxa/Clickwright?include_prereleases" alt="Release"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases"><img src="https://img.shields.io/github/downloads/Lexxxxxxa/Clickwright/total" alt="Downloads"></a> <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?logo=windows" alt="Windows"> <img src="https://img.shields.io/badge/.NET-11-512bd4?logo=dotnet" alt=".NET 11"> <a href="LICENSE.txt"><img src="https://img.shields.io/github/license/Lexxxxxxa/Clickwright" alt="MIT License"></a>
</p>

<p align="center">
  <b>English</b> · <a href="docs/README.de.md">Deutsch</a> · <a href="docs/README.uk.md">Українська</a> · <a href="docs/README.ru.md">Русский</a>
</p>

<p align="center">
  <img src="docs/clicker.png" alt="Click tab" width="300">
  &nbsp;&nbsp;
  <img src="docs/macros.png" alt="Macro tab with the path editor" width="460">
</p>

## Features

| | |
|---|---|
| **Auto clicker** | Mouse or keyboard, mouse button, single, double or hold click, current cursor or a fixed point, a set number of repeats or endless |
| **Precise interval** | Hours, minutes, seconds and milliseconds |
| **Macros** | Steps: click, key, pause, move. Add them by hand or record them. Make as many macros as you like |
| **Mouse movement recording** | The path is recorded between clicks and played back at the same speed |
| **Path editor** | Movement time, accuracy (point thinning) and replacing the path with a straight line, with a curve preview |
| **Hotkeys** | Start and stop (F2 by default), record steps (F8 by default) and a separate start key for each macro |
| **Languages** | English, Deutsch, Русский, Українська |
| **Themes** | Three themes, the window title bar follows the theme |
| **Tray** | Minimize to tray, start with Windows, protection against a second launch |
| **No installation** | A single `.exe`, no .NET needed |

## Download

Latest version: **[Clickwright.exe](https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe)**. All versions are in [Releases](https://github.com/Lexxxxxxa/Clickwright/releases).

> [!NOTE]
> On the first launch Windows SmartScreen may show a warning, because the file is not signed with a certificate. Click **"More info"**, then **"Run anyway"**.

## How to use

### Click

Choose the interval, input type (mouse or keyboard), button and click type, position and number of repeats. Press **Start** or the start and stop key. It also works while the window is minimized.

### Macro

1. Create a macro with the **+** button.
2. Add steps by hand with **Add step**, or press **Record steps** (F8 by default), do your actions and press the same key again.
3. With **Record mouse movement** turned on, mouse movement is recorded too.
4. Select a movement step and the path editor appears on the right: time, accuracy and **Replace with straight line**.
5. Set the number of repeats and, if you want, your own key to start the macro.

Recording only starts when you start it yourself.

### Settings

Language, theme, hotkeys, tray and autostart.

<details>
<summary>Where settings are stored</summary>

Settings and macros are stored in `%APPDATA%\Clickwright\settings.json`. To reset everything, close the app and delete or rename this file.

</details>

## Build from source

You need Windows and the [.NET SDK](https://dotnet.microsoft.com/download) 11.

```
git clone https://github.com/Lexxxxxxa/Clickwright.git
cd Clickwright
dotnet build
dotnet test
dotnet run --project src/Clickwright.App
```

<details>
<summary>Project structure</summary>

| Project | What is inside |
|---|---|
| `Clickwright.Core` | Macro model, click and playback engines, path editor, delayed saving. No Windows dependencies, covered by tests |
| `Clickwright.Infrastructure` | Input, input recording, hotkeys and settings storage for Windows |
| `Clickwright.App` | WPF interface (MVVM, CommunityToolkit.Mvvm), localization, themes, tray |
| `Clickwright.Core.Tests` | xUnit tests |

Releases are built by GitHub Actions: a `v*` tag builds a self-contained win-x64 `Clickwright.exe` and publishes it to Releases.

</details>

## About this project

Clickwright is a practice project. I built it to test myself in clean code and to follow good programming practices as closely as I can: small focused types, one type per file, a core that does not depend on Windows or the interface, unit tests, small pull requests and CI on every change.

I am sure there are mistakes and things that could be done better. If you find one, please [open an issue](https://github.com/Lexxxxxxa/Clickwright/issues) and describe the problem or your advice. I would like to fix it myself, because the point of this project is to learn and grow as a developer, so please report problems rather than sending pull requests with fixes. I am open to criticism and glad to discuss any decision in the code. Thank you in advance to everyone who takes the time!

## License

[MIT](LICENSE.txt) © 2026 Lexxxxxxa