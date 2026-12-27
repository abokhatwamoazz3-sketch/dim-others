using DimOthers.Core;
using Xunit;

public class PlannerTests
{
    private static readonly RectI Left = new(0, 0, 1920, 1080);
    private static readonly RectI Right = new(1920, 0, 4480, 1440); // a second, bigger monitor
    private static readonly RectI[] Two = { Left, Right };
    private static readonly ForegroundInfo Editor = new(100, 10, "notepad", "Notepad", new RectI(100, 100, 900, 700));

    private static DimPlan P(ForegroundInfo? fg, DimSettings? s = null, bool paused = false, RectI[]? monitors = null) =>
        DimPlanner.Plan((s ?? new DimSettings()).Normalized(), paused, fg, monitors ?? Two);

    [Fact]
    public void Dims_every_monitor_below_the_active_window()
    {
        var p = P(Editor);
        Assert.Equal(DimAction.Show, p.Action);
        Assert.Equal(new[] { true, true }, p.ShowOn);
        Assert.Equal(100, p.InsertBelow);
    }

    [Fact]
    public void Active_monitor_mode_leaves_other_monitors_alone()
    {
        var onRight = Editor with { Bounds = new RectI(2000, 100, 2800, 900) };
        Assert.Equal(new[] { false, true }, P(onRight, new DimSettings { Mode = DimMode.ActiveMonitor }).ShowOn);
    }

    [Fact]
    public void Other_monitors_mode_dims_only_the_monitors_you_are_not_using()
    {
        Assert.Equal(new[] { false, true }, P(Editor, new DimSettings { Mode = DimMode.OtherMonitors }).ShowOn);
        Assert.Equal(DimAction.Hide, P(Editor, new DimSettings { Mode = DimMode.OtherMonitors }, monitors: new[] { Left }).Action);
    }

    [Fact]
    public void A_window_across_two_monitors_belongs_to_the_one_with_more_of_it()
    {
        Assert.Equal(1, Monitors.IndexFor(new RectI(1800, 0, 2600, 800), Two));
        Assert.Equal(0, Monitors.IndexFor(new RectI(1000, 0, 2000, 800), Two));
        Assert.Equal(-1, Monitors.IndexFor(new RectI(-900, -900, -100, -100), Two));
    }

    [Fact]
    public void Keeps_the_main_window_bright_behind_its_dialog()
    {
        var dialog = new ForegroundInfo(200, 10, "notepad", "#32770", new RectI(300, 300, 700, 500), RootOwner: 100);
        Assert.Equal(100, P(dialog).InsertBelow);
        Assert.Equal(200, P(dialog, new DimSettings { KeepOwnerBright = false }).InsertBelow);
    }

    [Fact]
    public void Turns_off_for_full_screen_but_not_for_maximized_windows()
    {
        var game = new ForegroundInfo(300, 30, "somegame", "GameWnd", Left, HasCaption: false);
        Assert.Equal(DimAction.Hide, P(game).Action);
        Assert.Equal(DimAction.Show, P(game, new DimSettings { PauseInFullScreen = false }).Action);
        // Maximized with an auto-hidden taskbar: covers the monitor, but has a title bar.
        var maximized = new ForegroundInfo(301, 31, "word", "OpusApp", new RectI(-8, -8, 1928, 1088), HasCaption: true);
        Assert.Equal(DimAction.Show, P(maximized).Action);
    }

    [Fact]
    public void Off_paused_desktop_and_exclusions_hide_everything()
    {
        Assert.Equal(DimAction.Hide, P(Editor, new DimSettings { Enabled = false }).Action);
        Assert.Equal(DimAction.Hide, P(Editor, paused: true).Action);
        Assert.Equal(DimAction.Hide, P(null).Action);
        Assert.Equal(DimAction.Hide, P(new ForegroundInfo(5, 5, "explorer", "Progman", Left)).Action);
        Assert.Equal(DimAction.Hide, P(Editor, new DimSettings { Exclusions = { "Notepad.exe" } }).Action);
        Assert.Equal(DimAction.Hide, P(Editor with { IsTopmost = true }).Action);
        Assert.Equal(DimAction.Hide, P(Editor, monitors: Array.Empty<RectI>()).Action);
    }

    [Fact]
    public void Task_switcher_and_Start_keep_the_current_dimming()
    {
        Assert.Equal(DimAction.Keep, P(new ForegroundInfo(6, 6, "explorer", "XamlExplorerHostIslandWindow", Left)).Action);
        Assert.Equal(DimAction.Keep, P(new ForegroundInfo(7, 7, "StartMenuExperienceHost", "Windows.UI.Core.CoreWindow", Left)).Action);
    }

    [Fact]
    public void Same_plan_is_recognised_so_nothing_is_redone()
    {
        Assert.True(P(Editor).SameAs(P(Editor)));
        Assert.False(P(Editor).SameAs(P(Editor with { Handle = 101 })));
        Assert.False(P(Editor).SameAs(null));
    }

    [Theory]
    [InlineData(40, 102)]
    [InlineData(5, 13)]
    [InlineData(90, 230)]
    public void Strength_maps_to_alpha(int pct, byte alpha) => Assert.Equal(alpha, new DimSettings { StrengthPercent = pct }.Alpha);

    [Fact]
    public void Fade_steps_reach_the_target_and_stop()
    {
        byte a = 0;
        var frames = 0;
        while (a != 102 && frames < 100) { a = Fade.Step(a, 102, 0, 150); frames++; }
        Assert.Equal(102, a);
        Assert.Equal(10, frames);                 // 150 ms at 15 ms a frame
        a = 102; frames = 0;
        while (a != 0 && frames < 100) { a = Fade.Step(a, 0, 102, 150); frames++; }
        Assert.Equal(10, frames);
        Assert.Equal(0, Fade.Step(80, 0, 80, 0)); // no fade: jump straight there
        Assert.Equal(0, Fade.Step(5, 0, 102, 150));
    }
}
