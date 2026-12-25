using System.Globalization;
using System.Text.Json;
using Sidebar.Core;

namespace Sidebar.Presentation;

public sealed class ReplaySession
{
    private readonly Dictionary<string, SeriesHistory> _histories;
    public DateTimeOffset OriginUtc { get; }
    public long NowMs { get; }
    public DateTimeOffset NowUtc => OriginUtc.AddMilliseconds(NowMs);
    public IReadOnlyList<SeriesDescription> Series { get; }
    public string WatchedId { get; }
    public AlertRule Rule { get; }
    public IReadOnlyList<AlertEvent> Events { get; }
    public AlertIncident? ActiveIncident { get; }

    private ReplaySession(DateTimeOffset origin, long now, List<SeriesDescription> series,
        Dictionary<string, SeriesHistory> histories, string watchedId, AlertRule rule, AlertEvaluator evaluator)
    {
        OriginUtc = origin;
        NowMs = now;
        Series = series.AsReadOnly();
        _histories = histories;
        WatchedId = watchedId;
        Rule = rule;
        Events = Array.AsReadOnly(evaluator.Events.ToArray());
        ActiveIncident = evaluator.CurrentIncident;
    }

    public HistorySnapshot Snapshot(string id, int minutes) => _histories.TryGetValue(id, out var history)
        ? history.Snapshot(NowMs, minutes)
        : throw new KeyNotFoundException($"Unknown series: {id}.");

    private static readonly Dictionary<string, ReadingUnit> Known =
        Metric.All.ToDictionary(m => m.Id, m => m.Unit, StringComparer.Ordinal);

    public static ReplaySession Load(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        try
        {
            using var document = JsonDocument.Parse(input);
            var root = document.RootElement;
            if (Integer(root, "version") != 1) throw new InvalidDataException("Unsupported replay version.");
            var originText = String(root, "originUtc");
            if (!DateTimeOffset.TryParseExact(originText, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var origin))
                throw new InvalidDataException("Invalid UTC session origin.");
            long now = Integer(root, "nowMs");
            if (now < 0 || now > (DateTimeOffset.MaxValue - origin).Ticks / TimeSpan.TicksPerMillisecond)
                throw new InvalidDataException("Invalid session time.");

            var descriptions = new List<SeriesDescription>();
            var histories = new Dictionary<string, SeriesHistory>(StringComparer.Ordinal);
            var streams = Property(root, "streams");
            if (streams.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Expected streams array.");
            foreach (var stream in streams.EnumerateArray())
            {
                string id = String(stream, "id");
                if (!Known.TryGetValue(id, out var expected)) throw new InvalidDataException($"Unknown series: {id}.");
                string unit = String(stream, "unit");
                if (unit != (expected == ReadingUnit.Percent ? "percent" : "Mbps"))
                    throw new InvalidDataException($"Invalid unit for {id}.");
                long period = Integer(stream, "periodMs");
                if (period <= 0 || period > int.MaxValue) throw new InvalidDataException($"Invalid period for {id}.");
                var description = new SeriesDescription(id, expected, (int)period);
                if (!histories.TryAdd(id, new SeriesHistory(description)))
                    throw new InvalidDataException($"Duplicate series: {id}.");
                descriptions.Add(description);
            }
            if (descriptions.Count != Known.Count) throw new InvalidDataException("Session must contain all six series.");

            var watch = Property(root, "watch");
            string watchedId = String(watch, "seriesId");
            var watched = descriptions.Find(s => s.Id == watchedId)
                ?? throw new InvalidDataException($"Unknown watched series: {watchedId}.");
            var rule = new AlertRule(Number(watch, "openAtLeast"), Integer(watch, "openForMs"),
                Number(watch, "clearBelow"), Integer(watch, "clearForMs"), Integer(watch, "cooldownMs"),
                Boolean(watch, "enabled"));
            var evaluator = new AlertEvaluator(watched, rule);
            foreach (var stream in streams.EnumerateArray())
            {
                string id = String(stream, "id");
                var series = descriptions.Find(s => s.Id == id)!;
                var points = Property(stream, "points");
                if (points.ValueKind != JsonValueKind.Array) throw new InvalidDataException($"Invalid points for {id}.");
                foreach (var point in points.EnumerateArray())
                {
                    if (point.ValueKind != JsonValueKind.Array || point.GetArrayLength() != 2 ||
                        point[0].ValueKind != JsonValueKind.Number || !point[0].TryGetInt64(out long at) ||
                        at < 0 || at > now)
                        throw new InvalidDataException($"Invalid point timestamp for {id}.");
                    var value = point[1];
                    Reading reading;
                    if (value.ValueKind == JsonValueKind.Number)
                        reading = Reading.Normalize(series, at, value.GetDouble());
                    else if (value.ValueKind == JsonValueKind.Null)
                        reading = Reading.NonNumeric(series, at, ReadingStatus.Missing);
                    else
                    {
                        var status = value.ValueKind == JsonValueKind.String ? value.GetString() switch
                        {
                            "missing" => ReadingStatus.Missing,
                            "unavailable" => ReadingStatus.Unavailable,
                            "denied" => ReadingStatus.Denied,
                            _ => throw new InvalidDataException($"Invalid status for {id} at {at}.")
                        } : throw new InvalidDataException($"Invalid reading for {id} at {at}.");
                        reading = Reading.NonNumeric(series, at, status);
                    }
                    if (histories[id].Append(reading) && id == watchedId) evaluator.Accept(reading);
                }
            }
            return new ReplaySession(origin, now, descriptions, histories, watchedId, rule, evaluator);
        }
        catch (JsonException ex) { throw new InvalidDataException("Malformed replay JSON.", ex); }
        catch (ArgumentOutOfRangeException ex) { throw new InvalidDataException("Invalid replay metadata.", ex); }
    }

    private static JsonElement Property(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value)
            ? value : throw new InvalidDataException($"Missing replay field: {name}.");
    private static string String(JsonElement obj, string name)
    {
        var value = Property(obj, name);
        return value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()! : throw new InvalidDataException($"Invalid {name}.");
    }
    private static long Integer(JsonElement obj, string name)
    {
        var value = Property(obj, name);
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long n)
            ? n : throw new InvalidDataException($"Invalid {name}.");
    }
    private static double Number(JsonElement obj, string name)
    {
        var value = Property(obj, name);
        return value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double n) && double.IsFinite(n)
            ? n : throw new InvalidDataException($"Invalid {name}.");
    }
    private static bool Boolean(JsonElement obj, string name) => Property(obj, name).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw new InvalidDataException($"Invalid {name}.")
    };
}
