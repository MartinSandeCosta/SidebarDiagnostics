namespace Sidebar.Core;

public enum HistoryStatus
{
    Waiting,
    Ok,
    Missing,
    Unavailable,
    Denied,
    Stale
}

public readonly record struct HistoryObservation(long AtMs, ReadingStatus Status, double? Value);

public sealed record HistorySnapshot(
    SeriesDescription Series,
    long NowMs,
    int Minutes,
    IReadOnlyList<HistoryObservation> Observations,
    IReadOnlyList<long> BreakBeforeMs,
    int ValidCount,
    double? Latest,
    double? Mean,
    double? Peak,
    long? LastGoodMs,
    HistoryStatus Status);

public sealed class SeriesHistory
{
    private const long RetentionMs = 15 * 60 * 1000L;
    private readonly SeriesDescription _series;
    private readonly Queue<Reading> _readings = new();
    private Reading? _latest;
    private long? _lastGoodMs;

    public SeriesHistory(SeriesDescription series)
    {
        _series = series ?? throw new ArgumentNullException(nameof(series));
    }

    public bool Append(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (reading.Series != _series)
            throw new ArgumentException("The reading belongs to a different series.", nameof(reading));
        if (reading.AtMs <= _latest?.AtMs)
            return false;

        _readings.Enqueue(reading);
        _latest = reading;
        if (reading.Status == ReadingStatus.Ok)
            _lastGoodMs = reading.AtMs;

        var cutoff = reading.AtMs - RetentionMs;
        while (_readings.Count > 0 && _readings.Peek().AtMs <= cutoff)
            _readings.Dequeue();
        return true;
    }

    public HistorySnapshot Snapshot(long nowMs, int minutes)
    {
        if (nowMs < 0)
            throw new ArgumentOutOfRangeException(nameof(nowMs));
        if (minutes is not (1 or 5 or 15))
            throw new ArgumentOutOfRangeException(nameof(minutes));
        if (nowMs < _latest?.AtMs)
            throw new ArgumentOutOfRangeException(nameof(nowMs), "The snapshot cannot precede the latest reading.");

        var cutoff = nowMs - minutes * 60_000L;
        var observations = new List<HistoryObservation>();
        var breaks = new List<long>();
        var validCount = 0;
        double sum = 0;
        double? peak = null;
        var segmentPending = false;
        Reading? previous = null;

        foreach (var reading in _readings)
        {
            if (reading.AtMs <= cutoff || reading.AtMs > nowMs)
                continue;

            observations.Add(new HistoryObservation(reading.AtMs, reading.Status, reading.Value));
            if (reading.Status != ReadingStatus.Ok)
            {
                if (validCount > 0)
                    segmentPending = true;
                previous = reading;
                continue;
            }

            if (previous is not null && previous.Status == ReadingStatus.Ok &&
                reading.AtMs - previous.AtMs > 2L * _series.PeriodMs)
                segmentPending = true;
            if (segmentPending && validCount > 0)
                breaks.Add(reading.AtMs);
            segmentPending = false;
            validCount++;
            sum += reading.Value!.Value;
            peak = peak.HasValue ? Math.Max(peak.Value, reading.Value.Value) : reading.Value.Value;
            previous = reading;
        }

        var status = CurrentStatus(_latest, nowMs);
        var latest = status == HistoryStatus.Ok ? _latest!.Value : null;
        return new HistorySnapshot(_series, nowMs, minutes, observations.AsReadOnly(), breaks.AsReadOnly(), validCount, latest,
            validCount == 0 ? null : sum / validCount, peak, _lastGoodMs, status);
    }

    private HistoryStatus CurrentStatus(Reading? latest, long nowMs)
    {
        if (latest is null)
            return HistoryStatus.Waiting;
        if (latest.Status != ReadingStatus.Ok)
            return latest.Status switch
            {
                ReadingStatus.Missing => HistoryStatus.Missing,
                ReadingStatus.Unavailable => HistoryStatus.Unavailable,
                ReadingStatus.Denied => HistoryStatus.Denied,
                _ => HistoryStatus.Waiting
            };
        return nowMs - latest.AtMs > 2L * _series.PeriodMs ? HistoryStatus.Stale : HistoryStatus.Ok;
    }
}
