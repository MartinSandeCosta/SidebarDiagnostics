using Sidebar.Core;
using System.Text.Json.Nodes;

namespace Sidebar.Presentation.Tests;

public sealed class DisplayTests
{
    internal static ReplaySession Load(Action<JsonNode>? change = null)
    {
        var root = JsonNode.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "session.json")))!;
        root["expectCpuWindows"] = "ignored";
        root["expectCpuEvents"] = "ignored";
        change?.Invoke(root);
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(root.ToJsonString()));
        return ReplaySession.Load(stream);
    }

    [Theory]
    [InlineData(180)]
    [InlineData(240)]
    public void Replay_has_five_groups_and_six_aligned_readings(double width)
    {
        var model = new SidebarModel(Load(), width);
        Assert.Equal(width, model.Width);
        Assert.Equal("10:45:00 AM", model.Clock);
        Assert.Equal("12/25/2026", model.Date);
        Assert.Equal(new[] { "CPU", "RAM", "GPU", "Drives", "Network" }, model.Groups.Select(g => g.Name));
        var rows = model.Groups.SelectMany(g => g.Rows).ToArray();
        Assert.Equal(new[] { "19%", "54.6%", "11%", "72%", "6.6 Mbps", "2.1 Mbps" }, rows.Select(r => r.Value));
        Assert.All(rows, r => Assert.Null(r.Warning));
        Assert.Equal(72, rows[3].Capacity);
        Assert.Contains("Wi-Fi", rows[4].AccessibleName);
    }

    [Fact]
    public void Narrow_and_wide_states_retain_zeros_status_and_complete_units()
    {
        var session = Load(root =>
        {
            var streams = root["streams"]!;
            streams[0]!["points"] = new JsonArray();
            streams[1]!["points"] = JsonNode.Parse("[[882000,55]]");
            streams[2]!["points"] = JsonNode.Parse("[[900000,\"denied\"]]");
            streams[4]!["points"] = JsonNode.Parse("[[900000,1024.5]]");
            streams[5]!["points"] = JsonNode.Parse("[[900000,0]]");
        });
        var rows = new SidebarModel(session).Groups.SelectMany(g => g.Rows).ToArray();
        Assert.Equal("Waiting", rows[0].Value);
        Assert.Equal("Stale", rows[1].Value);
        Assert.Equal("Last read 18 s ago", rows[1].Detail);
        Assert.Equal("Access denied", rows[2].Value);
        Assert.Equal("1,024.5 Mbps", rows[4].Value);
        Assert.Equal("0 Mbps", rows[5].Value);
        Assert.Empty(new GraphModel(session, rows[0].Metric).Plot.Segments);
        Assert.Null(new GraphModel(session, rows[0].Metric).Summary);
    }

    [Fact]
    public void Switching_windows_preserves_the_incident_and_reopening_resets_only_the_range()
    {
        var session = Load();
        var graph = new GraphModel(session, Metric.All[0]);
        Assert.Contains("36.1%", graph.Summary);
        Assert.Contains("95%", graph.Summary);
        var incident = Assert.Single(graph.Incidents);
        Assert.Equal(820000, incident.MarkerMs);
        Assert.Contains("42 seconds", incident.Duration);
        var minute = graph.Range(1);
        Assert.Contains("30.4%", minute.Summary);
        var clipped = Assert.Single(minute.Incidents);
        Assert.Null(clipped.MarkerMs);
        Assert.Equal("High CPU at 10:43:40 · Cleared at 10:44:22", clipped.Headline);
        Assert.Equal(incident, Assert.Single(minute.Range(15).Incidents));
        Assert.Contains("31.1%", minute.Range(15).Summary);
        var wifi = minute.Select(Metric.All[4]);
        Assert.Equal(1, wifi.Data.Minutes);
        Assert.Null(wifi.Threshold);
        Assert.Empty(wifi.Incidents);
        Assert.Contains("6.6 Mbps", wifi.Inspect(wifi.Data.Observations.Count - 1));
        Assert.Equal(5, new GraphModel(session, Metric.All[0]).Data.Minutes);
        Assert.Equal(2, session.Events.Count);
    }

    [Fact]
    public void Active_incident_and_missing_observation_are_both_inspectable()
    {
        var session = Load(root =>
        {
            root["streams"]![0]!["points"] = JsonNode.Parse("""[[895000,90],[896000,91],[897000,93],[898000,"missing"],[900000,95]]""");
            root["watch"]!["openForMs"] = 2000;
        });
        var row = new SidebarModel(session).Groups[0].Rows[0];
        Assert.Equal("High CPU since 10:44:57", row.Warning);
        var graph = new GraphModel(session, row.Metric);
        Assert.Equal("High CPU at 10:44:57 · Active", Assert.Single(graph.Incidents).Headline);
        Assert.Equal(2, graph.Plot.Segments.Count);
        Assert.Equal(3, graph.Plot.HitTest(graph.Plot.XAt(898000)));
        Assert.Contains("No reading", graph.Inspect(3));
        Assert.Null(graph.Plot.HitTest(graph.Plot.XAt(899000)));
    }

    [Theory]
    [InlineData(ReadingUnit.Megabytes, "MB", "megabytes")]
    [InlineData(ReadingUnit.Gigabytes, "GB", "gigabytes")]
    public void Device_memory_keeps_its_units_and_uses_a_numeric_graph_scale(ReadingUnit unit, string label, string spoken)
    {
        var metric = new Metric("gpu.memory", "GPU", "", "Memory", "GPU memory", unit);
        var row = new MetricRow(metric, metric.Format(512), null, null, null);
        Assert.Equal($"512 {label}", row.Value);
        Assert.Contains(spoken, row.AccessibleName);
        var series = new SeriesDescription(metric.Id, unit, 1000);
        var history = new SeriesHistory(series);
        history.Append(Reading.Normalize(series, 0, 512));
        Assert.Equal(512, new PlotData(history.Snapshot(0, 1)).Maximum);
    }
}
