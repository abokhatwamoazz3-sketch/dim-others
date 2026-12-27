namespace DimOthers.Core;

public enum DimMode
{
    /// <summary>Dim everything on every monitor except the window you're using.</summary>
    Everywhere,
    /// <summary>Dim only the monitor you're working on, around your window. Other monitors stay as they are.</summary>
    ActiveMonitor,
    /// <summary>Leave the monitor you're working on alone and dim the other monitors completely.</summary>
    OtherMonitors,
}

public sealed class DimSettings
{
    public const string DefaultToggleHotkey = "Ctrl+Alt+Shift+D";

    public bool Enabled { get; set; } = true;
    /// <summary>How dark the dimmed area gets, from 5 (barely) to 90 (almost black).</summary>
    public int StrengthPercent { get; set; } = 40;
    public DimMode Mode { get; set; } = DimMode.Everywhere;
    public string ToggleHotkey { get; set; } = DefaultToggleHotkey;
    /// <summary>Process names (without .exe): while one of these is in front, nothing is dimmed.</summary>
    public List<string> Exclusions { get; set; } = new();
    public bool PauseInFullScreen { get; set; } = true;
    /// <summary>Keep the main window bright when one of its dialogs is in front.</summary>
    public bool KeepOwnerBright { get; set; } = true;
    public int FadeMs { get; set; } = 150;

    public DimSettings Normalized()
    {
        var hk = HotkeyParser.TryParse(ToggleHotkey, out var parsed, out _) ? parsed.ToString() : DefaultToggleHotkey;
        return new DimSettings
        {
            Enabled = Enabled,
            StrengthPercent = Math.Clamp(StrengthPercent, 5, 90),
            Mode = Enum.IsDefined(Mode) ? Mode : DimMode.Everywhere,
            ToggleHotkey = hk,
            Exclusions = (Exclusions ?? new())
                .Select(ProcessNames.Normalize)
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            PauseInFullScreen = PauseInFullScreen,
            KeepOwnerBright = KeepOwnerBright,
            FadeMs = Math.Clamp(FadeMs, 0, 1000),
        };
    }

    /// <summary>The overlay's layered-window alpha (0-255) for the strength.</summary>
    public byte Alpha => (byte)Math.Round(255.0 * Math.Clamp(StrengthPercent, 0, 100) / 100);
}

public static class ProcessNames
{
    /// <summary>"VLC.EXE " -> "vlc".</summary>
    public static string Normalize(string? name)
    {
        var n = (name ?? "").Trim().ToLowerInvariant();
        if (n.EndsWith(".exe")) n = n[..^4];
        return n;
    }
}
