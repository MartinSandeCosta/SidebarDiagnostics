namespace Sidebar.Core;

/// A consistent view of one series, captured while no writer can change its history or watch.
public sealed record SeriesFrame(HistorySnapshot History, AlertRule? Rule,
    IReadOnlyList<AlertEvent> Events, AlertIncident? ActiveIncident);

public sealed class MonitoringSession
{
    private sealed class Channel(SeriesDescription series, AlertRule? rule)
    {
        public readonly SeriesHistory History = new(series);
        public readonly AlertRule? Rule = rule;
        public readonly AlertEvaluator? Watch = rule is null ? null : new(series, rule);
    }

    private readonly Dictionary<string, Channel> _channels = new(StringComparer.Ordinal);
    public IReadOnlyList<SeriesDescription> Series { get; }

    public MonitoringSession(IEnumerable<SeriesDescription> series,
        IReadOnlyDictionary<string, AlertRule>? watches = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        var descriptions = series.ToArray();
        foreach (var item in descriptions)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (!_channels.TryAdd(item.Id, new Channel(item, watches?.GetValueOrDefault(item.Id))))
                throw new ArgumentException($"Duplicate series: {item.Id}.", nameof(series));
        }

        if (watches is not null && watches.Keys.Any(id => !_channels.ContainsKey(id)))
            throw new ArgumentException("All watches must refer to configured series.", nameof(watches));
        Series = Array.AsReadOnly(descriptions);
    }

    private Channel Find(string id) => _channels.TryGetValue(id, out var channel)
        ? channel : throw new KeyNotFoundException($"Unknown series: {id}.");

    public bool Append(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var channel = Find(reading.Series.Id);
        lock (channel)
        {
            if (!channel.History.Append(reading)) return false;
            channel.Watch?.Accept(reading);
            return true;
        }
    }

    public SeriesFrame Capture(string id, long nowMs, int minutes)
    {
        var channel = Find(id);
        lock (channel)
        {
            IReadOnlyList<AlertEvent> events = channel.Watch is { } watch
                ? Array.AsReadOnly(watch.Events.ToArray()) : [];
            return new(channel.History.Snapshot(nowMs, minutes), channel.Rule, events, channel.Watch?.CurrentIncident);
        }
    }
}
