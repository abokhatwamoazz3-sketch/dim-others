namespace DimOthers.Core;

/// <summary>A rectangle in physical screen pixels, Right and Bottom exclusive (like Win32 RECT).</summary>
public readonly record struct RectI(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public long IntersectionArea(RectI o)
    {
        var w = (long)Math.Min(Right, o.Right) - Math.Max(Left, o.Left);
        var h = (long)Math.Min(Bottom, o.Bottom) - Math.Max(Top, o.Top);
        return w > 0 && h > 0 ? w * h : 0;
    }

    public bool Covers(RectI o) => Left <= o.Left && Top <= o.Top && Right >= o.Right && Bottom >= o.Bottom;
}

public static class Monitors
{
    /// <summary>The monitor that shows most of the window, or -1 when it is on none.</summary>
    public static int IndexFor(RectI window, IReadOnlyList<RectI> monitors)
    {
        var best = -1;
        long bestArea = 0;
        for (var i = 0; i < monitors.Count; i++)
        {
            var a = window.IntersectionArea(monitors[i]);
            if (a > bestArea) { bestArea = a; best = i; }
        }
        return best;
    }
}
