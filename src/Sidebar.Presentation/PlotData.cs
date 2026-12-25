using Sidebar.Core;

namespace Sidebar.Presentation;

public sealed class PlotData
{
    public readonly record struct PlotPoint(double X, double Y, int Index);

    private readonly HistorySnapshot _snapshot;
    private readonly long _startMs;
    private readonly long _spanMs;

    public double Maximum { get; }
    public IReadOnlyList<IReadOnlyList<PlotPoint>> Segments { get; }

    public PlotData(HistorySnapshot snapshot)
    {
        _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        _startMs = snapshot.NowMs - snapshot.Minutes * 60_000L;
        _spanMs = snapshot.Minutes * 60_000L;
        Maximum = snapshot.Series.Unit == ReadingUnit.Percent
            ? 100d
            : Math.Max(1d, snapshot.Peak ?? 0d);
        Segments = BuildSegments();
    }

    public double XAt(long atMs)
    {
        if (_spanMs <= 0) return 0;
        return Math.Clamp((double)(atMs - _startMs) / _spanMs, 0, 1);
    }

    public int? HitTest(double x)
    {
        if (x is < 0 or > 1 || _snapshot.Observations.Count == 0) return null;
        var target = _startMs + x * _spanMs;
        var bestIndex = -1;
        var bestDistance = double.PositiveInfinity;
        for (var i = 0; i < _snapshot.Observations.Count; i++)
        {
            var distance = Math.Abs(_snapshot.Observations[i].AtMs - target);
            if (distance < bestDistance) { bestDistance = distance; bestIndex = i; }
        }
        return bestDistance <= _snapshot.Series.PeriodMs / 2d ? bestIndex : null;
    }

    private IReadOnlyList<IReadOnlyList<PlotPoint>> BuildSegments()
    {
        var result = new List<IReadOnlyList<PlotPoint>>();
        var current = new List<PlotPoint>();
        var breaks = _snapshot.BreakBeforeMs.ToHashSet();
        for (var i = 0; i < _snapshot.Observations.Count; i++)
        {
            var observation = _snapshot.Observations[i];
            if (observation.Status != ReadingStatus.Ok || breaks.Contains(observation.AtMs))
            {
                Flush(current, result);
                if (observation.Status != ReadingStatus.Ok) continue;
            }
            current.Add(new PlotPoint(XAt(observation.AtMs), 1d - observation.Value!.Value / Maximum, i));
        }
        Flush(current, result);
        return result;
    }

    private static void Flush(List<PlotPoint> current, List<IReadOnlyList<PlotPoint>> result)
    {
        if (current.Count == 0) return;
        result.Add(new List<PlotPoint>(current).AsReadOnly());
        current.Clear();
    }
}
