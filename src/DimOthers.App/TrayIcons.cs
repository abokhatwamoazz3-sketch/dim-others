using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace DimOthers.App;

/// <summary>Draws the tray icons at run time, so the repo needs no image files.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Make(Color fill)
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, size - 2, size - 2);
            // A circle, half bright and half dark: one window lit, the rest dimmed.
            using var bright = new SolidBrush(fill);
            using var dark = new SolidBrush(Color.FromArgb(60, 60, 60));
            g.FillPie(dark, r.X, r.Y, r.Width, r.Height, 90, 180);
            g.FillPie(bright, r.X, r.Y, r.Width, r.Height, 270, 180);
            using var pen = new Pen(Color.White, 1);
            g.DrawEllipse(pen, r.X, r.Y, r.Width, r.Height);
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
}
