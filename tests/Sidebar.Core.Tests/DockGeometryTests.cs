using Sidebar.Core;

namespace Sidebar.Core.Tests;

public sealed class DockGeometryTests
{
    [Fact]
    public void Right_edge_converts_dip_and_preserves_signed_origin()
    {
        var result = DockGeometry.Calculate(new(-3840, -2160, 0, 0), DockEdge.Right, 200, 144);
        Assert.Equal(new PixelRect(-300, -2160, 0, 0), result);
    }

    [Fact]
    public void Left_edge_anchors_at_negative_work_area()
    {
        var result = DockGeometry.Calculate(new(-1920, -1000, 0, 1000), DockEdge.Left, 100, 96);
        Assert.Equal(new PixelRect(-1920, -1000, -1820, 1000), result);
    }

    [Fact]
    public void Dpi_only_change_recalculates_width()
    {
        var area = new PixelRect(0, 0, 1920, 1080);
        Assert.Equal(200, DockGeometry.Calculate(area, DockEdge.Right, 200, 96).Width);
        Assert.Equal(300, DockGeometry.Calculate(area, DockEdge.Right, 200, 144).Width);
    }

    [Fact]
    public void Rounds_away_from_zero_and_clamps_to_available_width()
    {
        Assert.Equal(1, DockGeometry.Calculate(new(0, 0, 10, 10), DockEdge.Left, 0.5, 96).Width);
        Assert.Equal(10, DockGeometry.Calculate(new(0, 0, 10, 10), DockEdge.Right, 10000, 96).Width);
    }

    [Fact]
    public void Signed_coordinates_do_not_overflow_at_extreme_widths()
    {
        var area = new PixelRect(int.MinValue, -1, int.MaxValue, 42);
        Assert.Equal(area, DockGeometry.Calculate(area, DockEdge.Right, double.MaxValue, 192));
        Assert.Equal(3, DockGeometry.Calculate(area, DockEdge.Left, 2, 120).Width);
    }

    [Fact]
    public void Rejects_invalid_inputs()
    {
        Assert.Throws<ArgumentException>(() => DockGeometry.Calculate(new(0, 0, 0, 10), DockEdge.Left, 1, 96));
        Assert.Throws<ArgumentOutOfRangeException>(() => DockGeometry.Calculate(new(0, 0, 10, 10), DockEdge.Left, 0, 96));
        Assert.Throws<ArgumentOutOfRangeException>(() => DockGeometry.Calculate(new(0, 0, 10, 10), DockEdge.Left, 1, double.NaN));
    }
}
