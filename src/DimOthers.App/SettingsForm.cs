using DimOthers.Core;

namespace DimOthers.App;

/// <summary>Settings, built in code. Strength changes show at once, so you can see the result.</summary>
internal sealed class SettingsForm : Form
{
    private readonly CheckBox _enabled = new() { Text = "Dim other windows", AutoSize = true };
    private readonly TrackBar _strength = new() { Minimum = 5, Maximum = 90, TickFrequency = 5, Width = 260 };
    private readonly Label _strengthValue = new() { AutoSize = true };
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private readonly CheckBox _fullscreen = new() { Text = "Stop dimming while a full-screen app or game is in front", AutoSize = true };
    private readonly CheckBox _owner = new() { Text = "Keep an app's main window bright behind its dialogs", AutoSize = true };
    private readonly NumericUpDown _fade = new() { Minimum = 0, Maximum = 1000, Increment = 50, Width = 80 };
    private readonly TextBox _exclusions = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 260, Height = 80 };
    private readonly TextBox _hotkey = new() { Width = 180 };
    private readonly Label _hotkeyError = new() { AutoSize = true, ForeColor = Color.Firebrick };
    private readonly Action<int> _preview;
    private readonly int _originalStrength;

    public DimSettings Result { get; private set; }

    public SettingsForm(DimSettings current, Action<int> previewStrength)
    {
        Result = current;
        _preview = previewStrength;
        _originalStrength = current.StrengthPercent;
        Text = "dim-others settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(12);

        _mode.Items.AddRange(new object[]
        {
            "Everything except my window, on every monitor",
            "Only around my window, on its monitor",
            "Only the monitors I'm not using",
        });

        var table = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        void Row(string label, Control c)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 3) });
            table.Controls.Add(c);
        }
        void Full(Control c) { table.Controls.Add(c); table.SetColumnSpan(c, 2); }
        Full(_enabled);
        var strength = new FlowLayoutPanel { AutoSize = true };
        strength.Controls.Add(_strength); strength.Controls.Add(_strengthValue);
        Row("How dark", strength);
        Row("What to dim", _mode);
        Full(_fullscreen);
        Full(_owner);
        Row("Fade time (ms, 0 = none)", _fade);
        Row("Don't dim while these apps are in front (one per line)", _exclusions);
        var hk = new FlowLayoutPanel { AutoSize = true };
        hk.Controls.Add(_hotkey); hk.Controls.Add(_hotkeyError);
        Row("On/off hotkey", hk);

        var save = new Button { Text = "Save", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => TrySave();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancel); buttons.Controls.Add(save);
        Full(buttons);
        Controls.Add(table);
        AcceptButton = save;
        CancelButton = cancel;

        _enabled.Checked = current.Enabled;
        _strength.Value = current.StrengthPercent;
        _strengthValue.Text = current.StrengthPercent + "%";
        _strength.ValueChanged += (_, _) => { _strengthValue.Text = _strength.Value + "%"; _preview(_strength.Value); };
        _mode.SelectedIndex = (int)current.Mode;
        _fullscreen.Checked = current.PauseInFullScreen;
        _owner.Checked = current.KeepOwnerBright;
        _fade.Value = current.FadeMs;
        _exclusions.Text = string.Join(Environment.NewLine, current.Exclusions);
        _hotkey.Text = current.ToggleHotkey;
        FormClosed += (_, _) => { if (DialogResult != DialogResult.OK) _preview(_originalStrength); };
    }

    private void TrySave()
    {
        if (!HotkeyParser.TryParse(_hotkey.Text, out _, out var error)) { _hotkeyError.Text = error; return; }
        Result = new DimSettings
        {
            Enabled = _enabled.Checked,
            StrengthPercent = _strength.Value,
            Mode = (DimMode)_mode.SelectedIndex,
            PauseInFullScreen = _fullscreen.Checked,
            KeepOwnerBright = _owner.Checked,
            FadeMs = (int)_fade.Value,
            Exclusions = _exclusions.Lines.ToList(),
            ToggleHotkey = _hotkey.Text,
        }.Normalized();
        DialogResult = DialogResult.OK;
        Close();
    }
}
