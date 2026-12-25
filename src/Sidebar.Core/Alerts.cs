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

public sealed class AlertEvaluator
{
    private readonly SeriesDescription _series;
    private readonly AlertRule _rule;
    private readonly List<AlertEvent> _events = [];
    private long? _pendingAt;
    private long? _recoveringAt;
    private long? _lastAt;
    private long? _lastEligibleOpening;
    private bool _gapBeforeDrop;

    public AlertEvaluator(SeriesDescription series, AlertRule? rule = null)
    {
        _series = series ?? throw new ArgumentNullException(nameof(series));
        _rule = rule ?? new AlertRule();
        Events = _events.AsReadOnly();
    }

    public IReadOnlyList<AlertEvent> Events { get; }
    public AlertIncident? CurrentIncident { get; private set; }

    public void Accept(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (reading.Series != _series)
            throw new ArgumentException("Reading belongs to another series.", nameof(reading));
        if (!_rule.Enabled || reading.AtMs <= _lastAt) return;

        var now = reading.AtMs;
        var gap = now - _lastAt > 2L * _series.PeriodMs;
        _lastAt = now;
        if (gap || reading.Status != ReadingStatus.Ok)
        {
            _pendingAt = _recoveringAt = null;
            if (CurrentIncident is { FirstDropAtMs: null }) _gapBeforeDrop = true;
            if (reading.Status != ReadingStatus.Ok) return;
        }

        if (CurrentIncident is null)
        {
            if (reading.Value < _rule.OpenAtLeast)
            {
                _pendingAt = null;
                return;
            }

            _pendingAt ??= now;
            if (now - _pendingAt.Value < _rule.OpenForMs) return;

            var eligible = _lastEligibleOpening is null || now - _lastEligibleOpening >= _rule.CooldownMs;
            if (eligible) _lastEligibleOpening = now;
            _gapBeforeDrop = false;
            CurrentIncident = new AlertIncident { FirstQualifyingAtMs = _pendingAt.Value, OpenedAtMs = now };
            _pendingAt = null;
            _events.Add(new AlertEvent(now, eligible ? "opened" : "opened-silent", CurrentIncident));
            return;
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
            return;
        }

        _recoveringAt ??= now;
        if (now - _recoveringAt.Value < _rule.ClearForMs) return;
        _events.Add(new AlertEvent(now, "cleared", CurrentIncident with { ClearedAtMs = now }));
        CurrentIncident = null;
        _recoveringAt = null;
    }
}
