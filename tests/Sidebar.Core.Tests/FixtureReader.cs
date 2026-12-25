using System.Text.Json;

namespace Sidebar.Core.Tests;

internal static class FixtureReader
{
    public static JsonElement Load(string file)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, file)));
        return document.RootElement.Clone();
    }

    public static IEnumerable<Reading> Points(SeriesDescription series, JsonElement points)
    {
        if (points.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Expected an array of points for {series.Id}.");

        foreach (var point in points.EnumerateArray())
        {
            if (point.ValueKind != JsonValueKind.Array || point.GetArrayLength() != 2 ||
                point[0].ValueKind != JsonValueKind.Number || !point[0].TryGetInt64(out var at) || at < 0)
                throw new InvalidDataException($"Malformed point for {series.Id}.");

            var value = point[1];
            if (value.ValueKind == JsonValueKind.Number)
            {
                yield return Reading.Normalize(series, at, value.GetDouble());
                continue;
            }

            var status = (value.ValueKind == JsonValueKind.String ? value.GetString() : null) switch
            {
                "denied" => ReadingStatus.Denied,
                "missing" => ReadingStatus.Missing,
                "unavailable" => ReadingStatus.Unavailable,
                _ => throw new InvalidDataException($"Invalid status for {series.Id} at {at} ms.")
            };
            yield return Reading.NonNumeric(series, at, status);
        }
    }
}
