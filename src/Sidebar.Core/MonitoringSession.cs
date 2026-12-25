namespace Sidebar.Core;

/// A consistent view of one series, captured while no writer can change its history or watch.
public sealed record SeriesFrame(HistorySnapshot History, AlertRule? Rule,
    IReadOnlyList<AlertEvent> Events, AlertIncident? ActiveIncident, long? SnoozedUntilMs = null);

public sealed class MonitoringSession
{
    private static readonly AlertRetention DefaultRetention = new(15 * 60_000, 1024);

    private sealed class Channel(SeriesDescription series, AlertRule? rule, AlertRetention retention)
    {
        public readonly SeriesHistory History = new(series);
        public readonly AlertRule? Rule = rule;
        public readonly AlertEvaluator? Watch = rule is null ? null : new(series, rule, retention);
    }

    private readonly Dictionary<string, Channel> _channels = new(StringComparer.Ordinal);
    public IReadOnlyList<SeriesDescription> Series { get; }

    public MonitoringSession(IEnumerable<SeriesDescription> series,
        IReadOnlyDictionary<string, AlertRule>? watches = null, AlertRetention? retention = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        var descriptions = series.ToArray();
        foreach (var item in descriptions)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (!_channels.TryAdd(item.Id, new Channel(item, watches?.GetValueOrDefault(item.Id),
                    retention ?? DefaultRetention)))
                throw new ArgumentException($"Duplicate series: {item.Id}.", nameof(series));
        }

        if (watches is not null && watches.Keys.Any(id => !_channels.ContainsKey(id)))
            throw new ArgumentException("All watches must refer to configured series.", nameof(watches));
        Series = Array.AsReadOnly(descriptions);
    }

    private Channel Find(string id) => _channels.TryGetValue(id, out var channel)
        ? channel : throw new KeyNotFoundException($"Unknown series: {id}.");

    public bool Append(Reading reading) => Append(reading, out _);

    // Only the writer sees the one-time delivery decision. Snapshots can be read repeatedly.
    public bool Append(Reading reading, out AlertEvent? notification)
    {
        notification = null;
        ArgumentNullException.ThrowIfNull(reading);
        var channel = Find(reading.Series.Id);
        lock (channel)
        {
            if (!channel.History.Append(reading)) return false;
            if (channel.Watch?.Accept(reading) is { NotificationEligible: true } opening)
                notification = opening;
            return true;
        }
    }

    public void SnoozeUntil(string id, long? untilMs)
    {
        var channel = Find(id);
        lock (channel)
        {
            var watch = channel.Watch ?? throw new InvalidOperationException("No watch configured for this series.");
            watch.SnoozeUntil(untilMs);
        }
    }

    public SeriesFrame Capture(string id, long nowMs, int minutes)
    {
        var channel = Find(id);
        lock (channel)
        {
            var history = channel.History.Snapshot(nowMs, minutes);
            channel.Watch?.Prune(nowMs);
            IReadOnlyList<AlertEvent> events = channel.Watch is { } watch
                ? Array.AsReadOnly(watch.Events.ToArray()) : [];
            var until = channel.Watch?.SnoozedUntilMs;
            return new(history, channel.Rule, events, channel.Watch?.CurrentIncident, until > nowMs ? until : null);
        }
    }
}
