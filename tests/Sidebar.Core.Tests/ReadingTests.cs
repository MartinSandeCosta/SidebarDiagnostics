using System.Text.Json;

namespace Sidebar.Core.Tests;

public sealed class ReadingTests
{
    private readonly SeriesDescription _cpu = new("cpu", ReadingUnit.Percent, 1000);

    [Fact]
    public void Replay_orders_each_case_sensitive_series_independently()
    {
        var replay = new ReadingReplay();
        Assert.True(replay.Accept(Reading.Normalize(_cpu, 0, 0)));
        Assert.False(replay.Accept(Reading.Normalize(_cpu, 0, 80)));
        Assert.True(replay.Accept(Reading.Normalize(_cpu, 50, 80)));
        Assert.False(replay.Accept(Reading.Normalize(_cpu, 49, 90)));
        Assert.True(replay.Accept(Reading.Normalize(new("CPU", ReadingUnit.Percent, 1000), 0, 1)));
    }

    [Fact]
    public void Invalid_metadata_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new SeriesDescription(" ", ReadingUnit.Percent, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeriesDescription("x", ReadingUnit.Percent, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeriesDescription("x", (ReadingUnit)9, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Reading.Normalize(_cpu, -1, 0));
        Assert.Throws<ArgumentNullException>(() => Reading.Normalize(null!, 0, 1));
    }

    [Theory]
    [InlineData(-1d)]
    [InlineData(101d)]
    [InlineData(null)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_percentages_have_no_value(double? input)
    {
        var result = Reading.Normalize(_cpu, 0, input);
        Assert.Equal(ReadingStatus.Missing, result.Status);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Values_and_states_are_distinct()
    {
        Assert.Equal(0, Reading.Normalize(_cpu, 0, 0).Value);
        Assert.Equal(100, Reading.Normalize(_cpu, 0, 100).Value);
        var net = new SeriesDescription("net", ReadingUnit.Mbps, 1000);
        Assert.Equal(ReadingStatus.Missing, Reading.Normalize(net, 0, -1).Status);
        Assert.Equal(1024.5, Reading.Normalize(net, 0, 1024.5).Value);
        foreach (var status in new[] { ReadingStatus.Missing, ReadingStatus.Denied, ReadingStatus.Unavailable })
        {
            var reading = Reading.NonNumeric(_cpu, 0, status);
            Assert.Equal(status, reading.Status);
            Assert.Null(reading.Value);
            Assert.Throws<ArgumentException>(() => new Reading(_cpu, 0, status, 1));
        }
    }

    [Theory]
    [InlineData("[[0, \"bogus\"]]")]
    [InlineData("[[-1, 3]]")]
    [InlineData("[[0]]")]
    public void Bad_points_report_the_series(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var error = Assert.Throws<InvalidDataException>(() => FixtureReader.Points(_cpu, doc.RootElement).ToArray());
        Assert.Contains(_cpu.Id, error.Message);
    }

    [Fact]
    public void Late_packets_accept_only_ordered_points()
    {
        var root = FixtureReader.Load("cases.json");
        var input = root.GetProperty("cases").EnumerateArray().Single(x => x.GetProperty("id").GetString() == "late-packets");
        var series = new SeriesDescription(root.GetProperty("seriesId").GetString()!, ReadingUnit.Percent,
            input.GetProperty("periodMs").GetInt32());
        var replay = new ReadingReplay();
        var accepted = FixtureReader.Points(series, input.GetProperty("points")).Where(replay.Accept).ToArray();
        Assert.Equal(new long[] { 0, 5000, 10000 }, accepted.Select(x => x.AtMs));
        Assert.Equal(new double?[] { 10, 20, 30 }, accepted.Select(x => x.Value));
    }
}
