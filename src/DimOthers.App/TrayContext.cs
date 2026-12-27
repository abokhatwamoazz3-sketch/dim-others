using DimOthers.Core;

namespace DimOthers.App;

/// <summary>The tray icon and its menu. Owns everything the app starts and stops it all on exit.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _settingsPath = Path.Combine(JsonFile.DefaultFolder("dim-others"), "settings.json");
    private readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;
    private DimSettings _settings;
    private bool _paused;
    private readonly Dimmer _dimmer;
    private readonly HotkeyWindow _hotkey = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon _onIcon = TrayIcons.Make(Color.FromArgb(255, 200, 60));
    private readonly Icon _offIcon = TrayIcons.Make(Color.Gray);
    private readonly ToolStripMenuItem _pauseItem = new("Pause");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private string? _hotkeyProblem;

    public TrayContext()
    {
        _settings = JsonFile.Load<DimSettings>(_settingsPath).Normalized();
        _dimmer = new Dimmer(() => _settings, () => _paused);
        _hotkey.Pressed += TogglePause;

        _pauseItem.Click += (_, _) => TogglePause();
        _startupItem.Click += (_, _) => ToggleStartup();
        var menu = new ContextMenuStrip();
        menu.Items.Add(_pauseItem);
        menu.Items.Add("Settings...", null, (_, _) => ShowSettings());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _startupItem.Checked = StartupRegistry.IsEnabled(_exePath);
        _tray.ContextMenuStrip = menu;
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) TogglePause(); };

        try { _dimmer.Start(); }
        catch (Exception e)
        {
            MessageBox.Show("dim-others could not start: " + e.Message, "dim-others", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _dimmer.Dispose();
            throw;
        }
        ApplyHotkey();
        _tray.Visible = true;
        Refresh();
        if (_hotkeyProblem is not null) _tray.ShowBalloonTip(5000, "dim-others", _hotkeyProblem, ToolTipIcon.Warning);
    }

    private void ApplyHotkey()
    {
        _hotkeyProblem = null;
        if (HotkeyParser.TryParse(_settings.ToggleHotkey, out var hk, out _) && !_hotkey.Register(hk))
            _hotkeyProblem = $"{hk} is already used by another app, so the on/off hotkey is off. Pick another one in Settings.";
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _dimmer.Update(force: true, restack: true);
        Refresh();
    }

    private void ToggleStartup()
    {
        try
        {
            if (StartupRegistry.IsEnabled(_exePath)) StartupRegistry.Disable();
            else StartupRegistry.Enable(_exePath);
        }
        catch (Exception e)
        {
            MessageBox.Show("Could not change the startup setting: " + e.Message, "dim-others");
        }
    }

    private void ShowSettings()
    {
        var saved = _settings;
        using var form = new SettingsForm(_settings, pct =>
        {
            // Live preview while the slider moves; undone on Cancel.
            _settings = new DimSettings
            {
                Enabled = saved.Enabled, StrengthPercent = pct, Mode = saved.Mode, ToggleHotkey = saved.ToggleHotkey,
                Exclusions = saved.Exclusions, PauseInFullScreen = saved.PauseInFullScreen,
                KeepOwnerBright = saved.KeepOwnerBright, FadeMs = saved.FadeMs,
            }.Normalized();
            _dimmer.Update(force: true, restack: true);
        });
        if (form.ShowDialog() == DialogResult.OK)
        {
            _settings = form.Result;
            JsonFile.Save(_settingsPath, _settings);
            ApplyHotkey();
            if (_hotkeyProblem is not null) MessageBox.Show(_hotkeyProblem, "dim-others");
        }
        else
        {
            _settings = saved;
        }
        _dimmer.Update(force: true, restack: true);
        Refresh();
    }

    private void Refresh()
    {
        var on = _settings.Enabled && !_paused;
        _tray.Icon = on ? _onIcon : _offIcon;
        _pauseItem.Text = _paused ? "Resume" : "Pause";
        var state = !_settings.Enabled ? "off" : _paused ? "paused" : $"on, {_settings.StrengthPercent}%";
        var tip = $"dim-others: {state} (click to toggle)";
        _tray.Text = tip.Length > 63 ? tip[..63] : tip;
    }

    protected override void ExitThreadCore()
    {
        _dimmer.Dispose();
        _hotkey.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
        base.ExitThreadCore();
    }
}
