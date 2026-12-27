using System.Diagnostics;
using DimOthers.Core;
using Microsoft.Win32;

namespace DimOthers.App;

/// <summary>
/// Keeps one overlay per monitor directly beneath the window you're using.
/// Window changes are not hidden and re-shown, only re-stacked, so switching never flickers.
/// </summary>
internal sealed class Dimmer : IDisposable
{
    private readonly Func<DimSettings> _settings;
    private readonly Func<bool> _paused;
    private readonly List<OverlayForm> _overlays = new();
    private readonly List<RectI> _monitors = new();
    private readonly Native.WinEventProc _eventProc;
    private readonly List<IntPtr> _hooks = new();
    private readonly System.Windows.Forms.Timer _fadeTimer = new() { Interval = Fade.FrameMs };
    private readonly System.Windows.Forms.Timer _watchTimer = new() { Interval = 500 };
    private readonly Dictionary<OverlayForm, (byte Start, byte Target)> _fades = new();
    private DimPlan? _last;
    private IntPtr _insertBelow;

    public string LastReason => _last?.Reason ?? "";

    public Dimmer(Func<DimSettings> settings, Func<bool> paused)
    {
        _settings = settings;
        _paused = paused;
        _eventProc = OnWinEvent;
        _fadeTimer.Tick += (_, _) => FadeFrame();
        // Some apps re-stack windows without changing the foreground; this catches that cheaply.
        _watchTimer.Tick += (_, _) => Update(force: false, restack: true);
    }

    public void Start()
    {
        BuildOverlays();
        void Hook(uint min, uint max) =>
            _hooks.Add(Native.SetWinEventHook(min, max, IntPtr.Zero, _eventProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS));
        Hook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND);
        Hook(Native.EVENT_SYSTEM_MINIMIZESTART, Native.EVENT_SYSTEM_MINIMIZEEND);
        Hook(Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_LOCATIONCHANGE);
        if (_hooks.Any(h => h == IntPtr.Zero)) throw new InvalidOperationException("Could not watch window changes.");
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        _watchTimer.Start();
        Update(force: true, restack: true);
    }

    private void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        // Location changes fire for the mouse cursor and every control too; only the window in front matters.
        if (evt == Native.EVENT_OBJECT_LOCATIONCHANGE && (idObject != Native.OBJID_WINDOW || hwnd != Native.GetForegroundWindow())) return;
        if (evt == Native.EVENT_SYSTEM_FOREGROUND) _names.Clear(); // a process id can be reused by a new app
        Update(force: false, restack: true);
    }

    private void OnDisplayChanged(object? sender, EventArgs e)
    {
        BuildOverlays();
        Update(force: true, restack: true);
    }

    private void BuildOverlays()
    {
        foreach (var o in _overlays) o.Dispose();
        _overlays.Clear();
        _monitors.Clear();
        _fades.Clear();
        foreach (var s in Screen.AllScreens)
        {
            // In a per-monitor DPI aware process these are physical pixels.
            var b = s.Bounds;
            var r = new RectI(b.Left, b.Top, b.Right, b.Bottom);
            _monitors.Add(r);
            var o = new OverlayForm(r);
            _ = o.Handle; // create the window now, hidden
            _overlays.Add(o);
        }
        _last = null;
    }

    /// <summary>Re-reads the window in front and moves, shows or hides the overlays as needed.</summary>
    public void Update(bool force, bool restack)
    {
        var settings = _settings();
        var plan = DimPlanner.Plan(settings, _paused(), Describe(Native.GetForegroundWindow()), _monitors);
        if (plan.Action == DimAction.Keep) return;
        var changed = force || !plan.SameAs(_last);
        _last = plan;
        _insertBelow = new IntPtr(plan.InsertBelow);
        for (var i = 0; i < _overlays.Count; i++)
        {
            var o = _overlays[i];
            var show = plan.Action == DimAction.Show && plan.ShowOn[i];
            if (show)
            {
                if (changed || restack) o.PutBelow(_insertBelow);
                o.ShowQuietly();
                FadeTo(o, settings.Alpha);
            }
            else if (o.IsShown)
            {
                FadeTo(o, 0);
            }
        }
    }

    private void FadeTo(OverlayForm o, byte target)
    {
        if (o.Alpha == target && !_fades.ContainsKey(o))
        {
            if (target == 0) o.HideQuietly();
            return;
        }
        if (_settings().FadeMs <= 0)
        {
            o.SetAlpha(target);
            if (target == 0) o.HideQuietly();
            return;
        }
        if (_fades.TryGetValue(o, out var f) && f.Target == target) return;
        _fades[o] = (o.Alpha, target);
        _fadeTimer.Start();
    }

    private void FadeFrame()
    {
        var ms = _settings().FadeMs;
        foreach (var (o, f) in _fades.ToList())
        {
            var next = Fade.Step(o.Alpha, f.Target, f.Start, ms);
            o.SetAlpha(next);
            if (next != f.Target) continue;
            _fades.Remove(o);
            if (next == 0) o.HideQuietly();
        }
        if (_fades.Count == 0) _fadeTimer.Stop();
    }

    // Window events fire often (dragging a window sends dozens a second), so process names are cached.
    private readonly Dictionary<uint, string> _names = new();

    private string ProcessName(uint pid)
    {
        if (_names.TryGetValue(pid, out var n)) return n;
        if (_names.Count > 200) _names.Clear();
        try { using var p = Process.GetProcessById((int)pid); n = p.ProcessName; }
        catch (ArgumentException) { n = ""; /* already exited */ }
        return _names[pid] = n;
    }

    private ForegroundInfo? Describe(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindowVisible(hwnd) || Native.IsIconic(hwnd)) return null;
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        var name = ProcessName(pid);
        Native.GetWindowRect(hwnd, out var r);
        var style = Native.GetWindowLong(hwnd, Native.GWL_STYLE);
        var ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
        var owner = Native.GetAncestor(hwnd, Native.GA_ROOTOWNER);
        if (owner == hwnd || !Native.IsWindowVisible(owner)) owner = IntPtr.Zero;
        return new ForegroundInfo(hwnd.ToInt64(), (int)pid, name, Native.ClassOf(hwnd),
            new RectI(r.Left, r.Top, r.Right, r.Bottom), owner.ToInt64(),
            HasCaption: (style & Native.WS_CAPTION) == Native.WS_CAPTION,
            IsTopmost: (ex & Native.WS_EX_TOPMOST) != 0);
    }

    public void Dispose()
    {
        _watchTimer.Dispose();
        _fadeTimer.Dispose();
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        foreach (var h in _hooks) if (h != IntPtr.Zero) Native.UnhookWinEvent(h);
        _hooks.Clear();
        foreach (var o in _overlays) o.Dispose();
        _overlays.Clear();
    }
}
