# Contributing to dim-others

The goal: **make the window you're using stand out, without ever getting in the way.** No flicker, no lost clicks, no stolen focus, nothing left behind on exit.

## How the code is laid out

```
src/DimOthers.Core/      every decision, with no Windows calls; builds and tests anywhere
  DimPlanner.cs          show / hide / keep, which monitors, and below which window
  Geometry.cs            rectangles and "which monitor is this window on"
  Settings.cs            settings and their allowed ranges
  Hotkey.cs              "Ctrl+Alt+Shift+D" <-> RegisterHotKey values
  JsonFile.cs            loading and saving settings
  StartupEntry.cs        the "Start with Windows" command
src/DimOthers.App/       the Windows part
  Dimmer.cs              window events, one overlay per monitor, fades
  OverlayForm.cs         the black click-through window
  Native.cs              every Win32 call in one file
tests/DimOthers.Core.Tests/
```

If a change can live in Core, put it there and test it. Keep the App project a thin layer.

## Running the tests

```bash
dotnet test
```

When you change a rule in `DimPlanner`, add a test with a made-up window (invented app names, plain numbers for handles).

## Two rules for the overlay

1. It must never take the focus or a click. Keep `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED` and `ShowWithoutActivation`.
2. Switching windows must only re-stack the overlay. Hiding and showing it on every switch is what causes flicker.

## Style

- Plain user-facing text: say what happened and what to do.
- No new NuGet packages in the app. The tests use xUnit only.
- No network access, telemetry or logging to disk.
