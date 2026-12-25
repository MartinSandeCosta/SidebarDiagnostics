using System.Globalization;

namespace Sidebar.Presentation.Tests;

public sealed class TimeFormatTests
{
    [Fact]
    public void Replay_times_are_independent_of_ambient_culture()
    {
        using var culture = new CultureScope(CultureInfo.GetCultureInfo("fi-FI"));
        var session = DisplayTests.Load(root =>
        {
            root["streams"]![0]!["points"] = System.Text.Json.Nodes.JsonNode.Parse("[[895000,90],[896000,91],[897000,93],[898000,\"missing\"],[900000,95]]");
            root["watch"]!["openForMs"] = 2000;
        });
        var sidebar = new SidebarModel(session);
        var graph = new GraphModel(session, Metric.All[0]);

        Assert.Equal("10:45:00 AM", sidebar.Clock);
        Assert.Equal("12/25/2026", sidebar.Date);
        Assert.Equal("High CPU since 10:44:57", sidebar.Groups[0].Rows[0].Warning);
        Assert.Equal("High CPU at 10:44:57 · Active", Assert.Single(graph.Incidents).Headline);
    }

    [Fact]
    public void Live_locale_can_be_selected_explicitly()
    {
        var session = DisplayTests.Load();
        var sidebar = new SidebarModel(session, timeFormat: TimeFormat.Live("fi-FI"));
        var culture = CultureInfo.GetCultureInfo("fi-FI");
        Assert.Equal(session.NowUtc.ToString("T", culture), sidebar.Clock);
        Assert.Equal(session.NowUtc.ToString("d", culture), sidebar.Date);
        var graph = new GraphModel(session, Metric.All[0], timeFormat: TimeFormat.Live("fi-FI"));
        Assert.Equal(session.NowUtc.ToString("T", culture), graph.Range(1).Time(session.NowMs));
        Assert.Equal(session.NowUtc.ToString("t", culture), graph.Select(Metric.All[1]).Time(session.NowMs, false));
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo old = CultureInfo.CurrentCulture;
        public CultureScope(CultureInfo culture) => CultureInfo.CurrentCulture = culture;
        public void Dispose() => CultureInfo.CurrentCulture = old;
    }
}
