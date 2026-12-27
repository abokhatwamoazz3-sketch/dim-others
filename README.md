# dim-others

**Dims everything on screen except the window you're working in.**

On a big monitor, or two or three of them, the window you're typing in gets lost among everything else that's open. dim-others lays a soft dark layer over the rest of the screen, so your eyes go straight to the one window that matters. Switch windows and the bright spot follows, with no flicker.

## Download

Get `dim-others-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/dim-others/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## What it looks like

- A small half-lit circle in the tray. Click it to turn dimming on or off, or press `Ctrl+Alt+Shift+D` (you can change it).
- Right-click for Pause, Settings, Start with Windows and Exit.
- In Settings, the darkness slider changes the screen as you drag it.

## Three ways to dim

| Setting | What stays bright | Good for |
|---|---|---|
| Everything except my window, on every monitor (default) | only the window you're using, plus anything set to always-on-top such as the taskbar | focus on one window |
| Only around my window, on its monitor | your window, and every other monitor | dimming one busy screen, leaving a reference screen readable |
| Only the monitors I'm not using | the whole monitor you're working on | calming down side screens without dimming apps next to yours |

## How it decides

After every window change, dim-others looks at the window in front and picks one of three answers:

- **Hide the dimming** when it's switched off or paused, when the desktop is in front, when an app on your "don't dim" list is in front, when a full-screen app or game is in front, or when the window in front is always-on-top.
- **Keep things as they are** while a short-lived Windows screen is open: the task switcher (Alt+Tab), Start, search or the taskbar. That way the screen doesn't flash every time you Alt+Tab.
- **Dim around the window in front**, on the monitors the mode picks.

When a dialog is open (Save As, Print), the app's main window stays bright behind it. You can turn that off.

A window counts as **full screen** when it covers its whole monitor and has no title bar. A maximized window keeps its title bar, so it never counts, even with an auto-hiding taskbar. Videos in full screen and most games stop the dimming on their own.

These rules live in `src/DimOthers.Core/DimPlanner.cs` and each one has a test.

## How it works

dim-others puts one black, see-through window over each monitor and places it in the window stack **directly below** the window you're using. Everything under it looks darker; your window sits on top of it and stays bright. The overlay:

- lets every click and key press through to the window underneath (it's marked transparent to input),
- never takes the focus and never shows in Alt+Tab or on the taskbar,
- follows monitor and scaling changes, in real pixels on every monitor,
- is only moved in the stack when you switch windows, never hidden and shown again, which is what avoids flicker.

It watches window changes through Windows' window event notifications, plus a light check twice a second for apps that reorder windows without changing which one is in front. It makes no network connections and changes no Windows setting.

## Limits

- **Always-on-top windows** (the taskbar, a pinned video, some chat popups) stay bright, because they sit above every normal window. When an always-on-top window is the one you're using, dimming pauses.
- **Screenshots and screen recordings** include the dimming. Pause it first (one click on the tray icon).
- **Apps running as administrator:** dim-others only moves its own overlay windows, which Windows normally allows next to elevated windows, but this has not been tested yet.
- **Windows that draw outside their frame** (some custom-drawn apps, drop shadows) may look slightly different at the edges.
- It has not been tested with every app. If something looks wrong, please open an issue with the app's name.

## Install and run

You need Windows 10 or 11 and the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

From source:

```powershell
git clone https://github.com/abokhatwamoazz3-sketch/dim-others
cd dim-others
dotnet run --project src/DimOthers.App
```

Build a folder you can copy anywhere:

```powershell
dotnet publish src/DimOthers.App -c Release -r win-x64 --self-contained false -o publish
.\publish\dim-others.exe
```

Every push also builds that folder on GitHub Actions; download it from the run's artifacts.

## Settings

Settings live in `%APPDATA%\dim-others\settings.json`:

```json
{
  "Enabled": true,
  "StrengthPercent": 40,
  "Mode": "Everywhere",
  "ToggleHotkey": "Ctrl+Alt+Shift+D",
  "Exclusions": [ "vlc", "obs64" ],
  "PauseInFullScreen": true,
  "KeepOwnerBright": true,
  "FadeMs": 150
}
```

`Mode` is `Everywhere`, `ActiveMonitor` or `OtherMonitors`. Strength runs from 5 to 90 and fade from 0 to 1000 ms; values outside are pulled back in. A file that can't be read is kept as `settings.json.bad` and the defaults are used.

## Removing it

1. Untick **Start with Windows** in the tray menu. This deletes the one value dim-others adds, `dim-others` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. Choose **Exit**. The overlays close with the app.
3. Delete the program folder and `%APPDATA%\dim-others`.

## Building and testing

```bash
dotnet test     # where to dim, full-screen detection, fades, settings, hotkeys; runs on Windows, macOS and Linux
dotnet build    # the whole app; also builds on Linux thanks to EnableWindowsTargeting
```

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT
