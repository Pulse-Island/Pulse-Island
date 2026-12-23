# Pulse Island

A portable, always-on-top media player for 64-bit Windows 11 and Windows 10 version 1809 or later with .NET Framework 4.8.

## Using the island

Double-click **PulseIsland.exe**. A translucent pill appears at the top center of the main display. Hold **Alt** over the idle pill to let clicks pass through to the window underneath. Release Alt to restore the pill. The app has no installer. Automatic startup is off by default.

- Start playback in Spotify or a browser. While the player has focus, the island stays small. Switch to another app or minimize the player to see the cover, track, artist and playback buttons. You can still click the pill to open the full player at any time during playback.
- Click the cover or track text to expand or collapse. Click outside or press Esc to collapse. Moving the pointer away for six seconds also closes the expanded view.
- Drag either progress bar to seek. If the player lacks a Previous command but permits seeking, Previous returns to the start.
- In the expanded view, drag the volume bar or use the mouse wheel to change **Windows output volume**. Click the speaker to mute or unmute.
- After you pause, the compact view stays for about six seconds with weather enabled or 20 seconds with it disabled. Right-click and select **Open player** to return to a paused track at any time.
- Right-click the pill or its notification-area icon to choose a media source or display, open settings, or hide or exit the app. A left click on the tray icon opens or collapses the player. Launching the executable again brings back a hidden island.

## Updates

Pulse Island checks the public Jofniy/Pulse-Island GitHub releases at launch and every 12 hours while running. GitHub receives the app version and normal network connection information. The request sends no playback, city or game settings. Only stable releases are considered.

Right-click the island and open **Settings → General**. Use **Check now** to refresh manually. When an update is available, choose **Update & restart**. The app downloads the Windows ZIP, checks it against GitHub's SHA-256 digest and checks the executable name and version before replacing the app. It keeps the same location and preferences. The checksum is an integrity check, not a publisher signature. Keep the executable in a folder you can write to.

