<p align="center">
  <img src="logo.png" alt="Clickwright" width="128" height="128">
</p>

<h1 align="center">Clickwright</h1>

<p align="center">
  Autoclicker und Makro-Rekorder für Windows.<br>
  Klicks mit Maus und Tastatur, Aufzeichnung von Aktionen und Mausbewegungen, Pfad-Editor.
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe"><img src="https://img.shields.io/badge/Download-Clickwright.exe-3b82f6?style=for-the-badge&logo=windows&logoColor=white" alt="Herunterladen"></a>
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml"><img src="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml/badge.svg" alt="CI"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest"><img src="https://img.shields.io/github/v/release/Lexxxxxxa/Clickwright?include_prereleases" alt="Release"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases"><img src="https://img.shields.io/github/downloads/Lexxxxxxa/Clickwright/total" alt="Downloads"></a> <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?logo=windows" alt="Windows"> <img src="https://img.shields.io/badge/.NET-11-512bd4?logo=dotnet" alt=".NET 11"> <a href="../LICENSE.txt"><img src="https://img.shields.io/github/license/Lexxxxxxa/Clickwright" alt="MIT-Lizenz"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> · <b>Deutsch</b> · <a href="README.uk.md">Українська</a> · <a href="README.ru.md">Русский</a>
</p>

<p align="center">
  <img src="clicker.png" alt="Tab Click" width="300">
  &nbsp;&nbsp;
  <img src="macros.png" alt="Tab Macro mit dem Pfad-Editor" width="460">
</p>

<p align="center">
  <sub>Die Screenshots zeigen die englische Oberfläche. Die Namen der Tabs und Schaltflächen unten beziehen sich darauf.</sub>
</p>

## Funktionen

| | |
|---|---|
| **Autoclicker** | Maus oder Tastatur, Maustaste, Einfach-, Doppelklick oder Halten, aktueller Cursor oder fester Punkt, feste Anzahl an Wiederholungen oder endlos |
| **Genaues Intervall** | Stunden, Minuten, Sekunden und Millisekunden |
| **Makros** | Schritte: Klick, Taste, Pause, Bewegung. Von Hand hinzufügen oder aufzeichnen. Beliebig viele Makros |
| **Mausbewegung aufzeichnen** | Der Pfad wird zwischen den Klicks aufgezeichnet und mit derselben Geschwindigkeit abgespielt |
| **Pfad-Editor** | Bewegungsdauer, Genauigkeit (Ausdünnen der Punkte) und Ersetzen des Pfads durch eine gerade Linie, mit Vorschau der Kurve |
| **Hotkeys** | Start und Stopp (standardmäßig F2), Schritte aufzeichnen (standardmäßig F8) und eine eigene Starttaste für jedes Makro |
| **Sprachen** | English, Deutsch, Русский, Українська |
| **Designs** | Drei Designs, die Titelleiste des Fensters passt sich dem Design an |
| **Tray** | In den Infobereich minimieren, mit Windows starten, Schutz vor einem zweiten Start |
| **Keine Installation** | Eine einzelne `.exe`, .NET wird nicht benötigt |

## Herunterladen

Neueste Version: **[Clickwright.exe](https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe)**. Alle Versionen findest du unter [Releases](https://github.com/Lexxxxxxa/Clickwright/releases).

> [!NOTE]
> Beim ersten Start zeigt Windows SmartScreen möglicherweise eine Warnung, weil die Datei nicht mit einem Zertifikat signiert ist. Klicke auf **„Weitere Informationen“** und dann auf **„Trotzdem ausführen“**.

## So wird es benutzt

### Click

Wähle das Intervall, die Eingabeart (Maus oder Tastatur), Taste und Klickart, Position und Anzahl der Wiederholungen. Drücke **Start** oder die Start-/Stopp-Taste. Das funktioniert auch bei minimiertem Fenster.

### Macro

1. Erstelle ein Makro mit der Schaltfläche **+**.
2. Füge Schritte von Hand mit **Add step** hinzu, oder drücke **Record steps** (standardmäßig F8), führe deine Aktionen aus und drücke dieselbe Taste noch einmal.
3. Ist **Record mouse movement** eingeschaltet, wird auch die Mausbewegung aufgezeichnet.
4. Wähle einen Bewegungsschritt aus, rechts erscheint der Pfad-Editor: Dauer, Genauigkeit und **Replace with straight line**.
5. Lege die Anzahl der Wiederholungen fest und, wenn du möchtest, eine eigene Taste zum Starten des Makros.

Die Aufzeichnung beginnt nur, wenn du sie selbst startest.

### Settings

Sprache, Design, Hotkeys, Tray und Autostart.

<details>
<summary>Wo die Einstellungen gespeichert werden</summary>

Einstellungen und Makros liegen in `%APPDATA%\Clickwright\settings.json`. Um alles zurückzusetzen, schließe die App und lösche die Datei oder benenne sie um.

</details>

## Aus dem Quellcode bauen

Du brauchst Windows und das [.NET SDK](https://dotnet.microsoft.com/download) 11.

```
git clone https://github.com/Lexxxxxxa/Clickwright.git
cd Clickwright
dotnet build
dotnet test
dotnet run --project src/Clickwright.App
```

<details>
<summary>Projektstruktur</summary>

| Projekt | Inhalt |
|---|---|
| `Clickwright.Core` | Makro-Modell, Klick- und Wiedergabe-Engines, Pfad-Editor, verzögertes Speichern. Keine Abhängigkeit von Windows, durch Tests abgedeckt |
| `Clickwright.Infrastructure` | Eingabe, Eingabeaufzeichnung, Hotkeys und Speicherung der Einstellungen für Windows |
| `Clickwright.App` | WPF-Oberfläche (MVVM, CommunityToolkit.Mvvm), Lokalisierung, Designs, Tray |
| `Clickwright.Core.Tests` | xUnit-Tests |

Die Releases baut GitHub Actions: Ein Tag `v*` erzeugt eine eigenständige `Clickwright.exe` für win-x64 und veröffentlicht sie unter Releases.

</details>

## Über dieses Projekt

Clickwright ist ein Übungsprojekt. Ich habe es gebaut, um mich in Clean Code zu erproben und gute Programmierpraxis so konsequent wie möglich anzuwenden: kleine, klar abgegrenzte Typen, ein Typ pro Datei, ein Kern ohne Abhängigkeit von Windows oder der Oberfläche, Unit-Tests, kleine Pull Requests und CI bei jeder Änderung.

Ich bin sicher, dass es Fehler gibt und manches besser gelöst werden kann. Wenn du etwas findest, [eröffne bitte ein Issue](https://github.com/Lexxxxxxa/Clickwright/issues) und beschreibe das Problem oder deinen Hinweis. Ich möchte es selbst beheben, denn der Sinn dieses Projekts ist, als Entwickler zu lernen und zu wachsen. Bitte melde deshalb Probleme, statt Pull Requests mit Korrekturen zu schicken. Ich bin offen für Kritik und diskutiere gern jede Entscheidung im Code. Vielen Dank im Voraus an alle, die sich die Zeit nehmen!

## Lizenz

[MIT](../LICENSE.txt) © 2026 Lexxxxxxa