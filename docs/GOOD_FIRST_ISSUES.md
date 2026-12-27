# Good first issues

Small, self-contained pieces of work. Each one can be done and tested on its own.

1. **Hotkeys for darker and lighter.** Two more hotkeys that change the strength by 10%. Parsing already exists in `Hotkey.cs`.
2. **A tint colour.** Let the overlay be dark blue or warm grey instead of black. Add the colour to `Settings.cs` with validation and tests.
3. **"Never dim these" list.** Apps whose windows should stay bright even when they're not in front (a reference PDF, a timer). This needs one overlay cut-out or a second overlay; start with a design note in an issue.
4. **Pause for N minutes.** A tray menu item that pauses for 15 or 60 minutes. The timer logic can live in Core and be tested with fake times.
5. **Remember a strength per mode.** Different darkness for each of the three modes.
6. **High contrast icon.** Draw the tray icon with system colours when Windows high contrast mode is on.
7. **More short-lived Windows screens.** Find screens that should keep the current dimming (the emoji panel, clipboard history, Snap layouts) and add their window class or process to `DimPlanner`, with a test each.
8. **Translate the settings window.** Move the strings into a resource file.
