using System.Text.Json;
using Sidebar.Core;

namespace Sidebar.Core.Tests;

public sealed class HistoryTests
{
    [Fact]
    public void Cases_expectWindow_contract_is_fully_preserved()
    {
        var root = FixtureReader.Load("cases.json");
        foreach (var item in root.GetProperty("cases").EnumerateArray())
        {
            if (!item.TryGetProperty("expectWindow", out var expected) || expected.ValueKind == JsonValueKind.Null) continue;
            var series = new SeriesDescription(root.GetProperty("seriesId").GetString()!, Enum.Parse<ReadingUnit>(root.GetProperty("unit").GetString()!, true), item.GetProperty("periodMs").GetInt32());
            var history = new SeriesHistory(series);
            foreach (var reading in FixtureReader.Points(series, item.GetProperty("points"))) history.Append(reading);
            var snapshot = history.Snapshot(expected.GetProperty("nowMs").GetInt64(), expected.GetProperty("minutes").GetInt32());
            Assert.Equal(expected.GetProperty("status").GetString(), snapshot.Status.ToString().ToLowerInvariant());
            AssertNullableDouble(expected.GetProperty("latest"), snapshot.Latest);
            Assert.Equal(expected.GetProperty("validCount").GetInt32(), snapshot.ValidCount);
            AssertNullableDouble(expected.GetProperty("mean"), snapshot.Mean);
            AssertNullableDouble(expected.GetProperty("peak"), snapshot.Peak);
            Assert.Equal(expected.GetProperty("breakBeforeMs").EnumerateArray().Select(x => x.GetInt64()), snapshot.BreakBeforeMs);
        }
    }

    [Fact]
    public void Session_cpu_windows_match_all_three_reference_summaries()
    {
        var root = FixtureReader.Load("session.json");
        var stream = root.GetProperty("streams").EnumerateArray().Single(x => x.GetProperty("id").GetString() == "cpu.total.busy");
        var series = new SeriesDescription(stream.GetProperty("id").GetString()!, Enum.Parse<ReadingUnit>(stream.GetProperty("unit").GetString()!, true), stream.GetProperty("periodMs").GetInt32());
        var history = new SeriesHistory(series);
        foreach (var reading in FixtureReader.Points(series, stream.GetProperty("points"))) history.Append(reading);
        foreach (var expected in root.GetProperty("expectCpuWindows").EnumerateArray())
        {
            var snapshot = history.Snapshot(root.GetProperty("nowMs").GetInt64(), expected.GetProperty("minutes").GetInt32());
            Assert.Equal(expected.GetProperty("latest").GetDouble(), snapshot.Latest);
            Assert.Equal(expected.GetProperty("validCount").GetInt32(), snapshot.ValidCount);
            Assert.True(Math.Abs(expected.GetProperty("mean").GetDouble() - snapshot.Mean!.Value) < 0.000001);
            Assert.Equal(expected.GetProperty("peak").GetDouble(), snapshot.Peak);
        }
    }

    [Fact]
    public void Status_becomes_stale_without_turning_latest_into_zero()
    {
        var series = new SeriesDescription("cpu", ReadingUnit.Percent, 1_000);
        var history = new SeriesHistory(series);
        history.Append(Reading.Normalize(series, 0, 42));

        Assert.Equal(HistoryStatus.Ok, history.Snapshot(2_000, 1).Status);
        var stale = history.Snapshot(2_001, 1);
        Assert.Equal(HistoryStatus.Stale, stale.Status);
        Assert.Null(stale.Latest);
        Assert.Equal(1, stale.ValidCount);
        Assert.Equal(42, stale.Mean);
        Assert.Equal(0, stale.LastGoodMs);
    }

    [Fact]
    public void History_is_bounded_per_series_and_snapshots_do_not_change()
    {
        var cpu = new SeriesDescription("cpu", ReadingUnit.Percent, 1_000);
        var other = new SeriesDescription("other", ReadingUnit.Percent, 1_000);
        var history = new SeriesHistory(cpu);
        var otherHistory = new SeriesHistory(other);
        for (var at = 0; at <= 3_600_000; at += 1_000)
        {
            history.Append(Reading.Normalize(cpu, at, at % 100));
            otherHistory.Append(Reading.Normalize(other, at, 99));
        }
        var old = history.Snapshot(3_600_000, 1);
        Assert.Equal(60, old.ValidCount);
        Assert.Equal(900, history.Snapshot(3_600_000, 15).ValidCount);
        Assert.Equal(900, otherHistory.Snapshot(3_600_000, 15).ValidCount);
        history.Append(Reading.Normalize(cpu, 3_601_000, 7));
        Assert.Equal(60, old.ValidCount);
    }

    [Fact]
    public void Expiry_does_not_forget_last_good_time_or_invent_points()
    {
        var series = new SeriesDescription("cpu", ReadingUnit.Percent, 1_000);
        var history = new SeriesHistory(series);
        history.Append(Reading.Normalize(series, 0, 0));
        history.Append(Reading.NonNumeric(series, 901_000, ReadingStatus.Unavailable));
        var snapshot = history.Snapshot(901_001, 15);
        Assert.Equal(0, snapshot.LastGoodMs);
        Assert.Equal(HistoryStatus.Unavailable, snapshot.Status);
        Assert.Null(snapshot.Mean);
        Assert.Null(snapshot.Latest);
        Assert.Equal(ReadingStatus.Unavailable, Assert.Single(snapshot.Observations).Status);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Snapshot(901_001, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Snapshot(90_000, 1));
    }

    private static void AssertNullableDouble(JsonElement expected, double? actual)
    {
        if (expected.ValueKind == JsonValueKind.Null) Assert.Null(actual);
        else Assert.True(actual.HasValue && Math.Abs(expected.GetDouble() - actual.Value) < 0.000001);
    }
}
