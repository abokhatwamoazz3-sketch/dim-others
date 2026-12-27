using DimOthers.Core;

namespace DimOthers.App;

/// <summary>
/// A black, see-through, click-through window covering one monitor. It never takes the
/// focus, never shows in Alt+Tab or the taskbar, and every click passes to the window below.
/// </summary>
internal sealed class OverlayForm : Form
{
    private RectI _bounds;

    public OverlayForm(RectI bounds)
    {
        _bounds = bounds;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.Black;
        AutoScaleMode = AutoScaleMode.None;
        Text = "dim-others overlay";
    }

    public byte Alpha { get; private set; }
    public bool IsShown { get; private set; }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SetAlpha(0);
        Place(_bounds);
    }

    /// <summary>Sizes the window in physical pixels, bypassing WinForms' DPI scaling.</summary>
    public void Place(RectI bounds)
    {
        _bounds = bounds;
        Native.SetWindowPos(Handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER | 0x0004 /* SWP_NOZORDER */);
    }

    public void SetAlpha(byte alpha)
    {
        Alpha = alpha;
        Native.SetLayeredWindowAttributes(Handle, 0, alpha, Native.LWA_ALPHA);
    }

    public void ShowQuietly()
    {
        if (IsShown) return;
        Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
        IsShown = true;
    }

    public void HideQuietly()
    {
        if (!IsShown) return;
        Native.ShowWindow(Handle, Native.SW_HIDE);
        IsShown = false;
    }

    /// <summary>Puts the overlay directly below the given window. Returns false if it was already there.</summary>
    public bool PutBelow(IntPtr window)
    {
        if (Native.GetWindow(Handle, Native.GW_HWNDPREV) == window) return false;
        Native.SetWindowPos(Handle, window, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        // When the monitor's scale changes, keep covering it exactly instead of letting WinForms resize the form.
        if (m.Msg == Native.WM_DPICHANGED) { Place(_bounds); return; }
        base.WndProc(ref m);
    }
}
