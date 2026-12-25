using System.Text;
using System.Text.Json.Nodes;
using Sidebar.Core;
using Sidebar.Presentation;
using Xunit;

namespace Sidebar.Presentation.Tests;

public class ReplaySessionTests
{
    private static JsonObject Fixture() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "session.json")))!.AsObject();

    private static ReplaySession Load(JsonNode node)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(node.ToJsonString()));
        return ReplaySession.Load(stream);
    }

    [Fact]
    public void FrozenSessionReplaysAllSeriesAndCpuWindows()
    {
        var session = Load(Fixture());
        Assert.Equal(DateTimeOffset.Parse("2026-12-25T10:45:00Z"), session.NowUtc);
        Assert.Equal(900000, session.NowMs);
        Assert.Equal("cpu.total.busy", session.WatchedId);
        Assert.True(session.Rule.Enabled);
        var latest = new Dictionary<string, double>
        {
            ["cpu.total.busy"] = 19, ["ram.physical.used"] = 54.6, ["gpu.0.3d"] = 11,
            ["volume.c.used"] = 72, ["net.wifi.down"] = 6.6, ["net.wifi.up"] = 2.1
        };
        Assert.Equal(6, session.Series.Count);
        foreach (var series in session.Series)
        {
            var snapshot = session.Snapshot(series.Id, 5);
            Assert.Equal(HistoryStatus.Ok, snapshot.Status);
            Assert.Equal(latest[series.Id], snapshot.Latest!.Value, 6);
        }

        foreach (var (minutes, count, mean) in new[] { (1, 60, 30.35), (5, 300, 36.056667), (15, 900, 31.064444) })
        {
            var snapshot = session.Snapshot(session.WatchedId, minutes);
            Assert.Equal(count, snapshot.ValidCount);
            Assert.InRange(Math.Abs(snapshot.Mean!.Value - mean), 0, 0.000001);
            Assert.Equal(95, snapshot.Peak!.Value);
        }
        Assert.Equal(new[] { (820000L, "opened"), (862000L, "cleared") },
            session.Events.Select(e => (e.AtMs, e.Kind)));
        Assert.Null(session.ActiveIncident);
    }

    [Fact]
    public void IgnoresExpectedFieldsAndPreservesInputOrder()
    {
        var fixture = Fixture();
        fixture["expectCpuWindows"] = "invalid";
        fixture["expectCpuEvents"] = false;
        var cpu = fixture["streams"]!.AsArray()[0]!;
        cpu["points"] = JsonNode.Parse("[[897000,90],[898000,90],[898000,0],[897500,0],[900000,0]]");
        fixture["watch"]!["openForMs"] = 1000;
        var session = Load(fixture);
        var snapshot = session.Snapshot(session.WatchedId, 15);
        Assert.Equal(3, snapshot.ValidCount);
        Assert.Equal(0, snapshot.Latest!.Value);
        Assert.Single(session.Events);
        Assert.Equal("opened", session.Events[0].Kind);
        Assert.NotNull(session.ActiveIncident);
    }

    [Theory]
    [InlineData("missing", HistoryStatus.Missing)]
    [InlineData("unavailable", HistoryStatus.Unavailable)]
    [InlineData("denied", HistoryStatus.Denied)]
    public void ExplicitStatusesReplaceLatest(string status, HistoryStatus expected)
    {
        var fixture = Fixture();
        fixture["streams"]!.AsArray()[0]!["points"] = JsonNode.Parse($"[[1000,0],[900000,\"{status}\"]]");
        var snapshot = Load(fixture).Snapshot("cpu.total.busy", 15);
        Assert.Equal(expected, snapshot.Status);
        Assert.Null(snapshot.Latest);
        Assert.Equal(0, snapshot.Mean!.Value);
        Assert.Equal(1000L, snapshot.LastGoodMs);
    }

    [Fact]
    public void ZeroIsValidAndOldNumericReadingIsStale()
    {
        var fixture = Fixture();
        var cpu = fixture["streams"]!.AsArray()[0]!;
        cpu["points"] = JsonNode.Parse("[[900000,0]]");
        Assert.Equal(0, Load(fixture).Snapshot("cpu.total.busy", 1).Latest!.Value);
        cpu["points"] = JsonNode.Parse("[[0,0]]");
        var snapshot = Load(fixture).Snapshot("cpu.total.busy", 1);
        Assert.Equal(HistoryStatus.Stale, snapshot.Status);
        Assert.Null(snapshot.Latest);
        Assert.Equal(0, snapshot.ValidCount);
    }

    [Theory]
    [InlineData("version", "2")]
    [InlineData("originUtc", "\"bad\"")]
    [InlineData("nowMs", "-1")]
    public void RejectsInvalidMetadata(string key, string json)
    {
        var fixture = Fixture();
        fixture[key] = JsonNode.Parse(json);
        Assert.Throws<InvalidDataException>(() => Load(fixture));
    }

    [Theory]
    [InlineData("id", "\"unknown\"")]
    [InlineData("id", "\"ram.physical.used\"")]
    [InlineData("unit", "\"Mbps\"")]
    [InlineData("periodMs", "0")]
    [InlineData("points", "[[-1,1]]")]
    [InlineData("points", "[[900001,1]]")]
    [InlineData("points", "[[0,\"bad\"]]")]
    [InlineData("points", "[[0]]")]
    public void RejectsInvalidSeries(string key, string json)
    {
        var fixture = Fixture();
        fixture["streams"]!.AsArray()[0]![key] = JsonNode.Parse(json);
        Assert.Throws<InvalidDataException>(() => Load(fixture));
    }

    [Fact]
    public void RejectsMalformedJsonAndUnknownWatch()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("{"));
        Assert.Throws<InvalidDataException>(() => ReplaySession.Load(stream));
        var fixture = Fixture();
        fixture["watch"]!["seriesId"] = "unknown";
        Assert.Throws<InvalidDataException>(() => Load(fixture));
    }
}
