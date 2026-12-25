namespace Sidebar.Core.Tests;

public sealed class AlertTests
{
    [Theory]
    [InlineData("short")]
    [InlineData("thresholds")]
    [InlineData("lost-sample")]
    [InlineData("sleep-gap")]
    [InlineData("delayed")]
    [InlineData("recovery-gap")]
    [InlineData("cooldown")]
    [InlineData("disabled")]
    public void Watch_matches_ordered_transitions(string id)
    {
        var root = FixtureReader.Load("cases.json");
        var item = root.GetProperty("cases").EnumerateArray().Single(x => x.GetProperty("id").GetString() == id);
        var series = new SeriesDescription(root.GetProperty("seriesId").GetString()!, ReadingUnit.Percent,
            item.GetProperty("periodMs").GetInt32());
        var rule = root.GetProperty("rule");
        var evaluator = new AlertEvaluator(series, new AlertRule(
            rule.GetProperty("openAtLeast").GetDouble(), rule.GetProperty("openForMs").GetInt64(),
            rule.GetProperty("clearBelow").GetDouble(), rule.GetProperty("clearForMs").GetInt64(),
            rule.GetProperty("cooldownMs").GetInt64(), !item.TryGetProperty("enabled", out var enabled) || enabled.GetBoolean()));

        foreach (var reading in FixtureReader.Points(series, item.GetProperty("points")))
            evaluator.Accept(reading);

        var expected = item.GetProperty("expectEvents").EnumerateArray()
            .Select(x => (At: x[0].GetInt64(), Kind: x[1].GetString()!));
        Assert.Equal(expected, evaluator.Events.Select(x => (x.AtMs, x.Kind)));
    }

    [Fact]
    public void Session_records_the_high_run_separately_from_recovery()
    {
        var root = FixtureReader.Load("session.json");
        var input = root.GetProperty("streams").EnumerateArray().Single(x => x.GetProperty("id").GetString() == "cpu.total.busy");
        var series = new SeriesDescription("cpu.total.busy", ReadingUnit.Percent, input.GetProperty("periodMs").GetInt32());
        var evaluator = new AlertEvaluator(series, new AlertRule(enabled: true));
        var disabled = new AlertEvaluator(series);
        foreach (var point in FixtureReader.Points(series, input.GetProperty("points")))
        {
            evaluator.Accept(point);
            disabled.Accept(point);
        }
        Assert.Empty(disabled.Events);
        Assert.Equal(new long[] { 820000, 862000 }, evaluator.Events.Select(e => e.AtMs));
        var incident = Assert.Single(evaluator.Events, e => e.IsCleared).Incident;
        Assert.Equal(790000, incident.FirstQualifyingAtMs);
        Assert.Equal(832000, incident.FirstDropAtMs);
        Assert.Equal(42000, incident.DurationMs);
        Assert.Null(evaluator.CurrentIncident);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Gap_before_drop_leaves_duration_unknown_even_after_clearing(bool explicitGap)
    {
        var series = new SeriesDescription("cpu", ReadingUnit.Percent, 5000);
        var evaluator = new AlertEvaluator(series, new AlertRule(openForMs: 0, clearForMs: 10000, enabled: true));
        evaluator.Accept(Reading.Normalize(series, 0, 90));
        if (explicitGap) evaluator.Accept(Reading.NonNumeric(series, 5000, ReadingStatus.Missing));
        var firstLow = explicitGap ? 10000 : 10001;
        evaluator.Accept(Reading.Normalize(series, firstLow, 70));
        evaluator.Accept(Reading.Normalize(series, firstLow + 10000, 70));
        Assert.Null(Assert.Single(evaluator.Events, e => e.IsCleared).Incident.DurationMs);
    }
}
