<div align="center">

<img src="images/Pulse-Island-Header.png" width="100%" alt="Pulse Island - Your music, always in reach.">

**Control your music without switching windows.**

A floating Windows player with optional weather and a smaller layout for games.

<a href="https://github.com/Jofniy/Pulse-Island/releases/latest/download/Pulse-Island-Windows-x64.zip"><img src="images/download.svg" width="288" alt="Download the latest Pulse Island ZIP for Windows x64"></a>

[Release notes & checksum](https://github.com/Jofniy/Pulse-Island/releases/latest) · [Settings](#customize-your-island) · [Build from source](#build-from-source) · [MIT license](LICENSE)

</div>

![Desktop and in-game views of Pulse Island during playback and while idle](images/Pulse-Island-Games.png)

## Get started

1. **[Download the latest ZIP](https://github.com/Jofniy/Pulse-Island/releases/latest/download/Pulse-Island-Windows-x64.zip)**, choose **Extract All**, then open **PulseIsland.exe**.
2. Start a track in Spotify or a compatible browser. Minimize the player and look at the top center of your screen.
3. Click the artwork or title to expand the island. Right-click the island or tray icon for **Settings**.

Requires Windows 10 version 1809 or later or Windows 11, x64, with .NET Framework 4.8. The portable app is unsigned, so Windows may show an unknown publisher warning.

## Quick controls

| To do this | Use this control |
| --- | --- |
| Seek through a track | Drag either progress bar when the player supports seeking. |
| Change Windows volume | Expand the island and use the slider or mouse wheel. Click the speaker to mute. |
| Collapse the player | Press **Esc**, click outside, or move away for six seconds. |
| Click through the idle island | Hold **Alt** while hovering over it. |
| Switch players | Right-click and choose **Media source**. |
| Check the weather | Click the idle island and choose a city. |

## Customize your island

Open **Settings** from the island or tray icon. Changes save automatically.

| Tab | What you can change |
| --- | --- |
| Layout | Top or bottom placement, size, width, transparency and edge distance |
| General | City weather, 12/24-hour clock, Liquid Glass, settings animations, player focus, equalizer speed, startup and updates |
| Game mode | A smaller, quieter layout for games, custom executables and text-only lyrics |
| Lyrics | Position, font size, line count and background transparency. Hold **Alt** to fade the overlay anywhere. |

<div align="center">
<img src="images/General.png" width="40%" alt="General settings in Liquid Glass">
<img src="images/Lyrics.png" width="40%" alt="Lyrics settings in Liquid Glass">
</div>

Lyrics are optional. When enabled, Pulse Island sends media titles, artists and durations to LRCLIB for matching. City search and weather use Open-Meteo. [Full guide and privacy details](src/README.md)

## Updates

Upgrading from 1.0? Exit Pulse Island and replace the old executable with the latest download. From 1.1 onward, use **Settings > General > Check now** to check GitHub and install available updates.

## Build from source

From the repository root in Windows PowerShell, run

```powershell
.\src\Build.ps1
```

The script uses the built-in .NET Framework 4.8 compiler and WPF on 64-bit Windows. It writes `src\PulseIsland.exe` by default. Use `-Destination` to choose another output path.

<!-- Release checklist: Attach Pulse-Island-Windows-x64.zip to each new latest release. Keep this exact filename for the download button. -->
