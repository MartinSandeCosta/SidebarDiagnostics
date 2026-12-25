using Sidebar.Core;
using Sidebar.Presentation;

namespace Sidebar.Presentation.Tests;

public sealed class PlotDataTests
{
    private static HistorySnapshot Snapshot(ReadingUnit unit, params (long At, double? Value)[] points)
    {
        var series = new SeriesDescription("test", unit, 5_000);
        var history = new SeriesHistory(series);
        foreach (var point in points)
            history.Append(point.Value.HasValue ? Reading.Normalize(series, point.At, point.Value) : Reading.NonNumeric(series, point.At, ReadingStatus.Missing));
        return history.Snapshot(60_000, 1);
    }

    [Fact]
    public void EmptyAndSingleSnapshotsHaveExpectedShape()
    {
        var empty = new PlotData(Snapshot(ReadingUnit.Percent));
        Assert.Equal(100, empty.Maximum);
        Assert.Empty(empty.Segments);
        Assert.Null(empty.HitTest(.5));

        var one = new PlotData(Snapshot(ReadingUnit.Percent, (30_000, 50)));
        var point = Assert.Single(Assert.Single(one.Segments));
        Assert.Equal(0, point.Index);
        Assert.Equal(.5, point.X, 10);
        Assert.Equal(.5, point.Y, 10);
    }

    [Fact]
    public void SplitsAtInvalidAndExactGapsAndLooksUpActualObservations()
    {
        var data = new PlotData(Snapshot(ReadingUnit.Percent,
            (10_000, 20), (15_000, null), (20_000, 40), (40_001, 60), (45_001, 80)));
        Assert.Equal(3, data.Segments.Count);
        Assert.Equal(new[] { 0 }, data.Segments[0].Select(p => p.Index));
        Assert.Equal(new[] { 2 }, data.Segments[1].Select(p => p.Index));
        Assert.Equal(new[] { 3, 4 }, data.Segments[2].Select(p => p.Index));
        Assert.Equal(2, data.HitTest(data.XAt(20_000)));
        Assert.Null(data.HitTest(data.XAt(30_000)));
    }

    [Fact]
    public void MbitMaximumIsPositiveAndIncludesPeak()
    {
        var data = new PlotData(Snapshot(ReadingUnit.Mbps, (30_000, 12.5)));
        Assert.Equal(12.5, data.Maximum);
        Assert.Equal(0, Assert.Single(Assert.Single(data.Segments)).Y, 10);
    }
}
