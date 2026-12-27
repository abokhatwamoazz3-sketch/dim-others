namespace DimOthers.Core;

/// <summary>What the planner needs to know about the window in front. Titles are not collected.</summary>
public sealed record ForegroundInfo(
    long Handle,
    int ProcessId,
    string ProcessName,
    string ClassName,
    RectI Bounds,
    long RootOwner = 0,
    bool HasCaption = true,
    bool IsTopmost = false);

public enum DimAction
{
    /// <summary>Show the overlays on the monitors marked in ShowOn, just below InsertBelow.</summary>
    Show,
    /// <summary>Hide every overlay.</summary>
    Hide,
    /// <summary>Change nothing (for example while the task switcher is open), so the screen does not flicker.</summary>
    Keep,
}

public sealed record DimPlan(DimAction Action, string Reason, bool[] ShowOn, long InsertBelow)
{
    public static DimPlan Hide(string reason, int monitors) => new(DimAction.Hide, reason, new bool[monitors], 0);
    public static DimPlan Keep(string reason, int monitors) => new(DimAction.Keep, reason, new bool[monitors], 0);

    public bool SameAs(DimPlan? other) =>
        other is not null && Action == other.Action && InsertBelow == other.InsertBelow && ShowOn.SequenceEqual(other.ShowOn);
}

/// <summary>Decides where the dimming goes. The app calls it after every window change.</summary>
public static class DimPlanner
{
    // The desktop: nothing is "active", so nothing is dimmed.
    public static readonly HashSet<string> DesktopClasses = new(StringComparer.OrdinalIgnoreCase) { "Progman", "WorkerW" };

    // Short-lived Windows screens. Keeping the current dimming avoids a flash on every Alt+Tab.
    public static readonly HashSet<string> TransientClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "MultitaskingViewFrame", "XamlExplorerHostIslandWindow",
        "TaskListThumbnailWnd", "ForegroundStaging", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "#32768",
    };

    public static readonly HashSet<string> TransientProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "startmenuexperiencehost", "searchhost", "searchapp", "searchui", "shellexperiencehost", "shellhost",
    };

    public static DimPlan Plan(DimSettings settings, bool paused, ForegroundInfo? fg, IReadOnlyList<RectI> monitors)
    {
        var n = monitors.Count;
        if (!settings.Enabled) return DimPlan.Hide("Switched off.", n);
        if (paused) return DimPlan.Hide("Paused.", n);
        if (n == 0) return DimPlan.Hide("No monitors.", n);
        if (fg is null || fg.Handle == 0) return DimPlan.Hide("No window in front.", n);
        if (DesktopClasses.Contains(fg.ClassName)) return DimPlan.Hide("The desktop is in front.", n);
        if (TransientClasses.Contains(fg.ClassName) || TransientProcesses.Contains(ProcessNames.Normalize(fg.ProcessName)))
            return DimPlan.Keep("A Windows screen (Start, search, task switcher) is open for a moment.", n);
        if (settings.Exclusions.Contains(ProcessNames.Normalize(fg.ProcessName), StringComparer.OrdinalIgnoreCase))
            return DimPlan.Hide("This app is on your exclusion list.", n);

        var active = Monitors.IndexFor(fg.Bounds, monitors);
        if (active < 0) return DimPlan.Hide("The window in front is off screen.", n);
        if (settings.PauseInFullScreen && IsFullScreen(fg, monitors[active]))
            return DimPlan.Hide("A full-screen app or game is in front.", n);
        // An always-on-top window sits in a layer above normal windows; the overlay cannot go
        // directly beneath it without becoming always-on-top itself.
        if (fg.IsTopmost) return DimPlan.Hide("The window in front is always-on-top.", n);

        var show = new bool[n];
        for (var i = 0; i < n; i++)
        {
            show[i] = settings.Mode switch
            {
                DimMode.ActiveMonitor => i == active,
                DimMode.OtherMonitors => i != active,
                _ => true,
            };
        }
        if (!show.Any(s => s)) return DimPlan.Hide("Only one monitor, so there is no other monitor to dim.", n);
        var below = settings.KeepOwnerBright && fg.RootOwner != 0 ? fg.RootOwner : fg.Handle;
        return new DimPlan(DimAction.Show, "Dimming around the window in front.", show, below);
    }

    /// <summary>Full screen means: covers its whole monitor and has no title bar. A maximized
    /// window keeps its title bar, so it never counts, even when the taskbar hides itself.</summary>
    public static bool IsFullScreen(ForegroundInfo fg, RectI monitor) => !fg.HasCaption && fg.Bounds.Covers(monitor);
}

/// <summary>Steps an overlay's alpha towards a target, so a fade lasts about fadeMs whatever the distance.</summary>
public static class Fade
{
    public const int FrameMs = 15;

    /// <param name="start">The alpha when this fade began; sets the step size.</param>
    public static byte Step(byte current, byte target, byte start, int fadeMs)
    {
        if (fadeMs <= 0 || current == target) return target;
        var distance = Math.Abs(target - start);
        var perFrame = Math.Max(1, (int)Math.Ceiling((double)distance * FrameMs / fadeMs));
        if (current < target) return (byte)Math.Min(target, current + perFrame);
        return (byte)Math.Max(target, current - perFrame);
    }
}
