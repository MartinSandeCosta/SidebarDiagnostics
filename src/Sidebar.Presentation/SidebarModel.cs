using System.Globalization;
using Sidebar.Core;

namespace Sidebar.Presentation;

public sealed record Metric(string Id, string Group, string Device, string Label, string Title, ReadingUnit Unit)
{
    public static IReadOnlyList<Metric> All { get; } = Array.AsReadOnly<Metric>(
    [
        new("cpu.total.busy", "CPU", "", "Busy", "CPU busy time", ReadingUnit.Percent),
        new("ram.physical.used", "RAM", "", "Used", "Physical memory used", ReadingUnit.Percent),
        new("gpu.0.3d", "GPU", "", "3D usage", "GPU 3D usage", ReadingUnit.Percent),
        new("volume.c.used", "Drives", "C:", "Space used", "C: space used", ReadingUnit.Percent),
        new("net.wifi.down", "Network", "Wi-Fi", "Download", "Wi-Fi download", ReadingUnit.Mbps),
        new("net.wifi.up", "Network", "Wi-Fi", "Upload", "Wi-Fi upload", ReadingUnit.Mbps)
    ]);

    public string UnitText => Unit switch
    {
        ReadingUnit.Percent => "%",
        ReadingUnit.Mbps => "Mbps",
        ReadingUnit.Megabytes => "MB",
        ReadingUnit.Gigabytes => "GB",
        _ => throw new ArgumentOutOfRangeException(nameof(Unit))
    };

    public string Format(double value) => Math.Round(value, 1, MidpointRounding.ToEven)
        .ToString("#,0.#", CultureInfo.GetCultureInfo("en-US")) + (Unit == ReadingUnit.Percent ? "%" : " " + UnitText);

    public string Describe(HistorySnapshot snapshot) => snapshot.Status switch
    {
        HistoryStatus.Ok => Format(snapshot.Latest!.Value),
        HistoryStatus.Waiting => "Waiting",
        HistoryStatus.Stale => "Stale",
        HistoryStatus.Denied => "Access denied",
        HistoryStatus.Unavailable => "Unavailable",
        _ => "No reading"
    };

    public static string? Age(HistorySnapshot snapshot) =>
        snapshot.Status == HistoryStatus.Stale && snapshot.LastGoodMs is long last
            ? $"Last read {(snapshot.NowMs - last) / 1000} s ago" : null;
}

public sealed record MetricRow(Metric Metric, string Value, string? Detail, double? Capacity, string? Warning)
{
    public string AccessibleName => string.Join(", ", new[]
    {
        Metric.Group, Metric.Device, Metric.Label, Value, Detail, Warning,
        Metric.Unit switch
        {
            ReadingUnit.Percent => "percent",
            ReadingUnit.Mbps => "megabits per second",
            ReadingUnit.Megabytes => "megabytes",
            ReadingUnit.Gigabytes => "gigabytes",
            _ => throw new ArgumentOutOfRangeException(nameof(Metric.Unit))
        }
    }.Where(part => !string.IsNullOrEmpty(part)));
}

public sealed record MetricGroup(string Name, string Device, IReadOnlyList<MetricRow> Rows);

public sealed class SidebarModel
{
    public string Clock { get; }
    public string Date { get; }
    public IReadOnlyList<MetricGroup> Groups { get; }
    public double Width { get; }

    public SidebarModel(ReplaySession session, double width = 180, TimeFormat? timeFormat = null)
    {
        if (!double.IsFinite(width) || width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        Width = width;
        var format = timeFormat ?? TimeFormat.Replay;
        Clock = format.Clock(session.NowUtc);
        Date = format.Date(session.NowUtc);

        MetricRow Row(Metric metric)
        {
            var snapshot = session.Snapshot(metric.Id, 1);
            var warning = metric.Id == session.WatchedId && session.ActiveIncident is { } active
                ? $"High {metric.Group} since {format.Time(session.OriginUtc.AddMilliseconds(active.OpenedAtMs))}" : null;
            return new(metric, metric.Describe(snapshot), Metric.Age(snapshot),
                metric.Id == "volume.c.used" ? snapshot.Latest : null, warning);
        }

        Groups = Metric.All.GroupBy(m => (m.Group, m.Device))
            .Select(g => new MetricGroup(g.Key.Group, g.Key.Device, g.Select(Row).ToArray())).ToArray();
    }
}