For versions before 1.7, download the [latest Windows ZIP](https://github.com/Jofniy/Pulse-Island/releases/latest/download/Pulse-Island-Windows-x64.zip) manually, exit the old app and extract the new one into its folder.

Release maintainers should use a stable tag like `v1.1.0`, a matching assembly version and a ZIP named `Pulse-Island-Windows-x64.zip` with `PulseIsland.exe` at its root.

## Island settings

Right-click the island or tray icon and choose **Settings…**. Changes apply immediately and are saved automatically. Use the arrow keys to fine-tune the selected slider. **Reset sliders** only affects the tab you are viewing.

### General

- **Weather when idle** shows the city picker when enabled. Choose or change your city under Idle island.
- **Show time when idle** adds a clock to the pill. It defaults to 24-hour time. Enable it to reveal the 12-hour option. With no city selected, the clock uses your PC time. The city picker is available if either weather or the clock is on.
- **Liquid Glass** applies translucent colors, reflective edges and highlights to Pulse Island. Turn it off to restore the default dark style.
- **Collapse when player is focused** is on by default. Windows identifies the app sharing the selected media session. Switching tabs or windows in the same browser may keep the pill collapsed. Turning this off keeps the compact player visible during playback.
- **Animate equalizer bars** controls the five bars in the player and lyrics. With animation enabled, drag **Equalizer speed** from 25% to 200% and watch the live preview. Both sets of bars share the same timing. **Reset speed** restores 100%. Turning animation off hides the slider and remembers its value.
- **Start with Windows** launches the island when you sign in to your account. Turn it on to add a shortcut to your [Windows Startup folder](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows). Turn it off to remove that shortcut. If you move the executable, turn this setting off before moving it and back on from the new location.

Under **General > System**, turn off **Settings animations** for instant tab changes, time format and position selections, and toggle switches. This preference is on by default and respects the Windows animation effects setting. The player, lyric lines, and equalizer keep their own animation settings.

The island restores its position above other desktop windows after an app switch without taking keyboard focus. **Hide island** keeps it hidden until you show it again. Exclusive full-screen games and secure Windows screens can cover desktop overlays.

### Layout

- **Island position** places the island at the top center or bottom center of the selected display. Each edge remembers its own desktop and game distances.
- **Idle transparency** ranges from 0% (solid) to 95% (nearly clear). The outline softens above 35% and becomes a subtle charcoal rim at 50%. Hovering makes the pill slightly darker.
- **Island size** changes the whole island from 70% to 125% in 1% steps. The default is 100%.
- **Island width** changes the width of the pill, compact player and expanded view from 80% to 140%. It keeps the same height, text size and artwork proportions.
- **Distance from top** moves the island in screen pixels. Its maximum leaves room for the expanded player. Selecting **Bottom center** changes the slider to **Distance from bottom**.
- **Reset sliders** restores 100% size and width, 44% transparency and a 16 px gap at the top or a 6 px gap at the bottom.

## Lyrics

Open **Settings → Lyrics** and enable **Show lyrics**. A click-through card follows playback on the island's display. The current line scrolls up as the next line comes in. Drag **Text size** from 14 to 32 px and **Lines shown** from 1 to 5. The preview uses sample text and works offline. Reset restores 20 px, 3 lines and 8% background transparency.

**Background transparency** goes from 0% (solid) to 100% (clear). The outline fades with it and uses a softer matching color from 50% onward. Hold **Alt** to temporarily fade the entire overlay anywhere on screen, even with the pointer over it. In Game mode only the lyrics remain. The card returns automatically when you leave the game.

**Lyrics position** lets you choose left, center or right at the top or bottom. Top right is the default. The disabled spot marked **Island here** is reserved for the player. If you move the island onto the lyrics' spot, the lyrics move to the opposite center.

The equalizer, lyrics heading and current line use the accent color from the cover art. The card shows **♫** during instrumental sections and while waiting for words on recognized music. It holds the current line during a short pause and disappears when the island goes idle, is hidden or switches to a regular video. This includes the idle pill while the playback app has focus. Turn off **Collapse when player is focused** to keep following lyrics in that app.

Lyrics are off by default. Enabling them sends the playing title, artist and duration to [LRCLIB](https://lrclib.net/docs.txt) for matching, including browser media. Pulse Island keeps the current lyrics in memory. Turning the option off cancels the lookup and clears the lyrics. It does not record audio.

The Lyrics tab shows the lookup status. The app uses the Windows media type, player information and catalog matches to recognize music. Browser videos can lack this information, so some songs may go unrecognized. Video edits, missing artist information and live streams can prevent a match. Timing for long gaps without explicit instrumental cues is estimated. When a song has only plain lyrics, the card marks the timing as approximate and distributes the lines over the track.

## Games

Open **Settings → Game mode**. Game mode is on by default. It applies to the idle pill and compact player while a game has focus. Clicking to expand temporarily restores the normal size and contrast while keeping the player at the game position. Switching away from the game restores your desktop settings.

Turning off **Enable game mode** switches back to the desktop appearance and locks the game sliders, **Reset sliders** on this tab and the **Custom games** list. Turn it back on to edit or use your saved game settings. The **General** tab remains editable.

- **Game transparency** ranges from 0% (solid) to 95% (nearly clear). It defaults to 60%.
- **Game size** ranges from 30% to 100% of the standard island. It defaults to 70%.
- **Game width** changes the width from 80% to 140% while a game has focus. The default is 100%.
- **Distance from top** moves the island in screen pixels while a game has focus. The preview and island move as you drag. The upper limit leaves room for the expanded player. Selecting **Bottom center** in Layout uses a separate game distance from the bottom. All game sliders save independently of **Layout**.
- **Add .exe** lets you select one or more files without running them. Choose the program that owns the game window. Some launchers start a separate executable. Each selection matches its full path, so other copies with the same name are unaffected. If a game moves, add its new path. Use **×** to remove a rule and return to automatic detection. This leaves the file on disk.
- **Reset sliders** on this tab restores 70% size, 100% width, 60% transparency and a gap of 16 px from the top or 6 px from the bottom. It keeps the custom games list and the desktop settings.

Detection uses the foreground window, common game locations and engines, available Windows game records, and full-screen behavior. Some windowed games may be missed, and some full-screen apps may be mistaken for games. With the app in focus, right-click the island and open **Game detection**. Check the executable shown there and select **Treat as game** or **Treat as regular app**. Choose **Automatic** to remove an override. Filename rules from older versions still apply to all locations unless a specific path overrides them.

## Weather

Click the idle pill to open **Choose a city**. Type at least two letters, then select a result. The card shows the current condition, temperature in Celsius, city and country. Click again to collapse. Starting media playback brings back the player automatically.

Open **Settings → General** and select **Change city** to pick another city. Turning off **Weather when idle** makes the idle pill open the player. The clock works independently. Re-enable the setting to use your saved city again.

The app sends typed city searches to [Open-Meteo's city search](https://open-meteo.com/en/docs/geocoding-api), which uses GeoNames. Opening the weather card requests [Open-Meteo conditions](https://open-meteo.com/en/docs) for your chosen city's coordinates. It reuses the result for ten minutes. If a refresh fails, a recent cached reading may appear with its last refresh time. Weather data is provided by [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app rounds the temperature and translates weather codes into labels and icons.

## Players and browsers

Pulse Island uses the Windows system media controls. It follows the active player automatically. If two apps are playing, use **Media source** to select one or return to **Automatic**. The browser may publish multiple tabs as one source.

YouTube and SoundCloud work when the browser shares their playback with Windows. If a track is missing, start playback in the tab and check whether Windows shows the same track in its media controls. A player can omit cover art, seeking, track changes or duration, especially during ads and live streams. The bars animate during playback and do not capture audio.

## Local data

The application reads playback information and artwork from Windows. It saves no listening history. Display, position, size, transparency, edge distances, game mode and any custom game rules are saved in `%LOCALAPPDATA%\Pulse Island\Layout.txt`. Game detection runs locally. Only executable paths or names you explicitly mark are saved. Weather preferences and the selected city are stored in `Weather.json` in the same folder. There is no automatic location lookup. City search includes the time zone, which Windows uses to follow daylight saving changes offline. When you enable the clock for a city saved without a usable zone, Pulse Island requests its time zone from Open-Meteo using the saved coordinates, even if weather is off. Until it succeeds the clock reads --:-- and retries after ten minutes. To remove the app, turn off **Start with Windows**, exit from the menu and delete the executable.

## Building the source

Run `Build.ps1` from Windows PowerShell on a 64-bit Windows machine with .NET Framework 4.8. The script uses the built-in C# compiler, WPF and the Windows Runtime metadata installed with Windows. It writes `PulseIsland.exe` next to the script by default. You can specify a different output path with `-Destination`. No package restore or Visual Studio installation is required.

