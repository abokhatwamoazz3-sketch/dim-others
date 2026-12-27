using DimOthers.Core;
using Xunit;

public class SettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "dim-tests-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Roundtrips_and_defaults()
    {
        var path = Path.Combine(_dir, "settings.json");
        Assert.Equal(40, JsonFile.Load<DimSettings>(path).StrengthPercent);
        JsonFile.Save(path, new DimSettings { StrengthPercent = 70, Mode = DimMode.OtherMonitors, Exclusions = { "vlc" } });
        var back = JsonFile.Load<DimSettings>(path);
        Assert.Equal(70, back.StrengthPercent);
        Assert.Equal(DimMode.OtherMonitors, back.Mode);
        Assert.Equal(new[] { "vlc" }, back.Exclusions);
    }

    [Fact]
    public void Broken_file_falls_back_to_defaults_and_is_kept()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, "[1,2");
        Assert.True(JsonFile.Load<DimSettings>(path).Enabled);
        Assert.True(File.Exists(path + ".bad"));
    }

    [Fact]
    public void Normalized_clamps_and_cleans()
    {
        var s = new DimSettings { StrengthPercent = 100, FadeMs = -1, Exclusions = { "VLC.exe", "vlc", " " }, ToggleHotkey = "nope" }.Normalized();
        Assert.Equal(90, s.StrengthPercent);
        Assert.Equal(0, s.FadeMs);
        Assert.Equal(new[] { "vlc" }, s.Exclusions);
        Assert.Equal(DimSettings.DefaultToggleHotkey, s.ToggleHotkey);
        Assert.Equal(5, new DimSettings { StrengthPercent = 0 }.Normalized().StrengthPercent);
    }

    [Fact]
    public void Startup_command_points_at_the_exe()
    {
        var exe = Path.Combine(_dir, "dim-others.exe");
        Assert.True(StartupEntry.PointsAt(StartupEntry.BuildCommand(exe), exe));
        Assert.False(StartupEntry.PointsAt(StartupEntry.BuildCommand(exe + "x"), exe));
    }
}
