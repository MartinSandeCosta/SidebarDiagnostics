namespace Sidebar.Core;

public enum DockEdge { Left, Right }

// A signed physical-pixel rectangle, including monitors positioned left or above the primary display.
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public long Width => (long)Right - Left;
    public long Height => (long)Bottom - Top;
}

// Pure geometry for a dock anchored to a work-area edge.
public static class DockGeometry
{
    // Converts the requested DIP width to physical pixels and anchors it to the selected edge.
    public static PixelRect Calculate(PixelRect workArea, DockEdge edge, double widthDip, double dpi)
    {
        if (workArea.Right <= workArea.Left || workArea.Bottom <= workArea.Top)
            throw new ArgumentException("Work area bounds must form a positive rectangle.", nameof(workArea));
        if (!Enum.IsDefined(edge)) throw new ArgumentOutOfRangeException(nameof(edge));
        if (!double.IsFinite(widthDip) || widthDip <= 0) throw new ArgumentOutOfRangeException(nameof(widthDip));
        if (!double.IsFinite(dpi) || dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));

        var requested = widthDip * (dpi / 96d);
        var width = (long)Math.Clamp(Math.Round(requested, MidpointRounding.AwayFromZero), 1, workArea.Width);
        return edge == DockEdge.Left
            ? workArea with { Right = checked((int)(workArea.Left + width)) }
            : workArea with { Left = checked((int)(workArea.Right - width)) };
    }
}
