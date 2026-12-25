namespace Sidebar.Core;

public sealed record AlertRule
{
    public double OpenAtLeast { get; }
    public long OpenForMs { get; }
    public double ClearBelow { get; }
    public long ClearForMs { get; }
    public long CooldownMs { get; }
    public bool Enabled { get; }

    public AlertRule(double openAtLeast = 85, long openForMs = 30_000,
        double clearBelow = 75, long clearForMs = 30_000, long cooldownMs = 300_000,
        bool enabled = false)
    {
        if (!double.IsFinite(openAtLeast)) throw new ArgumentOutOfRangeException(nameof(openAtLeast));
        if (!double.IsFinite(clearBelow) || clearBelow > openAtLeast)
            throw new ArgumentOutOfRangeException(nameof(clearBelow));
        ArgumentOutOfRangeException.ThrowIfNegative(openForMs);
        ArgumentOutOfRangeException.ThrowIfNegative(clearForMs);
        ArgumentOutOfRangeException.ThrowIfNegative(cooldownMs);
        OpenAtLeast = openAtLeast;
        OpenForMs = openForMs;
        ClearBelow = clearBelow;
        ClearForMs = clearForMs;
        CooldownMs = cooldownMs;
        Enabled = enabled;
    }
}

public sealed record AlertIncident
{
    public long FirstQualifyingAtMs { get; init; }
    public long OpenedAtMs { get; init; }
    public long? FirstDropAtMs { get; init; }
    public long? ClearedAtMs { get; init; }
    public long? DurationMs { get; init; }
}

public sealed record AlertEvent(long AtMs, string Kind, AlertIncident Incident)
{
    public bool NotificationEligible => Kind == "opened";
    public bool IsOpening => Kind is "opened" or "opened-silent";
    public bool IsCleared => Kind == "cleared";
}

public sealed record AlertRetention
{
    public long MaxAgeMs { get; }
    public int MaxEvents { get; }

    public AlertRetention(long maxAgeMs, int maxEvents)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAgeMs);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEvents);
        MaxAgeMs = maxAgeMs;
        MaxEvents = maxEvents;
    }
}

public sealed class AlertEvaluator
{
    private readonly SeriesDescription _series;
    private readonly AlertRule _rule;
    private readonly AlertRetention? _retention;
    private long _prunedAt;
    private readonly List<AlertEvent> _events = [];
    private long? _pendingAt;
    private long? _recoveringAt;
    private long? _lastAt;
    private long? _lastEligibleOpening;
    private bool _gapBeforeDrop;

    public AlertEvaluator(SeriesDescription series, AlertRule? rule = null, AlertRetention? retention = null)
    {
        _series = series ?? throw new ArgumentNullException(nameof(series));
        _rule = rule ?? new AlertRule();
        _retention = retention;
        Events = _events.AsReadOnly();
    }

    public IReadOnlyList<AlertEvent> Events { get; }
    public AlertIncident? CurrentIncident { get; private set; }

    public long? SnoozedUntilMs { get; private set; }

    public void SnoozeUntil(long? untilMs)
    {
        if (untilMs < 0) throw new ArgumentOutOfRangeException(nameof(untilMs));
        SnoozedUntilMs = untilMs;
    }

    // Retention affects the event history only, never the active incident or cooldown.
    public void Prune(long nowMs)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(nowMs);
        if (_retention is null) return;
        _prunedAt = Math.Max(_prunedAt, nowMs);
        int expired = 0;
        while (expired < _events.Count && _prunedAt - _events[expired].AtMs >= _retention.MaxAgeMs)
            expired++;
        int remove = Math.Max(expired, _events.Count - _retention.MaxEvents);
        if (remove > 0) _events.RemoveRange(0, remove);
    }

    private AlertEvent Record(AlertEvent transition)
    {
        _events.Add(transition);
        Prune(Math.Max(_prunedAt, transition.AtMs));
        return transition;
    }

    public AlertEvent? Accept(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (reading.Series != _series)
            throw new ArgumentException("Reading belongs to another series.", nameof(reading));
        if (!_rule.Enabled || reading.AtMs <= _lastAt) return null;

        var now = reading.AtMs;
        Prune(now);
        var gap = now - _lastAt > 2L * _series.PeriodMs;
        _lastAt = now;
        if (gap || reading.Status != ReadingStatus.Ok)
        {
            _pendingAt = _recoveringAt = null;
            if (CurrentIncident is { FirstDropAtMs: null }) _gapBeforeDrop = true;
            if (reading.Status != ReadingStatus.Ok) return null;
        }

        if (CurrentIncident is null)
        {
            if (reading.Value < _rule.OpenAtLeast)
            {
                _pendingAt = null;
                return null;
            }

            _pendingAt ??= now;
            if (now - _pendingAt.Value < _rule.OpenForMs) return null;

            var eligible = (_retention is null || _prunedAt - now < _retention.MaxAgeMs) &&
                (SnoozedUntilMs is null || now >= SnoozedUntilMs) &&
                (_lastEligibleOpening is null || now - _lastEligibleOpening >= _rule.CooldownMs);
            if (eligible) _lastEligibleOpening = now;
            _gapBeforeDrop = false;
            CurrentIncident = new AlertIncident { FirstQualifyingAtMs = _pendingAt.Value, OpenedAtMs = now };
            _pendingAt = null;
            return Record(new AlertEvent(now, eligible ? "opened" : "opened-silent", CurrentIncident));
        }

        if (reading.Value < _rule.OpenAtLeast && CurrentIncident.FirstDropAtMs is null)
        {
            CurrentIncident = CurrentIncident with
            {
                FirstDropAtMs = now,
                DurationMs = _gapBeforeDrop ? null : now - CurrentIncident.FirstQualifyingAtMs
            };
        }

        if (reading.Value >= _rule.ClearBelow)
        {
            _recoveringAt = null;
            return null;
        }

        _recoveringAt ??= now;
        if (now - _recoveringAt.Value < _rule.ClearForMs) return null;
        var cleared = Record(new AlertEvent(now, "cleared", CurrentIncident with { ClearedAtMs = now }));
        CurrentIncident = null;
        _recoveringAt = null;
        return cleared;
    }
}
