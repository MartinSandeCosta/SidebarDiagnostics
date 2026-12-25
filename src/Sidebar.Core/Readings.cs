namespace Sidebar.Core;

public enum ReadingUnit { Percent, Mbps, Megabytes, Gigabytes }
public enum ReadingStatus { Ok, Missing, Unavailable, Denied }

public sealed record SeriesDescription
{
    public string Id { get; }
    public ReadingUnit Unit { get; }
    public int PeriodMs { get; }

    public SeriesDescription(string id, ReadingUnit unit, int periodMs)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Series ID is required.", nameof(id));
        if (!Enum.IsDefined(unit)) throw new ArgumentOutOfRangeException(nameof(unit));
        if (periodMs <= 0) throw new ArgumentOutOfRangeException(nameof(periodMs));
        Id = id;
        Unit = unit;
        PeriodMs = periodMs;
    }
}

public sealed record Reading
{
    public SeriesDescription Series { get; }
    public long AtMs { get; }
    public ReadingStatus Status { get; }
    public double? Value { get; }

    public Reading(SeriesDescription series, long atMs, ReadingStatus status, double? value = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        if (atMs < 0) throw new ArgumentOutOfRangeException(nameof(atMs));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == ReadingStatus.Ok && (!value.HasValue || !double.IsFinite(value.Value) || !InRange(series.Unit, value.Value)))
            throw new ArgumentException("An ok reading must be finite and within its unit range.", nameof(value));
        if (status != ReadingStatus.Ok && value.HasValue) throw new ArgumentException("Nonnumeric readings have no value.", nameof(value));
        Series = series;
        AtMs = atMs;
        Status = status;
        Value = value;
    }

    public static Reading Normalize(SeriesDescription series, long atMs, double? value)
    {
        ArgumentNullException.ThrowIfNull(series);
        var valid = value.HasValue && double.IsFinite(value.Value) && InRange(series.Unit, value.Value);
        return new(series, atMs, valid ? ReadingStatus.Ok : ReadingStatus.Missing, valid ? value : null);
    }

    public static Reading NonNumeric(SeriesDescription series, long atMs, ReadingStatus status) =>
        new(series, atMs, status);

    private static bool InRange(ReadingUnit unit, double value) => unit switch
    {
        ReadingUnit.Percent => value is >= 0 and <= 100,
        ReadingUnit.Mbps or ReadingUnit.Megabytes or ReadingUnit.Gigabytes => value >= 0,
        _ => false
    };
}

public sealed class ReadingReplay
{
    private readonly Dictionary<string, long> _last = new(StringComparer.Ordinal);
    public bool Accept(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        if (_last.TryGetValue(reading.Series.Id, out var previous) && reading.AtMs <= previous) return false;
        _last[reading.Series.Id] = reading.AtMs;
        return true;
    }
}
