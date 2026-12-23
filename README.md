<div align="center">

<img src="images/wordmark.svg" width="360" alt="Pulse Island">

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

Choose a monitor and edge from the right-click menu. Both settings tabs have a live preview and save changes automatically. **Reset sliders** only affects the current tab.

<div align="center">
<a href="images/Pulse-Island-Settings.png"><img src="images/Pulse-Island-Settings.png" width="40%" alt="General settings"></a>
&nbsp;&nbsp;
<a href="images/Pulse-Island-Game-Settings.png"><img src="images/Pulse-Island-Game-Settings.png" width="40%" alt="Game mode settings"></a>
</div>

**Game mode** switches layouts when a game has focus and restores your desktop layout when you switch away. If a game is missed, use **Settings → Game mode → Add .exe** and select the game executable.

<details>
<summary><strong>Desktop layout and startup</strong></summary>

- **Idle transparency** ranges from 0% (solid) to 95% (nearly clear). The preview shows the resting appearance. Hovering makes the pill slightly darker.
- **Island size** changes the whole island from 70% to 125% in 1% steps. The default is 100%.
- **Distance from top** moves the island in screen pixels. Its maximum leaves room for the expanded player. When you select **Position → Bottom center**, the slider adjusts the distance from the bottom of the work area instead. Each edge remembers its own value.
- **Start with Windows** launches the island when you sign in to your account. Turn it on to add a shortcut to your [Windows Startup folder](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows). Turn it off to remove that shortcut. If you move the executable, turn this setting off before moving it and back on from the new location.
- **Reset sliders** restores 100% size, 44% transparency and a 16 px gap at the top or a 6 px gap at the bottom. It leaves the switches unchanged.

Switches and transitions respect the Windows animation effects setting.

The island restores its position above other desktop windows after an app switch without taking keyboard focus. **Hide island** keeps it hidden until you show it again. Exclusive full-screen games and secure Windows screens can cover desktop overlays.

</details>

<details>
<summary><strong>Game settings and detection</strong></summary>

Open **Settings → Game mode**. Game mode is on by default. It applies to the idle pill and compact player while a game has focus. Clicking to expand temporarily restores the normal size and contrast while keeping the player at the game position. Switching away from the game restores your desktop settings.

Turning off **Enable game mode** switches back to the desktop appearance and locks the game sliders, **Reset sliders** on this tab and the **Custom games** list. Turn it back on to edit or use your saved game settings. The **General** tab remains editable.

- **Game transparency** ranges from 0% (solid) to 95% (nearly clear). It defaults to 60%.
- **Game size** ranges from 30% to 100% of the standard island. It defaults to 70%.
- **Distance from top** moves the island in screen pixels while a game has focus. When upgrading, it starts at your existing offset. The preview and island move as you drag. The upper limit leaves room for the expanded player. **Position → Bottom center** uses a separate game distance from the bottom. All three game sliders save independently of **General**.
- **Add .exe** lets you select one or more files without running them. Choose the program that owns the game window. Some launchers start a separate executable. Each selection matches its full path, so other copies with the same name are unaffected. If a game moves, add its new path. Use **×** to remove a rule and return to automatic detection. This leaves the file on disk.
- **Reset sliders** on this tab restores 70% size, 60% transparency and a gap of 16 px from the top or 6 px from the bottom. It keeps the custom games list and the desktop settings.

Detection uses the foreground window, common game locations and engines, available Windows game records, and full-screen behavior. Some windowed games may be missed, and some full-screen apps may be mistaken for games. With the app in focus, right-click the island and open **Game detection**. Check the executable shown there and select **Treat as game** or **Treat as regular app**. Choose **Automatic** to remove an override. Filename rules from older versions still apply to all locations unless a specific path overrides them.

</details>

<details>
<summary><strong>Playback and tray shortcuts</strong></summary>

Double-click **PulseIsland.exe**. A translucent pill appears at the top center of the main display. Hold **Alt** over the idle pill to let clicks pass through to the window underneath. Release Alt to restore the pill. The app has no installer. Automatic startup is off by default.

- Start playback in Spotify or a browser, then minimize it. The island grows to show the cover, track, artist, and playback buttons.
- Click the cover or track text to expand or collapse. Click outside or press Esc to collapse. Moving the pointer away for six seconds also closes the expanded view.
- Drag either progress bar to seek. If the player lacks a Previous command but permits seeking, Previous returns to the start.
- In the expanded view, drag the volume bar or use the mouse wheel to change **Windows output volume**. Click the speaker to mute or unmute.
- After you pause, the compact view stays for about six seconds with weather enabled or 20 seconds with it disabled. Right-click and select **Open player** to return to a paused track at any time.
- Right-click the pill or its notification-area icon to choose a media source, display or position, open settings, or hide or exit the app. A left click on the tray icon opens or collapses the player. Launching the executable again brings back a hidden island.

</details>

<details>
<summary><strong>Spotify, YouTube, SoundCloud and browser support</strong></summary>

Pulse Island uses the Windows system media controls. It follows the active player automatically. If two apps are playing, use **Media source** to select one or return to **Automatic**. The browser may publish multiple tabs as one source.

YouTube and SoundCloud work when the browser shares their playback with Windows. If a track is missing, start playback in the tab and check whether Windows shows the same track in its media controls. A player can omit cover art, seeking, track changes or duration, especially during ads and live streams. The bars animate during playback and do not capture audio.

</details>

<details>
<summary><strong>Weather and data sources</strong></summary>

Click the idle pill to open **Choose a city**. Type at least two letters, then select a result. The card shows the current condition, temperature in Celsius, city and country. Click again to collapse. Starting media playback brings back the player automatically.

Right-click the island or tray icon and select **Change city…** to pick another city. Uncheck **Weather when idle** to disable weather. Then the idle pill opens the player. Re-enable the setting to use your saved city again.

The app sends typed city searches to [Open-Meteo's city search](https://open-meteo.com/en/docs/geocoding-api), which uses GeoNames. Opening the weather card requests [Open-Meteo conditions](https://open-meteo.com/en/docs) for your chosen city's coordinates. It reuses the result for ten minutes. If a refresh fails, a recent cached reading may appear with its last refresh time. Weather data is provided by [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app rounds the temperature and translates weather codes into labels and icons.

</details>

<details>
<summary><strong>Privacy, local settings and removal</strong></summary>

The application reads playback information and artwork from Windows. It saves no listening history. Display, position, size, transparency, edge distances, game mode and any custom game rules are saved in `%LOCALAPPDATA%\Pulse Island\Layout.txt`. Game detection runs locally. Only executable paths or names you explicitly mark are saved. Weather preferences and the selected city are stored in `Weather.json` in the same folder. There is no automatic location lookup. The app makes no weather requests while weather is disabled. To remove the app, turn off **Start with Windows**, exit from the menu and delete the executable.

</details>

## Build from source

From the repository root in Windows PowerShell, run

```powershell
.\src\Build.ps1
```

The script uses the built-in .NET Framework 4.8 compiler and WPF on 64-bit Windows. It writes `src\PulseIsland.exe` by default. Use `-Destination` to choose another output path.

<!-- Release checklist: Attach Pulse-Island-Windows-x64.zip to each new latest release. Keep this exact filename for the download button. -->
