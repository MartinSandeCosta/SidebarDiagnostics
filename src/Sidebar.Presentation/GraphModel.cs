using System.Globalization;
using Sidebar.Core;

namespace Sidebar.Presentation;

public sealed record IncidentSummary(string Headline, string? Duration, long? MarkerMs);

/// A range change only queries the original session. It never advances an alert clock.
public sealed class GraphModel
{
    private readonly ReplaySession _session;
    private readonly TimeFormat _timeFormat;
    public Metric Metric { get; }
    public HistorySnapshot Data { get; }
    public PlotData Plot { get; }
    public long StartMs => Data.NowMs - Data.Minutes * 60_000L;
    public string Subtitle { get; }
    public string? Summary { get; }
    public string? Age => Metric.Age(Data);
    public double? Threshold { get; }
    public IReadOnlyList<IncidentSummary> Incidents { get; }
    public string? ThresholdLabel => Threshold is double threshold ? $"{Metric.Format(threshold)} threshold" : null;

    public GraphModel(ReplaySession session, Metric metric, int minutes = 5, TimeFormat? timeFormat = null)
    {
        _session = session;
        _timeFormat = timeFormat ?? TimeFormat.Replay;
        Metric = metric;
        Data = session.Snapshot(metric.Id, minutes);
        Plot = new PlotData(Data);
        var cadence = Data.Series.PeriodMs == 1000 ? "Every second" : $"Every {Seconds(Data.Series.PeriodMs)} s";
        Subtitle = $"Sample data · {Time(StartMs, false)} to {Time(Data.NowMs, false)} UTC · {cadence}";
        if (Data.ValidCount > 0)
            Summary = $"Latest  {metric.Describe(Data)}     Average  {metric.Format(Data.Mean!.Value)}     Peak  {metric.Format(Data.Peak!.Value)}";

        var overlaps = new List<IncidentSummary>();
        Incidents = overlaps.AsReadOnly();
        if (metric.Id != session.WatchedId || !session.Rule.Enabled) return;
        Threshold = session.Rule.OpenAtLeast;

        foreach (var e in session.Events.Where(e => e.IsCleared))
            Include(e.Incident);
        if (session.ActiveIncident is { } active) Include(active);

        void Include(AlertIncident incident)
        {
            if (incident.ClearedAtMs <= StartMs || incident.OpenedAtMs > Data.NowMs) return;
            var state = incident.ClearedAtMs is long cleared ? $"Cleared at {Time(cleared)}" : "Active";
            string? detail = incident.DurationMs is long duration
                ? $"At or above {metric.Format(Threshold.Value)} for {Seconds(duration)} seconds. The rule required {Seconds(session.Rule.OpenForMs)} seconds."
                : null;
            overlaps.Add(new($"High {metric.Group} at {Time(incident.OpenedAtMs)} · {state}", detail,
                incident.OpenedAtMs > StartMs ? incident.OpenedAtMs : null));
        }
    }

    private static string Seconds(long ms) => (ms / 1000d).ToString("0.###", CultureInfo.InvariantCulture);

    public string Time(long atMs, bool seconds = true) =>
        _timeFormat.Time(_session.OriginUtc.AddMilliseconds(atMs), seconds);

    public string Inspect(int index)
    {
        var point = Data.Observations[index];
        var value = point.Status switch
        {
            ReadingStatus.Ok => Metric.Format(point.Value!.Value),
            ReadingStatus.Unavailable => "Unavailable",
            ReadingStatus.Denied => "Access denied",
            _ => "No reading"
        };
        return $"{Time(point.AtMs)} UTC · {Metric.Title} · {value}";
    }

    public GraphModel Select(Metric metric) => new(_session, metric, Data.Minutes, _timeFormat);
    public GraphModel Range(int minutes) => new(_session, Metric, minutes, _timeFormat);
}
