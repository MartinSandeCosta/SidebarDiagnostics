namespace Sidebar.Core.Tests;

public sealed class AlertPolicyTests
{
    private static readonly SeriesDescription Series = new("cpu", ReadingUnit.Percent, 1000);
    private static AlertEvaluator Create(AlertRetention? retention = null, long cooldown = 5000) =>
        new(Series, new AlertRule(openForMs: 0, clearForMs: 0, cooldownMs: cooldown, enabled: true), retention);
    private static AlertEvent? Read(AlertEvaluator evaluator, long at, double value) =>
        evaluator.Accept(Reading.Normalize(Series, at, value));

    [Fact]
    public void Snooze_preserves_incidents_and_does_not_defer_or_extend_notifications()
    {
        var evaluator = Create();
        Assert.True(Read(evaluator, 0, 90)!.NotificationEligible);
        Assert.True(Read(evaluator, 1, 60)!.IsCleared);
        evaluator.SnoozeUntil(7000);
        Assert.Equal("opened-silent", Read(evaluator, 5000, 90)!.Kind);
        Assert.NotNull(evaluator.CurrentIncident);
        Assert.Null(Read(evaluator, 7000, 90));
        Assert.True(Read(evaluator, 7001, 60)!.IsCleared);
        Assert.True(Read(evaluator, 7002, 90)!.NotificationEligible);
        Assert.Null(Read(evaluator, 7002, 90));
        Assert.Null(Read(evaluator, 7000, 60));
        Assert.True(Read(evaluator, 7003, 60)!.IsCleared);
        evaluator.SnoozeUntil(20000);
        evaluator.SnoozeUntil(null);
        Assert.Equal("opened-silent", Read(evaluator, 8000, 90)!.Kind);
        Read(evaluator, 8001, 60);
        Assert.True(Read(evaluator, 12002, 90)!.NotificationEligible);
    }

    [Fact]
    public void Expiry_without_input_keeps_active_incident_and_cooldown()
    {
        var evaluator = Create(new AlertRetention(100, 2));
        Assert.True(Read(evaluator, 0, 90)!.NotificationEligible);
        evaluator.Prune(100);
        Assert.Empty(evaluator.Events);
        Assert.NotNull(evaluator.CurrentIncident);
        Assert.True(Read(evaluator, 101, 60)!.IsCleared);
        Assert.Equal("opened-silent", Read(evaluator, 102, 90)!.Kind);
        Read(evaluator, 103, 60);
        Assert.Equal(2, evaluator.Events.Count);
        Assert.True(Read(evaluator, 5000, 90)!.NotificationEligible);
        evaluator.Prune(10000);
        Assert.Empty(evaluator.Events);
        Assert.NotNull(evaluator.CurrentIncident);
    }

    [Fact]
    public void A_day_of_incidents_has_bounded_history_and_no_duplicate_notifications()
    {
        var evaluator = Create(new AlertRetention(10000, 6));
        int notifications = 0;
        for (long at = 0; at < 86_400_000; at += 1000)
        {
            var transition = Read(evaluator, at, at % 2000 == 0 ? 90 : 60);
            if (transition?.NotificationEligible == true) notifications++;
            Assert.Null(Read(evaluator, at, 90));
            Assert.True(evaluator.Events.Count <= 6);
        }
        Assert.Equal(14400, notifications);
        Assert.All(evaluator.Events, e => Assert.InRange(e.AtMs, 86_390_000, 86_399_000));
        evaluator.Prune(86_410_000);
        Assert.Empty(evaluator.Events);
    }

    [Fact]
    public void Policy_arguments_are_validated()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AlertRetention(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AlertRetention(1, 0));
        var evaluator = Create();
        Assert.Throws<ArgumentOutOfRangeException>(() => evaluator.SnoozeUntil(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => evaluator.Prune(-1));
    }

    [Fact]
    public void Each_session_watch_produces_one_delivery_decision_only_on_new_eligible_openings()
    {
        var gpu = new SeriesDescription("gpu", ReadingUnit.Percent, 1000);
        var rule = new AlertRule(openForMs: 0, clearForMs: 0, cooldownMs: 0, enabled: true);
        var session = new MonitoringSession([Series, gpu],
            new Dictionary<string, AlertRule> { ["cpu"] = rule, ["gpu"] = rule }, new AlertRetention(500, 3));
        session.SnoozeUntil("cpu", 2000);
        Assert.True(session.Append(Reading.Normalize(Series, 0, 90), out var silent));
        Assert.Null(silent);
        Assert.True(session.Append(Reading.Normalize(gpu, 0, 90), out var other));
        Assert.True(other!.NotificationEligible);
        var first = session.Capture("cpu", 0, 1);
        Assert.Equal(2000, first.SnoozedUntilMs);
        Assert.Equal("opened-silent", Assert.Single(first.Events).Kind);
        var expired = session.Capture("cpu", 500, 1);
        Assert.Empty(expired.Events);
        Assert.NotNull(expired.ActiveIncident);
        Assert.Single(first.Events);
        Assert.True(session.Append(Reading.Normalize(Series, 1000, 60), out var closed));
        Assert.Null(closed);
        var reading = Reading.Normalize(Series, 2000, 95);
        Assert.True(session.Append(reading, out var eligible));
        Assert.True(eligible!.NotificationEligible);
        Assert.Null(session.Capture("cpu", 2000, 1).SnoozedUntilMs);
        Assert.False(session.Append(reading, out var duplicate));
        Assert.Null(duplicate);
    }

    [Fact]
    public void An_expired_delayed_opening_cannot_emit_a_late_notification()
    {
        var evaluator = Create(new AlertRetention(100, 4));
        evaluator.Prune(1000);
        Assert.False(Read(evaluator, 50, 90)!.NotificationEligible);
        Assert.Empty(evaluator.Events);
        Assert.NotNull(evaluator.CurrentIncident);
    }

    [Fact]
    public void Default_session_expiry_is_fifteen_minutes_and_invalid_snapshots_cannot_prune()
    {
        var session = new MonitoringSession([Series], new Dictionary<string, AlertRule>
        {
            ["cpu"] = new AlertRule(openForMs: 0, enabled: true)
        });
        session.Append(Reading.Normalize(Series, 0, 90));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.Capture("cpu", 900_000, 2));
        Assert.Single(session.Capture("cpu", 899_999, 15).Events);
        Assert.Empty(session.Capture("cpu", 900_000, 15).Events);
    }
}
